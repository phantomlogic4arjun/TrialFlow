# 01 — Spec-Driven Development fundamentals

## What problem is SDD trying to solve?

A normal software change often starts with a request expressed in conversation:

> Add a field to the screening form so staff can record the medications a subject currently takes.

That sentence is useful, but it leaves questions:

- Is the field optional?
- Where must the value be stored?
- Where should it be displayed?
- Does it change eligibility?
- What should happen when the answer is blank?
- How will we know the feature works?

Spec-Driven Development (SDD) makes the written specification an explicit input to the engineering process. It gives the developer—human or AI—a shared description of the intended behavior before implementation begins.

SDD is not simply “ask AI to write code.” It is a workflow in which the specification guides implementation and verification.

## The key concepts

### 1. Business specification

A specification describes the outcome in language that a product owner, business analyst, developer, and tester can discuss.

Example:

```markdown
# Add Current Medications to Screening

Add an optional free-text question to the screening form
asking what medications the subject is currently taking.

The answer must be saved with the screening and displayed
when viewing a saved screening.

Preserve existing eligibility rules and behavior.
```

This is the actual sample specification in `specs/add-medications.md`.

### 2. Requirements

Requirements are the individual things the system must do. The example implies:

- The form has a current-medications question.
- The question is optional and free text.
- The answer is persisted with the screening.
- The saved answer is shown on the details page.
- Existing eligibility behavior remains unchanged.

A useful specification separates required behavior from implementation suggestions. “Save the answer” is a requirement; “add a nullable string property” is one possible implementation.

### 3. Acceptance criteria

Acceptance criteria make requirements testable. For the example, useful criteria would be:

- A user can submit an eligible screening with a medication answer.
- The answer remains available when the saved screening is opened.
- The field can be left blank.
- Existing eligibility rules still determine whether a screening is saved.

The sample specification does not spell out every edge case. This is a limitation: a model may make a reasonable assumption, but important assumptions should be clarified or added to the specification.

### 4. Traceability

Traceability means being able to connect:

```text
Specification
    -> requirement
        -> code change
            -> verification
```

For example, “display the answer when viewing a saved screening” should map to a change in the details page and a check that the displayed value is correct.

The current prototype returns a summary, file changes, implementation notes, unresolved issues, validation errors, and a migration-needed flag. It does not yet provide a formal requirement-to-test traceability matrix.

### 5. Verification

Verification asks whether the proposed implementation passes objective engineering checks.

TrialFlow runs restore, build, optional EF migration generation, another build, and tests in a temporary copy. These checks can detect compilation errors, migration-generation problems, and test failures.

A passing build does **not** prove that the feature satisfies the business requirement. A test suite can be incomplete. Human review and feature-level testing remain necessary.

### 6. Human approval

There are two separate approval points in the current workflow:

1. Permission to run verification against the proposal in a temporary workspace.
2. Permission to apply a successfully verified proposal to the proposal worktree.

The person remains responsible for deciding whether the change is acceptable and whether to commit it.

## SDD versus TDD

Test-Driven Development (TDD) is a development technique commonly summarized as:

1. Write a failing test.
2. Implement the smallest change that makes it pass.
3. Refactor while keeping tests green.

SDD focuses on making the intended behavior explicit in a specification before implementation. They can be combined:

```text
Business specification
        |
        v
Acceptance criteria
        |
        v
Tests for those criteria
        |
        v
Implementation
        |
        v
Verification
```

The current TrialFlow prototype does not yet automatically convert every acceptance criterion into a test. It runs the repository's existing tests and expects people to review feature behavior.

## What makes a good specification?

Prefer observable behavior over guesses about code structure.

Good:
- “The answer is optional.”
- “The answer is saved with the screening.”
- “The answer is visible when the saved screening is viewed.”
- “Existing eligibility behavior must not change.”

Less useful as a business requirement:
- “Add a nullable `nvarchar` column named `CurrentMedications`.”
- “Edit `Create.cshtml.cs`.”

The latter may be valid implementation guidance, but it prematurely dictates how the feature must be built.

A good specification should identify:
- The user or system outcome.
- Required inputs and outputs.
- Important business rules.
- Validation and boundary cases.
- What must remain unchanged.
- Acceptance criteria that can be checked.

## What SDD does not guarantee

SDD does not guarantee that:
- The specification is complete or correct.
- The model understands the business domain.
- The generated code is secure or maintainable.
- Existing tests cover the new requirement.
- A passing build means the feature behaves correctly.
- Human review can be skipped.

The quality of the result depends on the specification, source context, model, verification, and review.
