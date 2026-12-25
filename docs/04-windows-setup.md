# 04 — Windows setup and reproduction guide

These instructions use Windows 10/11 and PowerShell. The same workflow can run on macOS or Linux with equivalent shell commands.

## 1. Install prerequisites

Install:

1. **Git for Windows** — includes Git and Git Bash. PowerShell is fine for the commands below.
2. **.NET 10 SDK** — install the SDK, not only the runtime.
3. A code editor such as Visual Studio or Visual Studio Code (optional but recommended).

After installation, open a new PowerShell window and check:

```powershell
git --version
dotnet --version
```

The repository targets .NET 10 (`net10.0`). If `dotnet --version` reports an older major version, install the .NET 10 SDK.

## 2. Clone the repository

```powershell
git clone https://github.com/phantomlogic4arjun/TrialFlow.git
cd TrialFlow
```

Check available local branches:

```powershell
git branch
```

Switch to the SDD implementation branch:

```powershell
git switch sdd-engine
```

If the branch is not present locally but exists on the remote, fetch first:

```powershell
git fetch origin
git switch --track origin/sdd-engine
```

## 3. Configure OpenRouter

The current command-line runner uses OpenRouter.

Create an API key in your OpenRouter account. Keep it private. Do not put it in a source file, Markdown specification, Git-tracked settings file, or screenshot.

For the current PowerShell window only:

```powershell
$env:OPENROUTER_API_KEY = "paste-your-key-here"
```

Check that it is set without printing the secret:

```powershell
if ([string]::IsNullOrWhiteSpace($env:OPENROUTER_API_KEY)) {
    Write-Host "OPENROUTER_API_KEY is missing"
} else {
    Write-Host "OPENROUTER_API_KEY is configured"
}
```

This environment variable is temporary and disappears when that terminal window is closed.

For a persistent user-level environment variable, use Windows **Settings → System → About → Advanced system settings → Environment Variables**, then add a user variable named `OPENROUTER_API_KEY`. Close and reopen PowerShell afterward.

Avoid entering a real key into a command that you intend to save in shell history or share with someone else. Never send the key to another person or paste it into a ChatGPT conversation.

## 4. Create the proposal worktree

The current prototype expects a sibling folder named `TrialFlow-Proposals` and a branch named `trialflow-proposal-medications`.

From the `TrialFlow` repository root:

```powershell
git worktree add -b trialflow-proposal-medications ..\TrialFlow-Proposals sdd-engine
```

This creates a second working directory on a separate branch. It does not copy the `.git` database into an unrelated repository; Git manages both worktrees as linked working directories.

Check:

```powershell
git worktree list
```

Expected conceptually:
- `TrialFlow` — `sdd-engine`
- `TrialFlow-Proposals` — `trialflow-proposal-medications`

If Git says the branch already exists, do not delete it automatically. Inspect `git branch` and `git worktree list` first. You may need to add the existing branch with `git worktree add ..\TrialFlow-Proposals trialflow-proposal-medications`.

## 5. Restore and build

From the original `TrialFlow` directory:

```powershell
dotnet restore
dotnet build
dotnet test
```

Resolve any environment or build errors before running the SDD workflow.

## 6. Run the SDD workflow

The sample specification is already in the repository:

```powershell
specs\add-medications.md
```

Run:

```powershell
dotnet run --project tests/TrialFlow.ProviderTest -- specs/add-medications.md
```

The program will:
- Read the specification.
- Ask the model to produce a proposal.
- Display the proposal.
- Ask whether to run verification in a temporary workspace.
- If verification succeeds, ask whether to apply the changes to `..\TrialFlow-Proposals`.

Read each prompt and proposal. Do not automatically approve output you have not reviewed.

## 7. Inspect and run the proposal

Open a second PowerShell window or change directory after the runner finishes:

```powershell
cd ..\TrialFlow-Proposals
git status
git diff
dotnet build
dotnet test
```

If the proposal includes an EF Core migration, update the local SQLite database:

```powershell
dotnet ef database update --project src/TrialFlow.Infrastructure/TrialFlow.Infrastructure.csproj --startup-project src/TrialFlow.Web/TrialFlow.Web.csproj
```

Then start the web app:

```powershell
dotnet run --project src/TrialFlow.Web
```

Open the localhost URL printed by the application.

The database is local to the proposal worktree under `src/TrialFlow.Web/App_Data/`. It is ignored by Git.

## 8. EF Core command-line tool

If `dotnet ef` is not recognized, install the EF tool version compatible with the EF Core packages used by the repository. First inspect package versions in the project files. Then install the matching major/minor tool version, for example:

```powershell
dotnet tool install --global dotnet-ef --version <matching-version>
```

Do not guess a version if the project package version differs. After installation, open a new terminal and check:

```powershell
dotnet ef --version
```

## 9. Stop and clean up

Stop a running web server with `Ctrl+C`.

Do not remove a worktree that contains changes you want to keep. Before cleanup, inspect:

```powershell
git -C ..\TrialFlow-Proposals status
git worktree list
```

See [Git and worktrees](08-git-and-branches.md) for safe branch and worktree operations.
