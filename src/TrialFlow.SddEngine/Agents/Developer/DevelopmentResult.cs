namespace TrialFlow.SddEngine.Agents.Developer;

public sealed class DevelopmentResult
{
    public string Summary { get; set; } = string.Empty;

    public List<CodeChange> Changes { get; set; } = [];

    public List<string> ImplementationNotes { get; set; } = [];

    public List<string> UnresolvedIssues { get; set; } = [];

    public List<string> ValidationErrors { get; set; } = [];

    public bool RequiresEfMigration { get; set; }

    public bool Completed { get; set; }
}

public sealed class CodeChange
{
    public string FilePath { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}
