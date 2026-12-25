# 06 — Example: add current medications to screening

This document records the first end-to-end feature experiment using the TrialFlow SDD workflow.

## Business request

The source specification is `specs/add-medications.md`:

```markdown
# Add Current Medications to Screening

Add an optional free-text question to the screening form
asking what medications the subject is currently taking.

The answer must be saved with the screening and displayed
when viewing a saved screening.

Preserve existing eligibility rules and behavior.
```

The request describes the outcome, not the exact files or database implementation.

## Proposal produced by the Developer

The AI Developer proposed changes across the application:

1. `src/TrialFlow.Domain/Entities/Screening.cs`
   - Added nullable `CurrentMedications`.
   - Added a constructor overload accepting the new value.
   - Kept the original three-argument constructor.
   - Trimmed the value and represented blank input as `null`.

2. `src/TrialFlow.Infrastructure/Persistence/ScreeningConfiguration.cs`
   - Configured the new property as optional.

3. `src/TrialFlow.Web/Pages/Screenings/Create.cshtml.cs`
   - Added a bound nullable property.
   - Passed the value to the new constructor overload.
   - Preserved the existing eligible-only save behavior.

4. `src/TrialFlow.Web/Pages/Screenings/Create.cshtml`
   - Added an optional free-text textarea.

5. `src/TrialFlow.Web/Pages/Screenings/Details.cshtml`
   - Displayed the saved value.
   - Displayed “Not provided” when there was no value.
   - Preserved line breaks in the displayed text.

The model indicated that an EF Core migration was required.

## Verification in a temporary workspace

The harness ran:
- `dotnet restore` — passed.
- `dotnet build` with proposed changes — passed.
- EF Core migration generation — passed.
- `dotnet build` after migration generation — passed.
- `dotnet test` — passed.

The generated migration added a nullable text column:

```sql
ALTER TABLE "Screenings" ADD "CurrentMedications" TEXT NULL;
```

The harness performed this work in its temporary copy before applying the proposal to the separate proposal worktree.

## Human approval and application

After the proposal passed verification, the user approved applying it to the proposal worktree.

The worktree was `TrialFlow-Proposals` on branch `trialflow-proposal-medications`.

The applied proposal consisted of eight files:
- Six modified tracked files, including the entity, EF model snapshot, configuration, and Razor page files.
- Two new migration files.

The SDD harness did not create a Git commit.

## Manual smoke test

In the proposal worktree:
- `dotnet build` succeeded.
- `dotnet test` succeeded (four tests were reported at that point).
- The EF migration was applied to the proposal worktree's local SQLite database.
- The web application was started.
- An eligible screening was submitted with:
  - Age: 35
  - Informed consent: checked
  - Previously participated: unchecked
  - Current medications: `Metformin 500mg, Vitamin D`

The user confirmed that the changes appeared to work.

## What this experiment demonstrated

- A short business specification can lead to a coordinated multi-file proposal.
- The proposal can include a domain change, UI change, persistence configuration, and migration.
- Build and test commands can be run before applying the proposal to the feature worktree.
- Git worktrees keep the proposal separate from the original SDD development directory.
- Human review and manual browser testing remain part of the process.

## What it did not prove

- It did not prove every edge case has automated coverage.
- It did not manually test every blank, whitespace, or ineligible-screening scenario.
- It did not establish that arbitrary future specifications will work with the fixed source context.
- It did not establish that the prototype can safely handle every kind of migration or file operation.

These are useful next test cases and engineering improvements.
