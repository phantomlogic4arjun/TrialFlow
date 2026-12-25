# 07 — Current limitations and roadmap

## Current capabilities

The prototype demonstrates:
- A human-authored Markdown specification.
- One AI Developer agent.
- A structured proposal contract.
- OpenRouter integration through `IChatClient`.
- An Ollama provider factory.
- Temporary-workspace restore/build/migration/build/test verification.
- A second human approval before applying changes.
- A separate Git worktree for proposed changes.
- Git branch and clean-working-tree checks before application.
- No automatic commit or push.

## Current limitations

### Fixed source context

The command-line runner reads a fixed set of application files. It does not yet search the repository to discover all relevant files.

Consequences:
- A feature touching a file outside the supplied context may be missed.
- The model may not see a related abstraction or test.
- The source list must be maintained as the application evolves.

### Fixed destination

The current runner expects:
- Sibling directory: `../TrialFlow-Proposals`
- Branch: `trialflow-proposal-medications`

This makes the workflow a demonstration, not a reusable feature-branch generator.

### Provider selection

Both OpenRouter and Ollama factories exist, but the current CLI runner directly selects OpenRouter. There is no general provider/model configuration workflow yet.

### Specification quality

The prototype does not automatically interview the requester or resolve every ambiguity. It can report unresolved issues, but the quality of the result still depends on the specification and human review.

### Test coverage

The harness runs the repository test suite. It does not guarantee that each acceptance criterion has a corresponding test. A green test suite can coexist with a feature defect.

### Security and production readiness

This is an experiment, not a production autonomous coding platform. Before broader use, review:
- Secret handling.
- Dependency and package security.
- Prompt-injection risks in repository content.
- File operation validation.
- Migration review and database backup.
- Resource limits and cleanup for temporary workspaces.
- Logging and audit history.
- Model cost and rate limits.
- Human approval and rollback processes.

## Suggested roadmap

### 1. Generalize the runner

- Accept specification path, provider, model, and target branch as arguments or configuration.
- Remove feature-specific worktree and branch constants.
- Validate all paths and branch names.
- Provide clear preflight checks.

### 2. Improve repository context

- Discover relevant files from project structure and references.
- Include related tests, interfaces, configuration, and migrations.
- Track exactly which source files were supplied to the model.
- Avoid sending secrets, generated output, or unrelated data.

### 3. Improve specification quality

- Define a reusable specification template.
- Separate requirements from acceptance criteria.
- Identify ambiguity before code generation.
- Ask focused questions when essential information is missing.
- Include non-functional requirements where relevant.

### 4. Strengthen verification

- Generate or propose tests tied to acceptance criteria.
- Add targeted tests for changed behavior.
- Add formatting and static-analysis checks.
- Inspect migration safety.
- Capture command output and test evidence in a report.
- Add security scanning where appropriate.

### 5. Improve provider configuration

- Select provider and model through configuration.
- Validate structured-output support.
- Add a provider smoke test.
- Record provider/model metadata for reproducibility.

### 6. Improve review and auditability

- Produce a readable diff before applying.
- Show changed, created, and deleted files.
- Preserve verification logs.
- Record approvals and timestamps.
- Keep commit and push actions under human control.

## Guiding principle

Increase automation only when the safety and verification mechanisms grow with it. The purpose is not maximum autonomy; it is dependable assistance that keeps the human developer accountable and informed.
