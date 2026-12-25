# 03 — End-to-end SDD workflow

This guide describes the workflow implemented by the current prototype.

## Before starting

From the original repository directory:
- Confirm you are on the `sdd-engine` branch.
- Confirm the working tree is in the state you expect.
- Ensure the proposal worktree exists at the expected sibling path.
- Ensure `OPENROUTER_API_KEY` is available in the current terminal.
- Ensure the proposal worktree is clean before the harness attempts to apply changes.

Useful commands:

```bash
git status
git branch --show-current
git worktree list
```

The harness refuses to apply changes to a dirty proposal worktree. This is intentional: it avoids mixing a new generated proposal with existing uncommitted work.

## Step 1 — Write the specification

Create a Markdown file under `specs/`, for example:

```text
specs/add-medications.md
```

Describe user-visible behavior and rules. Avoid prescribing code structure unless there is a genuine technical constraint.

Review the specification before running the model. Missing requirements become assumptions or omissions.

## Step 2 — Run the Developer agent

From the repository root:

```bash
dotnet run --project tests/TrialFlow.ProviderTest -- specs/add-medications.md
```

The current CLI expects exactly one argument: the path to the specification file.

The runner reads the specification and a fixed set of source files, then calls the Developer agent.

## Step 3 — Review the proposal

The Developer returns a structured result. Review:
- Summary: does it describe the intended change?
- Changes: are all relevant files included?
- Reasons: does each file change make sense?
- Implementation notes: are assumptions visible?
- Unresolved issues: are there questions that should be answered first?
- Validation errors: did the agent identify problems?
- Migration flag: is a database schema change expected?

Do not treat a polished explanation as proof of correctness. The code still needs independent verification.

## Step 4 — Approve temporary verification

The runner asks whether it may validate the proposal.

If approved, the harness creates a temporary workspace and applies the proposed changes there—not in the original development worktree and not yet in the proposal worktree.

It runs restore and build, generates an EF migration if requested, builds again, and runs tests.

If a command fails, the proposal should not be applied. Investigate the failure and revise the specification or implementation.

## Step 5 — Review verification results

A passing result means the temporary copy passed the commands that the harness ran. It does not mean every business acceptance criterion has been tested.

Review the actual output. If a migration was generated, inspect its contents and verify that it matches the intended schema change.

## Step 6 — Approve applying to the proposal worktree

After successful verification, the runner asks for a second approval.

The harness checks that the target is the expected Git worktree, on the expected branch, and clean. It then applies the verified file changes.

The current prototype targets:

```text
../TrialFlow-Proposals
```

on branch:

```text
trialflow-proposal-medications
```

These values are currently hardcoded in the runner.

## Step 7 — Review the proposal branch

Change into the proposal worktree:

```bash
cd ../TrialFlow-Proposals
git status
git diff
git diff --stat
```

Remember that `git diff` does not show untracked files. Use:

```bash
git status --short
```

to see both modified and untracked files.

Inspect generated migrations, domain changes, UI changes, and tests. Run the app and test the feature manually.

For the sample application:

```bash
dotnet build
dotnet test
dotnet ef database update \
  --project src/TrialFlow.Infrastructure/TrialFlow.Infrastructure.csproj \
  --startup-project src/TrialFlow.Web/TrialFlow.Web.csproj
dotnet run --project src/TrialFlow.Web
```

The application prints its local URL. Open that URL in a browser.

## Step 8 — Decide what happens next

The SDD runner does not commit or push.

After review, the human developer can:
- Make additional edits.
- Add tests.
- Run manual checks.
- Stage selected files.
- Commit the change.
- Push the branch and open a pull request.
- Reject the proposal and remove the worktree/branch when safe.

Do not commit merely because the automated harness passed.

## Failure and recovery

- **Missing API key:** configure `OPENROUTER_API_KEY` in the terminal and rerun.
- **Model/API error:** check the key, account access, model availability, and provider response.
- **Build/test failure:** inspect the first meaningful error; do not apply the proposal.
- **Target worktree dirty:** review and safely preserve or finish existing work before trying again. Do not blindly discard it.
- **Wrong branch:** inspect `git worktree list` and `git branch --show-current`; do not force the harness to apply to an unintended branch.
- **Unexpected migration:** inspect the generated migration and model snapshot before applying it to a real database.
