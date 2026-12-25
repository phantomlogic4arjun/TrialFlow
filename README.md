# TrialFlow

**TrialFlow is a .NET screening application used to explore Spec-Driven Development (SDD).**

The project demonstrates a deliberately small AI-assisted development loop:

1. A person writes a business specification.
2. One AI Developer agent proposes code changes.
3. A deterministic verification harness tests those changes in a temporary copy.
4. A person reviews and approves the verified proposal.
5. The proposal is applied to a separate Git worktree.
6. A person can inspect, test, commit, or reject the changes.

The goal is not to let an AI make uncontrolled changes to the application. The goal is to turn a written requirement into a reviewable, testable proposal while keeping people in control.

> **Prototype status:** The current command-line workflow is a proof of concept. It uses a fixed set of application source files and a feature-specific proposal worktree/branch. It is not yet a general-purpose SDD platform.

## What is in the repository?

| Area | Responsibility |
|---|---|
| `src/TrialFlow.Domain` | Core screening domain model and business rules |
| `src/TrialFlow.Infrastructure` | EF Core persistence, database context, configuration, migrations |
| `src/TrialFlow.Web` | ASP.NET Core web application |
| `src/TrialFlow.SddEngine` | AI Developer agent, result contracts, and model-provider factories |
| `tests/TrialFlow.UnitTests` | Unit tests |
| `tests/TrialFlow.IntegrationTests` | Integration tests |
| `tests/TrialFlow.ProviderTest` | Command-line SDD workflow and proposal verification harness |
| `specs/` | Human-written business specifications |
| `docs/` | Project and workflow documentation |
## Architecture at a glance

```text
Human-written specification
            |
            v
ProviderTest command-line runner
            |
            v
AI Developer agent (IChatClient)
            |
            v
Structured DevelopmentResult proposal
            |
            v
Temporary repository copy
            |
            +--> dotnet restore
            +--> dotnet build
            +--> optional EF migration generation
            +--> dotnet build
            +--> dotnet test
            |
            v
Human reviews verification result
            |
            v
Separate proposal Git worktree
            |
            v
Human reviews and manually tests the change
            |
            v
Human decides whether to commit
```

The SDD engine uses `Microsoft.Extensions.AI`'s `IChatClient` abstraction. The current command-line workflow uses OpenRouter. An Ollama provider factory also exists.

## Requirements

- .NET 10 SDK
- Git
- An OpenRouter API key for the current command-line workflow
- EF Core command-line tooling when the workflow needs to generate migrations
- Windows 10/11, macOS, or another supported .NET environment

See [Windows setup](docs/04-windows-setup.md), [configuration](docs/05-configuration.md), and [the complete workflow](docs/03-workflow.md).

## Quick start

Clone the repository:

```bash
git clone https://github.com/phantomlogic4arjun/TrialFlow.git
cd TrialFlow
git switch sdd-engine
```

Set the OpenRouter key in the current terminal session.

PowerShell:

```powershell
$env:OPENROUTER_API_KEY = "your-key"
```

macOS/Linux:

```bash
export OPENROUTER_API_KEY="your-key"
```

Create the proposal worktree expected by the current prototype:

```bash
git worktree add -b trialflow-proposal-medications ../TrialFlow-Proposals sdd-engine
```

Run the existing specification from the repository root:

```bash
dotnet run --project tests/TrialFlow.ProviderTest -- specs/add-medications.md
```

The runner asks for human approval before verification and again before applying verified changes. Read the prompts carefully. Do not approve a proposal you have not reviewed.

**Important:** The runner currently expects the sibling directory `../TrialFlow-Proposals` and branch `trialflow-proposal-medications`. It is not yet configurable for arbitrary worktree paths or feature branches.

## Current demonstration

The sample specification, `specs/add-medications.md`, asks for an optional free-text current-medications field on a screening record. The generated proposal touched the domain entity, EF configuration and migration, create page, and details page.

The proposal was verified in a temporary workspace, applied to the proposal worktree after approval, built and tested, and manually smoke-tested in the browser. A sample eligible screening was saved with `Metformin 500mg, Vitamin D`.

That manual check demonstrated the happy path. It did not establish that every edge case has dedicated automated coverage.

## Documentation

- [01 — SDD fundamentals](docs/01-sdd-fundamentals.md)
- [02 — Architecture](docs/02-architecture.md)
- [03 — End-to-end workflow](docs/03-workflow.md)
- [04 — Windows setup](docs/04-windows-setup.md)
- [05 — Providers, models, and secrets](docs/05-configuration.md)
- [06 — Medications feature walkthrough](docs/06-example-medications-feature.md)
- [07 — Limitations and roadmap](docs/07-limitations-and-roadmap.md)
- [08 — Git, branches, and worktrees](docs/08-git-and-branches.md)

## Safety principles

- A specification is written and reviewed by a person.
- AI output is a proposal, not proof of correctness.
- Build and test commands run outside the model's claims, in a temporary workspace.
- A human approves applying changes to the proposal worktree.
- The workflow does not automatically commit or push generated code.
- Never put API keys in source files, specifications, screenshots, or Git commits.
