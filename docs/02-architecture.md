# 02 — TrialFlow architecture

## Design intent

The prototype intentionally uses a small architecture:

1. One AI Developer agent.
2. One structured result contract.
3. One deterministic proposal-verification harness.
4. Git worktrees to isolate generated changes.
5. Human approval before applying changes.

It does not currently use a multi-agent planning team, autonomous QA agent, custom diff UI, or custom IDE extension.

## Application projects

### `TrialFlow.Domain`

Contains the core screening domain model, including `Screening` and its business behavior. Domain rules should not depend on the web UI or database provider.

### `TrialFlow.Infrastructure`

Contains EF Core persistence:
- `TrialFlowDbContext`
- Entity configuration
- Database sequence support
- EF Core migrations

The web app currently uses SQLite. Its database file is placed under:

```text
src/TrialFlow.Web/App_Data/trialflow.db
```

The local database is ignored by Git through the `*.db` rule.

### `TrialFlow.Web`

The ASP.NET Core web application. Razor Pages implement screening creation and viewing.

The web application's `Program.cs` configures the SQLite database and application services.

### `TrialFlow.SddEngine`

Contains the AI development capability:
- `Agents/Developer/DeveloperAgent.cs`
- `Agents/Developer/DevelopmentResult.cs`
- `Providers/OpenRouter/OpenRouterChatClientFactory.cs`
- `Providers/Ollama/OllamaChatClientFactory.cs`

The Developer agent consumes a specification and repository context, then returns a structured proposal.

## SDD runner and harness

### `tests/TrialFlow.ProviderTest`

Despite being under the `tests` directory, this project is also the current command-line entry point for the SDD workflow.

`Program.cs`:
- Requires one specification file path.
- Reads the specification.
- Loads a fixed set of application source files as context.
- Creates the OpenRouter-backed Developer agent.
- Prints the proposal.
- Requests approval to run temporary-workspace validation.
- Requests approval to apply verified changes to the proposal worktree.

The current runner uses a fixed sibling worktree path and expected branch. This is a prototype constraint.

### `ProposalValidationHarness`

The harness performs checks independently of the AI model:

1. Validates that the proposal has changes and does not contain blocking unresolved issues or validation errors.
2. Creates a temporary repository workspace.
3. Copies the repository content needed for restore/build/test, excluding generated and local folders such as `bin`, `obj`, `App_Data`, and `node_modules`.
4. Applies proposed create/modify/delete operations to the temporary copy, with a path traversal guard.
5. Runs `dotnet restore`.
6. Runs `dotnet build`.
7. If requested, generates an EF Core migration in the temporary copy.
8. Rebuilds after migration generation.
9. Runs `dotnet test`.
10. Cleans up the temporary workspace.

When validation succeeds and a person approves, the harness checks the target worktree:
- It exists and is a Git worktree.
- It is on the expected branch.
- It has a clean working tree.
- The requested file operations are valid.

It then applies the changes. It does not create a Git commit.

## Structured proposal

The `DevelopmentResult` contract includes:

- `Summary`
- `Changes`
- `ImplementationNotes`
- `UnresolvedIssues`
- `ValidationErrors`
- `RequiresEfMigration`
- `Completed`

Each change includes:
- `FilePath`
- `Action`
- `Content`
- `Reason`

The proposal is data that the harness can inspect and apply. It is not an instruction to bypass verification.

## Model abstraction

The agent uses `Microsoft.Extensions.AI`'s `IChatClient`. This separates the agent's conversation code from a specific model vendor.

The OpenRouter factory uses the OpenAI-compatible .NET client and the OpenRouter endpoint. It reads `OPENROUTER_API_KEY` from the process environment.

An Ollama factory is also present. The current CLI runner selects OpenRouter directly; having an Ollama factory in the repository does not mean provider selection is already a configurable CLI option.

## Data flow

```text
specification file
       |
       v
CLI runner reads specification + fixed source context
       |
       v
DeveloperAgent.DevelopAsync(...)
       |
       v
IChatClient -> selected model provider
       |
       v
structured DevelopmentResult
       |
       v
ProposalValidationHarness
       |
       +--> temporary copy: restore/build/migration/build/test
       |
       v
human approval
       |
       v
proposal worktree: apply changes
       |
       v
human review and manual testing
```

## Why separate the model from verification?

The model is useful for interpreting requirements and proposing code. It should not be treated as the authority on whether its own output compiles.

The harness uses ordinary tools—.NET CLI, EF tooling, tests, and Git checks—to provide evidence independent of the model's description.
