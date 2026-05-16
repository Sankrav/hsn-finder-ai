# Implementation Issues

Parent: `prd.md`

## Issue 1: Scaffold repository foundation and developer workflow

Intended labels: `enhancement`, `ready-for-agent`

## Parent

`prd.md`

## What to build

Create the greenfield .NET 10 solution foundation for `Sankra.HsnFinder`, including the API project, test project, central package management, strict build policy, baseline repository files, shared agent instructions, GitHub Actions CI, starter README, and a sample HTTP file.

## Implementation Steps

1. **Create solution and projects** — create `Sankra.HsnFinder.sln`, `src/Sankra.HsnFinder.Api/Sankra.HsnFinder.Api.csproj`, and `tests/Sankra.HsnFinder.Api.Tests/Sankra.HsnFinder.Api.Tests.csproj`; add both projects to the solution.
2. **Add central build settings** — create `Directory.Build.props` with `TargetFramework` `net10.0`, nullable enabled, implicit usings enabled, `TreatWarningsAsErrors` true, `AnalysisLevel` latest, and `EnforceCodeStyleInBuild` true.
3. **Add central package versions** — create `Directory.Packages.props` with `ManagePackageVersionsCentrally` true and pinned versions for `Microsoft.Extensions.AI`, `Microsoft.Extensions.AI.OpenAI`, `Azure.AI.OpenAI`, `ErrorOr`, `Microsoft.Extensions.Resilience`, `Microsoft.AspNetCore.OpenApi`, `Microsoft.AspNetCore.Mvc.Testing`, `xunit.v3`, `Microsoft.NET.Test.Sdk`, and `FluentAssertions`.
4. **Add repository housekeeping** — create `.editorconfig`, `.gitignore`, and initial `README.md` with local run/test placeholders.
5. **Add shared agent instructions** — create canonical `AGENTS.md`, then create symlinks `CLAUDE.md -> AGENTS.md`, `GEMINI.md -> AGENTS.md`, and `.github/copilot-instructions.md -> ../AGENTS.md`.
6. **Add CI workflow** — create `.github/workflows/ci.yml` that runs on pull requests and pushes to `main`, sets up .NET 10, uses NuGet caching where practical, and runs `dotnet restore`, `dotnet build --no-restore`, and `dotnet test --no-build --verbosity normal`.
7. **Add sample HTTP file** — create `src/Sankra.HsnFinder.Api/Sankra.HsnFinder.Api.http` with placeholder requests for health and classification.
8. **Add foundation tests or smoke verification** — add a minimal test project test such as `ProjectScaffoldTests.CanLoadTestAssembly` or equivalent, then verify `dotnet restore`, `dotnet build --no-restore`, and `dotnet test --no-build --verbosity normal`.

## Agent Routing

```yaml
agent_routing:
  complexity_hint: easy
  required_capability: balanced
  parallel_safe: false
  cost_preference: low
  speed_preference: high
  ownership_scope:
    - /
    - .github/
    - src/Sankra.HsnFinder.Api/
    - tests/Sankra.HsnFinder.Api.Tests/
  verification:
    - dotnet restore
    - dotnet build --no-restore
    - dotnet test --no-build --verbosity normal
```

## Technical Context Snapshot

### Current stack in scope

- UI framework and UI libraries currently used: none; this is a backend-only greenfield API.
- Backend framework/runtime currently used: none yet; this slice introduces .NET 10 ASP.NET Core Web API.
- Data layer tooling currently used: none; v1 has no database or persistence.

### Dependencies in scope

- Existing packages/libraries this slice should reuse: none; the repo currently contains only requirements artifacts.
- New dependency additions allowed for this slice: yes.
- Justification and alternatives considered: dependencies are required to establish the agreed .NET 10 Web API, Microsoft.Extensions.AI, Azure OpenAI, ErrorOr, resilience, OpenAPI, and test stack. Central Package Management is required to keep versions consistent.

### Architecture alignment

- Existing module boundaries to respect: none; create the agreed flat single-project structure.
- Existing service/component patterns to follow: none yet; establish simple folders for controllers, models, options, services, and extensions.
- ADRs or architectural constraints to follow: `technical_requirements.md`.
- `create-git-issue` provides routing hints only; it must not assign concrete agent/model names.
- `run-with-it` remains the final runtime routing authority.

### Integration touchpoints

- APIs/events/contracts affected: none yet; this slice only creates foundation files.
- Schemas/migrations/data contracts affected: none.
- Backward compatibility expectations: no existing runtime contract to preserve.

## Acceptance criteria

- [ ] Solution and API/test project files exist under the agreed `Sankra.HsnFinder` names.
- [ ] Central package management and strict build settings are configured.
- [ ] Repository housekeeping, agent symlinks, CI workflow, README starter, and sample HTTP file exist.
- [ ] `dotnet restore`, `dotnet build --no-restore`, and `dotnet test --no-build --verbosity normal` pass.

## Blocked by

None - can start immediately.

## Issue 2: Build configurable AI provider infrastructure

Intended labels: `enhancement`, `ready-for-agent`

## Parent

`prd.md`

## What to build

Add configuration-driven AI provider infrastructure using `Microsoft.Extensions.AI.IChatClient`, including `AiProviderOptions`, appsettings placeholders, startup validation, fake provider support, and Azure OpenAI provider registration.

## Implementation Steps

1. **Create AI provider options** — create `src/Sankra.HsnFinder.Api/Options/AiProviderOptions.cs` with properties for `Provider`, `Endpoint`, `DeploymentName`, `Model`, `ApiKey`, `TimeoutSeconds`, `SystemPrompt`, and `FakeResponse`.
2. **Add configuration files** — create or update `src/Sankra.HsnFinder.Api/appsettings.json` and `src/Sankra.HsnFinder.Api/appsettings.Development.json` with the agreed `AiProvider` shape, Azure placeholders, default system prompt, and development default `Provider` set to `Fake`.
3. **Add provider registration extension** — create `src/Sankra.HsnFinder.Api/Extensions/ServiceCollectionExtensions.cs` with `AddHsnFinderServices(...)` and `AddConfiguredAiProvider(...)`.
4. **Validate provider config at startup** — bind `AiProviderOptions` and fail startup for invalid `Fake`, invalid `AzureOpenAI`, unsupported provider, missing timeout, missing system prompt, or missing fake response values.
5. **Implement fake chat client adapter** — add an `IChatClient` implementation or adapter under `src/Sankra.HsnFinder.Api/Services/` or `Extensions/` that echoes the requested product name and emits configured fake HSN/tax JSON.
6. **Wire Azure OpenAI client** — register Azure OpenAI as an `IChatClient` using `Endpoint`, `DeploymentName`, and `ApiKey`; keep `Model` available in config for clarity/provider switching.
7. **Add provider config tests** — create tests in `tests/Sankra.HsnFinder.Api.Tests/` covering valid `Fake`, valid `AzureOpenAI`, missing required fields, and unsupported provider startup failure.
8. **Verify provider infrastructure** — run `dotnet build --no-restore` and targeted tests for provider configuration.

## Agent Routing

```yaml
agent_routing:
  complexity_hint: medium
  required_capability: balanced
  parallel_safe: false
  cost_preference: balanced
  speed_preference: balanced
  ownership_scope:
    - src/Sankra.HsnFinder.Api/Options/
    - src/Sankra.HsnFinder.Api/Extensions/
    - src/Sankra.HsnFinder.Api/appsettings.json
    - src/Sankra.HsnFinder.Api/appsettings.Development.json
    - tests/Sankra.HsnFinder.Api.Tests/
  verification:
    - dotnet build --no-restore
    - dotnet test --no-build --verbosity normal
```

## Technical Context Snapshot

### Current stack in scope

- UI framework and UI libraries currently used: none.
- Backend framework/runtime currently used: .NET 10 ASP.NET Core Web API from Slice 1.
- Data layer tooling currently used: none.

### Dependencies in scope

- Existing packages/libraries this slice should reuse: `Microsoft.Extensions.AI`, `Microsoft.Extensions.AI.OpenAI`, `Azure.AI.OpenAI`, `Microsoft.Extensions.Options`, ASP.NET Core dependency injection/configuration.
- New dependency additions allowed for this slice: no, unless the selected Azure OpenAI adapter requires an already-approved package from `Directory.Packages.props`.
- Justification and alternatives considered: use `Microsoft.Extensions.AI.IChatClient` to keep app code provider-neutral; do not introduce Semantic Kernel or a custom provider abstraction in v1.

### Architecture alignment

- Existing module boundaries to respect: flat `Options`, `Extensions`, and `Services` folders.
- Existing service/component patterns to follow: registration methods belong in `ServiceCollectionExtensions`.
- ADRs or architectural constraints to follow: `technical_requirements.md`.
- `create-git-issue` provides routing hints only; it must not assign concrete agent/model names.
- `run-with-it` remains the final runtime routing authority.

### Integration touchpoints

- APIs/events/contracts affected: no public HTTP API behavior should be completed in this slice.
- Schemas/migrations/data contracts affected: appsettings `AiProvider` contract is introduced.
- Backward compatibility expectations: development config must default to `Fake`; real Azure credentials must not be committed. `[HITL]` Real Azure endpoint, deployment name, model, and API key are required only before live Azure testing.

## Acceptance criteria

- [ ] `AiProviderOptions` binds the agreed configuration shape.
- [ ] `Fake` and `AzureOpenAI` provider selections are validated at startup.
- [ ] Fake provider is registered as an `IChatClient` and can emit configured fake JSON with the input product name.
- [ ] Azure OpenAI provider can be selected via config without changing service/controller code.
- [ ] Provider configuration tests cover valid and invalid provider settings.

## Blocked by

- Issue 1: Scaffold repository foundation and developer workflow

## Issue 3: Implement classification service, validation, and resilience

Intended labels: `enhancement`, `ready-for-agent`

## Parent

`prd.md`

## What to build

Implement the application service that classifies product names through `IChatClient`, uses `ErrorOr` for expected failures, validates strict AI JSON output, normalizes HSN values, validates GST slabs, and applies retry/timeout/cancellation/logging behavior.

## Implementation Steps

1. **Create API DTOs** — create `src/Sankra.HsnFinder.Api/Models/HsnClassificationRequest.cs` and `src/Sankra.HsnFinder.Api/Models/HsnClassificationResponse.cs` as sealed records, using validation-friendly property form if needed.
2. **Create service interface** — create `src/Sankra.HsnFinder.Api/Services/IHsnClassificationService.cs` with `Task<ErrorOr<HsnClassificationResponse>> ClassifyAsync(HsnClassificationRequest request, CancellationToken cancellationToken)`.
3. **Create classification service** — create `src/Sankra.HsnFinder.Api/Services/HsnClassificationService.cs` that trims and defensively validates product names before calling AI.
4. **Build AI prompt** — combine `AiProviderOptions.SystemPrompt` with the trimmed product name and request JSON-only output with `productName`, `hsn`, and `taxPercentage`.
5. **Call IChatClient** — call the configured `IChatClient` with the propagated `CancellationToken` and configured timeout behavior.
6. **Parse and validate AI JSON** — deserialize with `System.Text.Json`, reject malformed JSON, missing fields, product-name mismatch, empty HSN list, non-digit HSNs, invalid HSN lengths, and invalid GST slabs.
7. **Normalize response** — trim HSN values, remove duplicates while preserving order, use the trimmed request product name in the API response, and return a single decimal `TaxPercentage`.
8. **Return ErrorOr errors** — represent validation, timeout, transient provider exhaustion, and malformed AI output as `ErrorOr` errors instead of expected exceptions.
9. **Add resilience and logging** — apply one retry for transient provider failures, do not retry validation/parsing errors, avoid logging API keys/raw AI responses, and log short operational reasons.
10. **Add service tests** — add tests for valid JSON, prompt JSON-only instruction, invalid product name, malformed JSON, missing fields, product-name mismatch, empty/invalid/duplicate HSN values, invalid GST slab, timeout mapping, one transient retry, and non-retry parsing failures.
11. **Verify service behavior** — run `dotnet test --no-build --verbosity normal` or rebuild first if required.

## Agent Routing

```yaml
agent_routing:
  complexity_hint: medium-hard
  required_capability: advanced
  parallel_safe: false
  cost_preference: balanced
  speed_preference: balanced
  ownership_scope:
    - src/Sankra.HsnFinder.Api/Models/
    - src/Sankra.HsnFinder.Api/Services/
    - tests/Sankra.HsnFinder.Api.Tests/
  verification:
    - dotnet build --no-restore
    - dotnet test --no-build --verbosity normal
```

## Technical Context Snapshot

### Current stack in scope

- UI framework and UI libraries currently used: none.
- Backend framework/runtime currently used: .NET 10 ASP.NET Core Web API with `Microsoft.Extensions.AI.IChatClient` provider infrastructure.
- Data layer tooling currently used: none; service is stateless.

### Dependencies in scope

- Existing packages/libraries this slice should reuse: `Microsoft.Extensions.AI`, `ErrorOr`, `Microsoft.Extensions.Resilience` or Polly-compatible resilience already approved, `System.Text.Json`, `ILogger<T>`, xUnit v3, FluentAssertions.
- New dependency additions allowed for this slice: no, unless needed to use the approved Microsoft resilience package correctly.
- Justification and alternatives considered: service-level `ErrorOr` avoids expected exceptions; strict local validation avoids relying on provider-specific structured outputs.

### Architecture alignment

- Existing module boundaries to respect: controller-free service layer; controller must not know about `IChatClient`.
- Existing service/component patterns to follow: `IHsnClassificationService` is the application boundary; `HsnClassificationService` owns prompt, parsing, validation, normalization, and expected failures.
- ADRs or architectural constraints to follow: `technical_requirements.md`.
- `create-git-issue` provides routing hints only; it must not assign concrete agent/model names.
- `run-with-it` remains the final runtime routing authority.

### Integration touchpoints

- APIs/events/contracts affected: internal service contract and DTO contract; HTTP endpoint is added in a later slice.
- Schemas/migrations/data contracts affected: none.
- Backward compatibility expectations: response DTO must preserve `productName`, `hsn`, and `taxPercentage` as the only v1 response fields.

## Acceptance criteria

- [ ] `HsnClassificationService` returns `ErrorOr<HsnClassificationResponse>` and does not throw for expected failures.
- [ ] AI output is parsed, validated, normalized, and restricted to supported GST slabs.
- [ ] Cancellation, timeout, one transient retry, and safe logging behavior are implemented.
- [ ] Service unit tests cover success, validation, malformed AI output, normalization, GST slab validation, timeout, and retry behavior.

## Blocked by

- Issue 2: Build configurable AI provider infrastructure

## Issue 4: Expose HTTP API, docs, and end-to-end verification

Intended labels: `enhancement`, `ready-for-agent`

## Parent

`prd.md`

## What to build

Expose the classification service through a controller-based HTTP API with `ProblemDetails` error mapping, health check, OpenAPI/development UI, integration tests, completed documentation, and final end-to-end verification.

## Implementation Steps

1. **Configure API host** — update `src/Sankra.HsnFinder.Api/Program.cs` to register controllers, camelCase JSON, `ProblemDetails`, global exception handling, OpenAPI/development UI, `GET /health`, `IHsnClassificationService`, and configured AI provider services.
2. **Create controller** — create `src/Sankra.HsnFinder.Api/Controllers/HsnClassificationsController.cs` with `POST /api/hsn-classifications`.
3. **Map service results to HTTP** — return `200 OK` for success, `400 ProblemDetails` for request validation errors, `502 ProblemDetails` for malformed provider/AI response errors, and `504 ProblemDetails` for timeout errors.
4. **Propagate cancellation** — pass the controller `CancellationToken` into `IHsnClassificationService.ClassifyAsync(...)`.
5. **Finalize sample requests** — update `src/Sankra.HsnFinder.Api/Sankra.HsnFinder.Api.http` with working health and classification examples.
6. **Add API integration tests** — add `WebApplicationFactory` tests for valid fake-provider request, invalid `productName`, malformed provider response mapping to `502`, and health endpoint success without AI invocation.
7. **Complete README** — update `README.md` with local run instructions, fake provider behavior, Azure OpenAI switching steps, sample request/response, and test commands.
8. **Run final verification** — run `dotnet restore`, `dotnet build --no-restore`, and `dotnet test --no-build --verbosity normal`.

## Agent Routing

```yaml
agent_routing:
  complexity_hint: medium
  required_capability: balanced
  parallel_safe: false
  cost_preference: balanced
  speed_preference: balanced
  ownership_scope:
    - src/Sankra.HsnFinder.Api/Program.cs
    - src/Sankra.HsnFinder.Api/Controllers/
    - src/Sankra.HsnFinder.Api/Sankra.HsnFinder.Api.http
    - tests/Sankra.HsnFinder.Api.Tests/
    - README.md
  verification:
    - dotnet restore
    - dotnet build --no-restore
    - dotnet test --no-build --verbosity normal
```

## Technical Context Snapshot

### Current stack in scope

- UI framework and UI libraries currently used: none; OpenAPI/development UI only.
- Backend framework/runtime currently used: .NET 10 ASP.NET Core Web API with controllers, `ProblemDetails`, `Microsoft.Extensions.AI`, `ErrorOr`, and configured fake/Azure providers.
- Data layer tooling currently used: none; no persistence.

### Dependencies in scope

- Existing packages/libraries this slice should reuse: ASP.NET Core MVC/controllers, `Microsoft.AspNetCore.OpenApi`, `Microsoft.AspNetCore.Mvc.Testing`, xUnit v3, FluentAssertions, existing service/provider infrastructure.
- New dependency additions allowed for this slice: yes only if an interactive Swagger/OpenAPI UI requires a package not already present; prefer built-in OpenAPI where possible.
- Justification and alternatives considered: controller-based API is required; Minimal APIs are explicitly out of scope.

### Architecture alignment

- Existing module boundaries to respect: controller depends only on `IHsnClassificationService`; service depends on `IChatClient`; provider setup remains in extensions/configuration.
- Existing service/component patterns to follow: map `ErrorOr` results at the HTTP boundary.
- ADRs or architectural constraints to follow: `technical_requirements.md`.
- `create-git-issue` provides routing hints only; it must not assign concrete agent/model names.
- `run-with-it` remains the final runtime routing authority.

### Integration touchpoints

- APIs/events/contracts affected: public `POST /api/hsn-classifications`, `GET /health`, OpenAPI document.
- Schemas/migrations/data contracts affected: no database schemas; request/response JSON contract must be camelCase.
- Backward compatibility expectations: v1 response remains limited to `productName`, `hsn`, and `taxPercentage`; success returns `200 OK`.

## Acceptance criteria

- [ ] `POST /api/hsn-classifications` accepts valid product names and returns the agreed response contract with `200 OK`.
- [ ] Invalid requests and service/provider failures map to `ProblemDetails` with the agreed status codes.
- [ ] `GET /health` succeeds without calling AI.
- [ ] OpenAPI/development API UI and `.http` examples are available for local testing.
- [ ] README documents local run, fake provider, Azure switch, sample request/response, and tests.
- [ ] `dotnet restore`, `dotnet build --no-restore`, and `dotnet test --no-build --verbosity normal` pass.

## Blocked by

- Issue 3: Implement classification service, validation, and resilience
