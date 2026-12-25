# 08 — Git, branches, and worktrees

This guide explains the Git concepts used by TrialFlow. Commands are shown for PowerShell and macOS/Linux terminals where they differ.

## 1. What is Git?

Git is a version-control system. It records changes to files over time so developers can inspect history, collaborate, experiment, and recover earlier versions.

A Git **repository** contains the project and its history.

A **working directory** is the folder where you edit files.

The **staging area** is where you select the changes that will go into the next commit.

A **commit** is a named snapshot in the repository history.

The basic flow is:

```text
Edit files
   |
   v
Working directory
   |
   | git add
   v
Staging area
   |
   | git commit
   v
Commit history
```

## 2. The most useful commands

Run these from inside a repository.

| Command | Meaning |
|---|---|
| `git status` | Show changed, staged, and untracked files |
| `git branch` | List local branches |
| `git branch --show-current` | Show the current branch |
| `git log --oneline` | Show compact commit history |
| `git diff` | Show unstaged tracked-file changes |
| `git diff --staged` | Show staged changes |
| `git add filename` | Stage one file |
| `git add .` | Stage changes under the current directory |
| `git commit -m "message"` | Create a commit from staged changes |
| `git fetch` | Download remote branch/history updates without merging |
| `git pull` | Fetch and integrate remote changes |
| `git push` | Publish local commits to the remote |
| `git restore filename` | Discard unstaged changes to a tracked file — destructive |

Before using a destructive command, inspect `git status` and understand what will be lost.

`git diff` does not display untracked files. `git status` does.

## 3. What is a branch?

A branch is a movable name pointing to a line of commits. It lets you work on a change without changing the branch used for other work.

A simple mental model:

- `main`: stable baseline.
- `sdd-engine`: development of the SDD capability.
- `trialflow-proposal-medications`: proposed medication feature.

A branch is not a separate copy of every file by itself. Switching branches changes which commit your working directory represents.

Create and switch to a new branch:

```bash
git switch -c feature/my-change
```

Switch to an existing branch:

```bash
git switch main
```

List branches:

```bash
git branch
```

Do not switch away casually when you have uncommitted changes. Git may block the switch if changes would be overwritten. Commit, safely stash, or otherwise preserve the work first. Never use `reset --hard` or `git clean` as a routine fix.

## 4. Why use branches for AI-generated changes?

AI-generated code should be isolated so it can be reviewed independently.

A safer arrangement is:

```text
main
 |
 +--- sdd-engine
          |
          +--- trialflow-proposal-medications
```

The proposal branch can be reviewed, tested, amended, committed, or discarded without directly changing the baseline branch.

A branch is not a substitute for a backup or review. It is a way to organize history and isolate work.

## 5. What is a Git worktree?

Normally, one repository folder has one branch checked out at a time. A Git worktree lets the same repository have multiple working directories checked out on different branches simultaneously.

In this project:

```text
Parent folder
|
+-- TrialFlow/             -> sdd-engine
|
+-- TrialFlow-Proposals/   -> trialflow-proposal-medications
```

Both folders are linked to the same underlying Git repository. They are separate working directories, not two unrelated clones.

This is why you can leave the original SDD development folder on `sdd-engine` while inspecting the generated proposal in `TrialFlow-Proposals`.

## 6. Worktree commands

List worktrees:

```bash
git worktree list
```

Create a new branch and worktree from `sdd-engine`:

```bash
git worktree add -b trialflow-proposal-medications ../TrialFlow-Proposals sdd-engine
```

Add a worktree for a branch that already exists:

```bash
git worktree add ../TrialFlow-Proposals trialflow-proposal-medications
```

Remove a worktree after preserving any work you need:

```bash
git worktree remove ../TrialFlow-Proposals
```

Removing a worktree does not automatically delete its branch. To delete a branch after it is no longer needed:

```bash
git branch -d trialflow-proposal-medications
```

Git will refuse to delete a branch if it considers it unmerged. Do not force-delete it unless you understand and intend to discard that branch history.

## 7. PowerShell equivalents

Git commands are the same in PowerShell and macOS/Linux terminals. Paths differ:

PowerShell:

```powershell
cd ..\TrialFlow-Proposals
git status
```

macOS/Linux:

```bash
cd ../TrialFlow-Proposals
git status
```

For the current prototype, run the SDD command from the original `TrialFlow` directory because its target path is relative to that directory.

## 8. A safe review sequence

Before reviewing a proposal:

```bash
git worktree list
git -C ../TrialFlow-Proposals branch --show-current
git -C ../TrialFlow-Proposals status
git -C ../TrialFlow-Proposals diff
```

Then inspect untracked files and generated migrations as well. `git diff` alone does not show untracked files.

When you are satisfied:

```bash
git -C ../TrialFlow-Proposals add <files-you-reviewed>
git -C ../TrialFlow-Proposals diff --staged
git -C ../TrialFlow-Proposals commit -m "Add current medications to screening"
```

Only commit after you have reviewed the staged diff and are ready to record the change.

Push the branch only when you intend to publish it:

```bash
git -C ../TrialFlow-Proposals push -u origin trialflow-proposal-medications
```

## 9. The current TrialFlow folders

At the time this documentation was prepared:

- `~/TrialFlow` is on `sdd-engine`.
- `~/TrialFlow-Proposals` is on `trialflow-proposal-medications`.
- The original `TrialFlow` folder has uncommitted changes in the provider-test runner and proposal harness, plus the untracked `specs/` directory.
- The proposal worktree contains the uncommitted medications proposal and its generated migration.

Preserve these changes. Do not reset, clean, stash, or remove either worktree as part of documentation setup.
