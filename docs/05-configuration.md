# 05 — Providers, models, configuration, and secrets

## The common chat-client abstraction

The Developer agent uses `Microsoft.Extensions.AI` and the `IChatClient` interface. This allows provider-specific setup to be kept outside the main agent logic.

The repository currently contains:
- An OpenRouter client factory.
- An Ollama client factory.

The current command-line runner directly creates the OpenRouter client. Provider selection is not yet exposed as a general command-line setting.

## OpenRouter

The current OpenRouter factory:
- Reads `OPENROUTER_API_KEY` from the process environment.
- Trims the value.
- Throws a clear configuration error if it is missing.
- Uses the OpenAI-compatible .NET `ChatClient`.
- Sets the endpoint to `https://openrouter.ai/api/v1`.
- Defaults to model ID `anthropic/claude-sonnet-5.6`, while allowing a different model ID to be passed to the factory.

The model ID is a configuration default in this codebase, not a promise that the model will always be available or suitable. Check the current OpenRouter model catalogue and account access before choosing a model.

### Set the key in PowerShell

```powershell
$env:OPENROUTER_API_KEY = "your-key"
```

This applies to the current terminal process and programs launched from it. It is not written into the repository.

### Set the key in macOS/Linux shells

```bash
export OPENROUTER_API_KEY="your-key"
```

### Security rules

- Never hardcode an API key in C# source.
- Never add a real key to `appsettings.json`.
- Never commit `.env` files containing secrets.
- Do not paste keys into specifications, issue reports, logs, screenshots, or chat messages.
- If a key is exposed, revoke it at the provider and create a replacement.

The repository's current `.gitignore` excludes database files and build output but does not include `.env`. If you choose to use a local `.env` file in future, add `.env` and relevant variants to `.gitignore` before creating one. The current OpenRouter factory reads an environment variable; it does not load `.env` itself.

## Ollama

The repository also contains an Ollama provider factory. Its current default model is `qwen3:8b`, and the factory uses the local Ollama service endpoint at `http://localhost:11434`.

To use Ollama, a developer must:
1. Install and run Ollama locally.
2. Download a model supported by the local machine.
3. Ensure the model name used by the factory matches the downloaded model.
4. Change or extend the CLI runner so it selects the Ollama factory instead of the OpenRouter factory.

The existing runner currently selects OpenRouter, so installing Ollama alone does not switch the workflow to a local model.

## Which model should I choose?

There is no universally best model. For this workflow, assess models on:

- **Structured output reliability:** Can it consistently return the required JSON shape?
- **Repository reasoning:** Can it follow existing patterns across multiple files?
- **Code quality:** Does it produce idiomatic, maintainable C# and Razor code?
- **Instruction following:** Does it preserve constraints such as eligibility behavior?
- **Context capacity:** Can it handle the specification and source context supplied?
- **Latency and cost:** How long does a run take and what does it cost?
- **Availability:** Is the model accessible through the chosen provider and account?

A stronger cloud model may produce better multi-file changes than a small local model, but that is not guaranteed. Local models can offer privacy, offline operation, and predictable local access, while cloud models may offer stronger reasoning at a usage cost.

TrialFlow currently requests schema-constrained structured output. A candidate model must work reliably with the API and structured-output features used by the client. Test a model on a small, representative specification before relying on it.

## Suggested model evaluation

Use the same specification and compare:
1. Did the model understand all business requirements?
2. Did it preserve existing behavior?
3. Did it identify missing information instead of inventing decisions?
4. Did its output satisfy the expected result schema?
5. Did the proposal pass restore/build/migration/test?
6. How much human correction was needed?
7. What was the latency and cost?

Record the model ID and provider used for each experiment. Do not compare models using different specifications or different repository context.

## Future configuration improvements

Useful next steps would be:
- A documented provider setting such as `TRIALFLOW_PROVIDER`.
- A model setting such as `TRIALFLOW_MODEL`.
- A provider factory selected through dependency injection.
- Startup validation with clear configuration errors.
- A local development secrets mechanism.
- A provider smoke-test command that does not modify the repository.
