using System.Diagnostics;
using TrialFlow.SddEngine.Agents.Developer;

namespace TrialFlow.ProviderTest;

internal static class ProposalValidationHarness
{
    public static async Task<ProposalValidationResult> ValidateAsync(
        string repositoryRoot,
        DevelopmentResult proposal)
    {
        var messages = new List<string>();
        var errors = new List<string>();

        if (!proposal.Completed
            || proposal.ValidationErrors.Count > 0
            || proposal.UnresolvedIssues.Count > 0
            || proposal.Changes.Count == 0)
        {
            errors.Add("The Developer proposal is incomplete or has validation errors.");
            return new ProposalValidationResult(false, messages, errors);
        }

        var solutionPath = Path.Combine(repositoryRoot, "TrialFlow.slnx");
        if (!File.Exists(solutionPath))
        {
            errors.Add($"Could not find TrialFlow.slnx under '{repositoryRoot}'.");
            return new ProposalValidationResult(false, messages, errors);
        }

        var workspace = Path.Combine(
            Path.GetTempPath(),
            $"TrialFlow-proposal-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workspace);

        try
        {
            CopyWorkspace(repositoryRoot, workspace);
            ApplyChanges(workspace, proposal.Changes, errors);
            if (errors.Count > 0)
            {
                return new ProposalValidationResult(false, messages, errors);
            }

            var restore = await RunDotnetAsync(
                workspace,
                ["restore", "TrialFlow.slnx", "--ignore-failed-sources"]);
            messages.Add(Describe("dotnet restore", restore));
            if (restore.ExitCode != 0)
            {
                errors.Add(restore.Output);
                return new ProposalValidationResult(false, messages, errors);
            }

            var initialBuild = await RunDotnetAsync(
                workspace,
                ["build", "TrialFlow.slnx", "--no-restore"]);
            messages.Add(Describe("dotnet build (proposed changes)", initialBuild));
            if (initialBuild.ExitCode != 0)
            {
                errors.Add(initialBuild.Output);
                return new ProposalValidationResult(false, messages, errors);
            }

            if (proposal.RequiresEfMigration)
            {
                var migrationsDirectory = Path.Combine(
                    workspace,
                    "src",
                    "TrialFlow.Infrastructure",
                    "Persistence",
                    "Migrations");
                var migrationFilesBefore = SnapshotMigrationFiles(migrationsDirectory);
                var migrationName = $"SddProposal_{DateTime.UtcNow:yyyyMMddHHmmss}";

                var migration = await RunDotnetAsync(
                    workspace,
                    [
                        "ef",
                        "migrations",
                        "add",
                        migrationName,
                        "--project",
                        "src/TrialFlow.Infrastructure/TrialFlow.Infrastructure.csproj",
                        "--startup-project",
                        "src/TrialFlow.Web/TrialFlow.Web.csproj",
                        "--output-dir",
                        "Persistence/Migrations",
                        "--no-build"
                    ]);
                messages.Add(Describe("dotnet ef migrations add", migration));
                if (migration.ExitCode != 0)
                {
                    errors.Add(migration.Output);
                    return new ProposalValidationResult(false, messages, errors);
                }

                AddGeneratedMigrations(
                    workspace,
                    migrationsDirectory,
                    migrationFilesBefore,
                    proposal.Changes,
                    errors);
                if (errors.Count > 0)
                {
                    return new ProposalValidationResult(false, messages, errors);
                }

                var migrationBuild = await RunDotnetAsync(
                    workspace,
                    ["build", "TrialFlow.slnx", "--no-restore"]);
                messages.Add(Describe("dotnet build (generated migration)", migrationBuild));
                if (migrationBuild.ExitCode != 0)
                {
                    errors.Add(migrationBuild.Output);
                    return new ProposalValidationResult(false, messages, errors);
                }
            }

            var tests = await RunDotnetAsync(
                workspace,
                ["test", "TrialFlow.slnx", "--no-build", "--no-restore"]);
            messages.Add(Describe("dotnet test", tests));
            if (tests.ExitCode != 0)
            {
                errors.Add(tests.Output);
            }

            return new ProposalValidationResult(errors.Count == 0, messages, errors);
        }
        finally
        {
            Directory.Delete(workspace, recursive: true);
        }
    }

    private static void CopyWorkspace(string sourceRoot, string destinationRoot)
    {
        foreach (var file in Directory.EnumerateFiles(sourceRoot))
        {
            File.Copy(
                file,
                Path.Combine(destinationRoot, Path.GetFileName(file)));
        }

        foreach (var directory in new[] { "src", "tests" })
        {
            var source = Path.Combine(sourceRoot, directory);
            if (Directory.Exists(source))
            {
                CopyDirectory(source, Path.Combine(destinationRoot, directory));
            }
        }
    }

    private static void CopyDirectory(string sourceRoot, string destinationRoot)
    {
        var pending = new Stack<(string Source, string Destination)>();
        pending.Push((sourceRoot, destinationRoot));

        while (pending.TryPop(out var current))
        {
            Directory.CreateDirectory(current.Destination);
            foreach (var entry in Directory.EnumerateFileSystemEntries(current.Source))
            {
                var attributes = File.GetAttributes(entry);
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                {
                    continue;
                }

                var name = Path.GetFileName(entry);
                if ((attributes & FileAttributes.Directory) != 0)
                {
                    if (name is "bin" or "obj" or "App_Data" or "node_modules")
                    {
                        continue;
                    }

                    pending.Push((
                        entry,
                        Path.Combine(current.Destination, name)));
                }
                else
                {
                    File.Copy(
                        entry,
                        Path.Combine(current.Destination, name));
                }
            }
        }
    }

    private static void ApplyChanges(
        string workspace,
        IEnumerable<CodeChange> changes,
        ICollection<string> errors)
    {
        var workspacePrefix = Path.GetFullPath(workspace) + Path.DirectorySeparatorChar;

        foreach (var change in changes)
        {
            var path = Path.GetFullPath(Path.Combine(
                workspace,
                change.FilePath.Replace('/', Path.DirectorySeparatorChar)));

            if (!path.StartsWith(workspacePrefix, StringComparison.Ordinal))
            {
                errors.Add($"Proposed path escapes the temporary workspace: '{change.FilePath}'.");
                continue;
            }

            var exists = File.Exists(path);
            switch (change.Action)
            {
                case "Create" when exists:
                    errors.Add($"Create target already exists: '{change.FilePath}'.");
                    break;
                case "Create":
                case "Modify":
                    if (change.Action == "Modify" && !exists)
                    {
                        errors.Add($"Modify target does not exist: '{change.FilePath}'.");
                        break;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    File.WriteAllText(path, change.Content);
                    break;
                case "Delete" when exists:
                    File.Delete(path);
                    break;
                case "Delete":
                    errors.Add($"Delete target does not exist: '{change.FilePath}'.");
                    break;
                default:
                    errors.Add(
                        $"Unsupported action '{change.Action}' for '{change.FilePath}'.");
                    break;
            }
        }
    }

    private static Dictionary<string, string> SnapshotMigrationFiles(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        return Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
            .ToDictionary(
                path => Path.GetRelativePath(directory, path),
                File.ReadAllText,
                StringComparer.Ordinal);
    }

    private static void AddGeneratedMigrations(
        string workspace,
        string migrationsDirectory,
        IReadOnlyDictionary<string, string> filesBefore,
        ICollection<CodeChange> changes,
        ICollection<string> errors)
    {
        var addedCount = 0;
        foreach (var path in Directory.EnumerateFiles(
                     migrationsDirectory,
                     "*.cs",
                     SearchOption.AllDirectories))
        {
            var relativeMigrationPath = Path.GetRelativePath(migrationsDirectory, path);
            var content = File.ReadAllText(path);
            if (filesBefore.TryGetValue(relativeMigrationPath, out var previousContent)
                && string.Equals(previousContent, content, StringComparison.Ordinal))
            {
                continue;
            }

            changes.Add(new CodeChange
            {
                FilePath = Path.GetRelativePath(workspace, path)
                    .Replace(Path.DirectorySeparatorChar, '/'),
                Action = filesBefore.ContainsKey(relativeMigrationPath)
                    ? "Modify"
                    : "Create",
                Content = content,
                Reason = "Generated by the EF Core migration tooling."
            });
            addedCount++;
        }

        if (addedCount == 0)
        {
            errors.Add("EF tooling completed without producing migration changes.");
        }
    }

    private static async Task<CommandResult> RunDotnetAsync(
        string workingDirectory,
        IReadOnlyCollection<string> arguments)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Could not start the dotnet process.");
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        return new CommandResult(
            process.ExitCode,
            $"{await standardOutput}\n{await standardError}".Trim());
    }

    private static string Describe(string command, CommandResult result)
    {
        return $"{command}: {(result.ExitCode == 0 ? "PASS" : "FAIL")}";
    }

    private sealed record CommandResult(int ExitCode, string Output);
}

internal sealed record ProposalValidationResult(
    bool Passed,
    List<string> Messages,
    List<string> Errors);
