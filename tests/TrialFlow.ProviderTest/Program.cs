using TrialFlow.SddEngine.Agents.Developer;
using TrialFlow.SddEngine.Providers.OpenRouter;
using TrialFlow.ProviderTest;

var specification = """
    Add an optional free-text question to the screening form
    asking what medications the subject is currently taking.

    The answer must be saved with the screening and displayed
    when viewing a saved screening.
    """;

// Load the relevant existing application source code.
var repositoryFiles = new[]
{
    "src/TrialFlow.Domain/Entities/Screening.cs",
    "src/TrialFlow.Infrastructure/Persistence/ScreeningConfiguration.cs",
    "src/TrialFlow.Infrastructure/Persistence/TrialFlowDbContext.cs",
    "src/TrialFlow.Web/Pages/Screenings/Create.cshtml",
    "src/TrialFlow.Web/Pages/Screenings/Create.cshtml.cs",
    "src/TrialFlow.Web/Pages/Screenings/Details.cshtml",
    "src/TrialFlow.Web/Pages/Screenings/Details.cshtml.cs"
};

var repositoryContext = string.Join(
    "\n\n",
    repositoryFiles.Select(path =>
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"Repository context file was not found: {path}");
        }

        return $"===== {path} =====\n{File.ReadAllText(path)}";
    }));

Console.WriteLine("TRIALFLOW — SPEC-DRIVEN DEVELOPMENT");
Console.WriteLine("===================================\n");

Console.WriteLine("BUSINESS SPECIFICATION");
Console.WriteLine(specification);

Console.WriteLine("\nSTEP 1: DEVELOPER");
Console.WriteLine("Reading specification and repository source...\n");

var chatClient = OpenRouterChatClientFactory.Create();
var developer = new DeveloperAgent(chatClient);

var development = await developer.DevelopAsync(
    specification,
    repositoryContext);

Console.WriteLine("DEVELOPER PROPOSAL");
Console.WriteLine("==================");
Console.WriteLine($"Summary: {development.Summary}");
Console.WriteLine($"Proposed files: {development.Changes.Count}");

foreach (var change in development.Changes)
{
    Console.WriteLine($"\n{change.Action}: {change.FilePath}");
    Console.WriteLine($"Reason: {change.Reason}");

    if (change.Action != "Delete")
    {
        Console.WriteLine("----- COMPLETE PROPOSED FILE CONTENT -----");
        Console.WriteLine(change.Content);
        Console.WriteLine("------------------------------------------");
    }
}

foreach (var note in development.ImplementationNotes)
{
    Console.WriteLine($"\nNOTE: {note}");
}

foreach (var issue in development.UnresolvedIssues)
{
    Console.WriteLine($"\nUNRESOLVED: {issue}");
}

foreach (var error in development.ValidationErrors)
{
    Console.WriteLine($"\nVALIDATION ERROR: {error}");
}

Console.WriteLine(
    $"\nEF migration required: {development.RequiresEfMigration}");

if (!development.Completed)
{
    Console.WriteLine("\nRESULT: Developer proposal is incomplete.");
    Environment.ExitCode = 1;
    return;
}

Console.WriteLine("\nSTEP 2: HUMAN REVIEW");
Console.WriteLine("====================");
Console.WriteLine("Review the proposed changes above.");
Console.WriteLine("No changes have been applied to the actual repository.");
Console.Write("\nRun temporary-workspace verification? (y/N): ");

var approval = Console.ReadLine();

if (!string.Equals(approval?.Trim(), "y", StringComparison.OrdinalIgnoreCase))
{
    Console.WriteLine("\nVerification cancelled. No repository files were changed.");
    return;
}

Console.WriteLine("\nSTEP 3: DETERMINISTIC VERIFICATION");
Console.WriteLine("==================================");
Console.WriteLine("Creating temporary workspace and applying proposal...\n");

var proposalValidation = await ProposalValidationHarness.ValidateAsync(
    Directory.GetCurrentDirectory(),
    development);

foreach (var message in proposalValidation.Messages)
{
    Console.WriteLine(message);
}

foreach (var error in proposalValidation.Errors)
{
    Console.WriteLine($"\nVERIFICATION ERROR: {error}");
}

Console.WriteLine("\nFINAL RESULT");
Console.WriteLine("============");

if (proposalValidation.Passed)
{
    Console.WriteLine("PASS: Proposal passed temporary-workspace verification.");
    Console.WriteLine("Human review and approval are still required before applying changes.");
}
else
{
    Console.WriteLine("FAIL: Proposal did not pass verification.");
    Environment.ExitCode = 1;
}
