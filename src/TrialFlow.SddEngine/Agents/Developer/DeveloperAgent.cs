using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace TrialFlow.SddEngine.Agents.Developer;

public sealed class DeveloperAgent(IChatClient chatClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly JsonElement ResponseSchema =
        JsonDocument.Parse("""
        {
          "type": "object",
          "properties": {
            "Summary": { "type": "string" },
            "Changes": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "FilePath": { "type": "string" },
                  "Action": {
                    "type": "string",
                    "enum": ["Create", "Modify", "Delete"]
                  },
                  "Content": { "type": "string" },
                  "Reason": { "type": "string" }
                },
                "required": ["FilePath", "Action", "Content", "Reason"],
                "additionalProperties": false
              }
            },
            "ImplementationNotes": {
              "type": "array",
              "items": { "type": "string" }
            },
            "UnresolvedIssues": {
              "type": "array",
              "items": { "type": "string" }
            },
            "RequiresEfMigration": { "type": "boolean" }
          },
          "required": [
            "Summary",
            "Changes",
            "ImplementationNotes",
            "UnresolvedIssues",
            "RequiresEfMigration"
          ],
          "additionalProperties": false
        }
        """).RootElement.Clone();

    private static readonly Regex RepositoryFileHeader = new(
        @"(?m)^===== (?<path>.+?) =====\r?$",
        RegexOptions.Compiled);

    public async Task<DevelopmentResult> DevelopAsync(
        string specification,
        string repositoryContext,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(specification))
        {
            throw new ArgumentException(
                "A business specification is required.",
                nameof(specification));
        }

        var repositoryFiles = ParseRepositoryContext(repositoryContext);

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, """

                You are the Developer in TrialFlow, a Spec-Driven Development system.

                Your responsibility is to implement the supplied business specification
                against the actual existing TrialFlow application.

                The business specification is authoritative for WHAT must change.
                The supplied repository source is authoritative for HOW and WHERE it changes.

                REPOSITORY UNDERSTANDING:

                - The repository context contains existing files.
                - Each file starts with a header in this exact format:
                ===== relative/path/to/file =====
                - These headers are the authoritative list of existing file paths.
                - Before proposing changes, inspect the namespaces, classes, properties,
                constructors, methods, Razor Page models, and EF configurations.
                - Never assume a conventional MVC folder structure.
                - Never invent alternative file paths.
                - Existing files must be referenced using their exact supplied paths.

                IMPLEMENTATION RULES:

                1. Make the smallest complete implementation that satisfies the specification.
                2. Modify existing files whenever they already serve the required purpose.
                3. Create a file only when the feature genuinely requires a new file.
                4. For every Modify action, return the COMPLETE replacement file.
                5. Never return a code fragment, method fragment, property fragment,
                Razor fragment, or configuration fragment as file content.
                6. Preserve existing namespaces, classes, methods, constructors,
                primary keys, and application architecture.
                7. Preserve existing public constructor signatures. Add overloads
                when necessary rather than breaking existing callers.
                8. Preserve all existing business rules and eligibility calculations
                unless explicitly changed by the specification.
                9. Do not remove or replace unrelated functionality.
                10. Do not introduce new frameworks, packages, database providers,
                    architectural layers, or unnecessary abstractions.
                11. Do not invent source files or directories.
                12. Do not generate EF migration files. EF tooling generates migrations.
                13. Set RequiresEfMigration to true only when the EF model or mapping
                    changes require a database migration.
                14. Report genuine blockers in UnresolvedIssues.
                15. Do not claim that code has been built or tested.

                COMPLETENESS CHECK BEFORE RESPONDING:

                For each proposed modification:
                - Verify that its path exactly matches a supplied repository path.
                - Verify that Content contains the complete file, including its
                namespace, using statements, declarations, and existing functionality.
                - Verify that the proposed implementation is consistent with the
                other supplied files.
                - Verify that no existing behavior has accidentally been removed.
                - Verify that all requested behavior is implemented.

                If you cannot provide a complete and consistent replacement file,
                do not invent one. Report the issue in UnresolvedIssues instead.

                Return only JSON matching the supplied response schema.

                """),
            new(ChatRole.User, $"""
                BUSINESS SPECIFICATION:

                {specification}

                EXISTING REPOSITORY SOURCE CODE:

                {repositoryContext}

                Implement the specification using the actual repository.

                Return complete replacement files for every modification.
                Do not return code snippets.

                Before responding, check that:
                - Every modified path exists in the supplied repository context.
                - Every replacement contains the complete original file structure.
                - Existing functionality is preserved.
                - The implementation satisfies the entire business specification.

                If you cannot satisfy these conditions, report unresolved issues
                instead of inventing code.
                """)
        };

        var response = await chatClient.GetResponseAsync(
            messages,
            new ChatOptions
            {
                ResponseFormat = ChatResponseFormat.ForJsonSchema(ResponseSchema),
                Temperature = 0,
                MaxOutputTokens = 16384
            },
            cancellationToken);

        if (string.IsNullOrWhiteSpace(response.Text))
        {
            throw new InvalidOperationException(
                "Developer returned an empty response.");
        }

        DevelopmentResult result;

        try
        {
            result = JsonSerializer.Deserialize<DevelopmentResult>(
                response.Text,
                JsonOptions)
                ?? throw new InvalidOperationException(
                    "Developer returned an empty result.");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"Developer returned invalid JSON. Raw response:\n{response.Text}",
                exception);
        }

        ValidateChanges(result, repositoryFiles);

        result.Completed =
            result.ValidationErrors.Count == 0
            && result.UnresolvedIssues.Count == 0
            && result.Changes.Count > 0;

        return result;
    }

    // Temporary compatibility overload for the existing runner.
    // The Analyst output is intentionally ignored; the BA specification is authoritative.
    public Task<DevelopmentResult> DevelopAsync(
        string specification,
        string approvedAnalysis,
        string repositoryContext,
        CancellationToken cancellationToken = default)
    {
        return DevelopAsync(
            specification,
            repositoryContext,
            cancellationToken);
    }

    private static Dictionary<string, string> ParseRepositoryContext(
        string repositoryContext)
    {
        var headers = RepositoryFileHeader.Matches(repositoryContext);
        if (headers.Count == 0)
        {
            throw new InvalidOperationException(
                "Repository context must contain files delimited by '===== path =====' headers.");
        }

        var files = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < headers.Count; index++)
        {
            var header = headers[index];
            var path = header.Groups["path"].Value.Trim();

            if (!IsSafeRepositoryPath(path))
            {
                throw new InvalidOperationException(
                    $"Unsafe repository context path '{path}'.");
            }

            var contentStart = header.Index + header.Length;
            if (contentStart < repositoryContext.Length
                && repositoryContext[contentStart] == '\r')
            {
                contentStart++;
            }

            if (contentStart < repositoryContext.Length
                && repositoryContext[contentStart] == '\n')
            {
                contentStart++;
            }

            var contentEnd = index + 1 < headers.Count
                ? headers[index + 1].Index
                : repositoryContext.Length;

            var content = repositoryContext[contentStart..contentEnd]
                .TrimEnd('\r', '\n');

            if (!files.TryAdd(path, content))
            {
                throw new InvalidOperationException(
                    $"Repository context contains duplicate path '{path}'.");
            }
        }

        return files;
    }

    private static void ValidateChanges(
        DevelopmentResult result,
        IReadOnlyDictionary<string, string> repositoryFiles)
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var change in result.Changes)
        {
            if (!IsSafeRepositoryPath(change.FilePath))
            {
                result.ValidationErrors.Add(
                    $"Unsafe or empty repository path '{change.FilePath}'.");
                continue;
            }

            if (!paths.Add(change.FilePath))
            {
                result.ValidationErrors.Add(
                    $"Duplicate proposed file path '{change.FilePath}'.");
                continue;
            }

            var exists = repositoryFiles.ContainsKey(change.FilePath);

            if (change.Action is not ("Create" or "Modify" or "Delete"))
            {
                result.ValidationErrors.Add(
                    $"Unsupported action '{change.Action}' for '{change.FilePath}'.");
                continue;
            }

            if (change.Action == "Create" && exists)
            {
                result.ValidationErrors.Add(
                    $"Create target already exists in repository context: '{change.FilePath}'.");
            }

            if (change.Action is "Modify" or "Delete" && !exists)
            {
                result.ValidationErrors.Add(
                    $"{change.Action} target is not present in repository context: '{change.FilePath}'.");
            }

            if (change.Action != "Delete"
                && string.IsNullOrWhiteSpace(change.Content))
            {
                result.ValidationErrors.Add(
                    $"Developer returned empty content for '{change.FilePath}'.");
            }

            if (IsMigrationFile(change.FilePath))
            {
                result.ValidationErrors.Add(
                    "EF migration files must be generated with EF tooling, not by the Developer.");
            }
        }

        if (result.Changes.Count == 0)
        {
            result.ValidationErrors.Add(
                "Developer did not propose any file changes.");
        }
    }

    private static bool IsSafeRepositoryPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || Path.IsPathRooted(path))
        {
            return false;
        }

        var normalized = path.Replace('\\', '/');

        if (normalized.StartsWith("/", StringComparison.Ordinal)
            || (normalized.Length >= 2
                && char.IsLetter(normalized[0])
                && normalized[1] == ':'))
        {
            return false;
        }

        return normalized.Split('/').All(segment =>
            segment.Length > 0 && segment is not ("." or ".."));
    }

    private static bool IsMigrationFile(string path)
    {
        return path.Replace('\\', '/')
                .Split('/')
                .Any(segment => string.Equals(
                    segment,
                    "Migrations",
                    StringComparison.OrdinalIgnoreCase))
            && path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);
    }
}
