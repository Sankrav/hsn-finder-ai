# Sankra HSN Finder API Technical Requirements

## Overview

Build a new C# ASP.NET Core Web API that accepts a product name, calls an AI provider, and returns likely Indian HSN codes plus one GST tax percentage.

The project must use controller-based ASP.NET Core Web API, not Minimal APIs. The AI provider and model must be switchable through configuration, with Azure OpenAI as the primary deployment target and a fake provider for local/testing.

## Core Decisions

- Target framework: .NET 10 LTS.
- API style: controller-based ASP.NET Core Web API.
- Namespace prefix: `Sankra`.
- Solution name: `Sankra.HsnFinder.sln`.
- API project: `Sankra.HsnFinder.Api`.
- Test project: `Sankra.HsnFinder.Api.Tests`.
- No database or persistence in v1.
- No authentication in v1; defer until deployment/client requirements are known.
- No CORS in v1; defer until a frontend/client origin is known.
- No Docker/deployment pipeline in v1; defer production hosting decisions.
- Include GitHub Actions CI.
- Include canonical agent instructions with symlinks for common agent files.

## API Contract

### Endpoint

`POST /api/hsn-classifications`

### Request

```json
{
  "productName": "cotton shirt"
}
```

### Success Response

Return `200 OK`.

```json
{
  "productName": "cotton shirt",
  "hsn": ["6109", "6205"],
  "taxPercentage": 12
}
```

### Error Responses

Use ASP.NET Core `ProblemDetails`.

- `400 Bad Request`: invalid request input.
- `502 Bad Gateway`: AI response is malformed, incomplete, inconsistent, or fails business validation.
- `504 Gateway Timeout`: AI provider timeout.
- `500 Internal Server Error`: unexpected failures handled by global exception handling.

## Validation Rules

### Request Validation

Validate `productName` before calling AI:

- Required.
- Trim before use.
- Reject whitespace-only input.
- Minimum length: 2 characters after trimming.
- Maximum length: 200 characters after trimming.

Validation should happen at the API boundary and defensively in the service layer.

### Response Validation

The AI response must deserialize into:

```json
{
  "productName": "string",
  "hsn": ["string"],
  "taxPercentage": 0
}
```

Rules:

- `productName` must match the trimmed input case-insensitively.
- `hsn` must contain at least one value.
- Each HSN must be trimmed.
- Each HSN must contain digits only.
- Each HSN length must be 4, 6, or 8 digits.
- Duplicate HSN values must be removed while preserving order.
- `taxPercentage` must be one GST slab value from: `0`, `0.25`, `3`, `5`, `12`, `18`, `28`.
- Any malformed, incomplete, or invalid AI response maps to `502 Bad Gateway`.

## AI Provider Requirements

Use `Microsoft.Extensions.AI` as the app-facing abstraction.

- `HsnClassificationService` depends on `Microsoft.Extensions.AI.IChatClient`.
- Controllers must not reference `Microsoft.Extensions.AI`.
- Concrete provider setup happens in `Program.cs` or service registration extension methods.
- Both Azure OpenAI and Fake providers must be wired as `IChatClient` implementations or adapters.
- Use plain JSON prompting in v1, with strict local parsing and validation.
- Do not rely on provider-specific structured-output features in v1.

### Providers

Supported v1 providers:

- `AzureOpenAI`: primary deployment target.
- `Fake`: local/testing provider.

Unsupported providers must fail configuration validation or return a clear configuration error during service registration.

### Configuration Shape

Both `appsettings.json` and `appsettings.Development.json` must include an `AiProvider` section with placeholder values.

Development defaults to `Provider: "Fake"` while keeping Azure placeholder fields present.

```json
{
  "AiProvider": {
    "Provider": "Fake",
    "Endpoint": "https://YOUR-RESOURCE.openai.azure.com/",
    "DeploymentName": "YOUR-DEPLOYMENT-NAME",
    "Model": "YOUR-MODEL-NAME",
    "ApiKey": "PLACEHOLDER_API_KEY",
    "TimeoutSeconds": 30,
    "SystemPrompt": "You are an Indian GST and HSN classification assistant. Given a product name, identify the most likely Indian HSN code or codes and the applicable GST tax percentage. Return only valid JSON with exactly these properties: productName, hsn, taxPercentage. productName must match the input product name. hsn must be an array of one or more HSN code strings. taxPercentage must be a number. Do not include markdown, comments, explanations, confidence scores, or any extra properties.",
    "FakeResponse": {
      "Hsn": ["0000"],
      "TaxPercentage": 0
    }
  }
}
```

Production secret handling is deferred. During development/testing, config files may contain local test values. Before deployment, API key handling must be revisited.

### Config Validation

Validate `AiProviderOptions` at startup.

- `Fake` requires configured fake HSN values and fake tax percentage.
- `AzureOpenAI` requires endpoint, deployment name, API key, timeout, and system prompt.
- Invalid provider config should fail application startup.

## Service Behavior

Use the result pattern with the `ErrorOr` NuGet package.

- Expected failures return `ErrorOr` errors, not thrown exceptions.
- Use exceptions only for unexpected bugs, handled by global exception handling.
- The service signature should follow this shape:

```csharp
Task<ErrorOr<HsnClassificationResponse>> ClassifyAsync(
    HsnClassificationRequest request,
    CancellationToken cancellationToken);
```

Expected failures include:

- Request validation failures.
- Provider timeout.
- Transient provider failure after retry is exhausted.
- Malformed AI response.
- Product-name mismatch in AI response.
- Invalid HSN values.
- Invalid GST slab.
- Missing/invalid provider configuration.
- Unsupported provider.

### Prompting

The system prompt must be configurable under `AiProvider:SystemPrompt`.

Required default prompt:

```text
You are an Indian GST and HSN classification assistant. Given a product name, identify the most likely Indian HSN code or codes and the applicable GST tax percentage. Return only valid JSON with exactly these properties: productName, hsn, taxPercentage. productName must match the input product name. hsn must be an array of one or more HSN code strings. taxPercentage must be a number. Do not include markdown, comments, explanations, confidence scores, or any extra properties.
```

The service combines the configured system prompt with the trimmed user product name.

### Resilience

Use Polly or Microsoft resilience packages for provider call resilience.

- Retry once for transient provider failures such as HTTP `429`, `500`, `502`, `503`, `504`, or temporary network errors.
- Do not retry request validation errors, malformed AI JSON, invalid AI content, unsupported provider, or bad config.
- Propagate `CancellationToken` from controller to service to provider.
- Honor `AiProvider:TimeoutSeconds`.

### Logging

Use `ILogger<T>` for v1.

- Log product name and operational events.
- Do not log API keys.
- Do not log full raw AI responses by default.
- Log malformed response failures with a short reason.
- Defer correlation IDs and advanced observability.

## Project Structure

Use one Web API project and one test project.

```text
Sankra.HsnFinder.sln
Directory.Build.props
Directory.Packages.props
.editorconfig
.gitignore
README.md
AGENTS.md
CLAUDE.md -> AGENTS.md
GEMINI.md -> AGENTS.md
.github/copilot-instructions.md -> ../AGENTS.md
.github/workflows/ci.yml
src/Sankra.HsnFinder.Api/
  Sankra.HsnFinder.Api.csproj
  Program.cs
  appsettings.json
  appsettings.Development.json
  Sankra.HsnFinder.Api.http
  Controllers/HsnClassificationsController.cs
  Extensions/ServiceCollectionExtensions.cs
  Models/HsnClassificationRequest.cs
  Models/HsnClassificationResponse.cs
  Options/AiProviderOptions.cs
  Services/IHsnClassificationService.cs
  Services/HsnClassificationService.cs
tests/Sankra.HsnFinder.Api.Tests/
  Sankra.HsnFinder.Api.Tests.csproj
```

Keep folders flat for v1. Do not introduce Clean Architecture layers yet.

## DTO Requirements

Use sealed records for immutable API DTOs.

Recommended shape:

```csharp
public sealed record HsnClassificationRequest(string ProductName);

public sealed record HsnClassificationResponse(
    string ProductName,
    IReadOnlyList<string> Hsn,
    decimal TaxPercentage);
```

Use property-form records if validation attributes require it.

Configure JSON serialization explicitly for camelCase.

## Build Configuration

Use Central Package Management.

### Directory.Build.props

Required settings:

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <AnalysisLevel>latest</AnalysisLevel>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
  </PropertyGroup>
</Project>
```

### Directory.Packages.props

Use the latest checked stable package versions below:

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="Microsoft.Extensions.AI" Version="10.5.2" />
    <PackageVersion Include="Microsoft.Extensions.AI.OpenAI" Version="10.4.0" />
    <PackageVersion Include="Azure.AI.OpenAI" Version="2.1.0" />
    <PackageVersion Include="ErrorOr" Version="2.0.1" />
    <PackageVersion Include="Microsoft.Extensions.Resilience" Version="10.5.0" />
    <PackageVersion Include="Microsoft.AspNetCore.OpenApi" Version="10.0.7" />
    <PackageVersion Include="Microsoft.AspNetCore.Mvc.Testing" Version="10.0.7" />
    <PackageVersion Include="xunit.v3" Version="3.2.2" />
    <PackageVersion Include="Microsoft.NET.Test.Sdk" Version="18.0.1" />
    <PackageVersion Include="FluentAssertions" Version="8.8.0" />
  </ItemGroup>
</Project>
```

Package versions were checked against NuGet on 2026-05-16.

## OpenAPI and Health

- Include OpenAPI document generation.
- Include an interactive development API UI using built-in OpenAPI where possible and adding Swagger UI support only if needed.
- Enable API docs/UI in development.
- Add `GET /health` for simple app liveness.
- `GET /health` must not call Azure OpenAI in v1.

## Testing Requirements

Use `xunit.v3`, `FluentAssertions`, and `Microsoft.AspNetCore.Mvc.Testing`.

### Required Test Coverage

Service unit tests should use stub/mock `IChatClient` and cover:

- Valid AI JSON returns mapped response.
- Service sends a prompt requesting JSON only.
- Invalid request returns `ErrorOr` validation error.
- Malformed AI JSON returns provider/malformed-response error.
- Missing required AI response fields returns malformed-response error.
- AI response product name mismatch returns malformed-response error.
- Empty HSN array returns malformed-response error.
- Invalid HSN characters return malformed-response error.
- Invalid HSN length returns malformed-response error.
- Duplicate HSN values are removed while preserving order.
- Invalid GST slab returns malformed-response error.
- Provider timeout maps to timeout error.
- Transient provider failure is retried once.
- Non-transient validation/parsing failures are not retried.

API integration tests should use `WebApplicationFactory` and configured `Fake` provider:

- Valid request returns `200 OK` with configured fake HSN/tax and echoed product name.
- Invalid `productName` returns `400 Bad Request` with `ProblemDetails`.
- Service/provider malformed response maps to `502 Bad Gateway`.
- Health endpoint returns success without invoking AI.

Config tests should cover:

- `Fake` provider config validation.
- `AzureOpenAI` provider config validation.
- Unsupported provider config fails startup validation.

## GitHub Actions

Create `.github/workflows/ci.yml`.

Run on:

- Pull requests.
- Pushes to `main`.

Workflow steps:

```bash
dotnet restore
dotnet build --no-restore
dotnet test --no-build --verbosity normal
```

Use .NET 10 SDK. Include NuGet dependency caching via `actions/setup-dotnet` where practical, keyed by project/package files.

## Documentation and Housekeeping

### README.md

Include:

- How to run the API locally.
- Default fake provider behavior.
- How to switch to Azure OpenAI in `appsettings.Development.json`.
- Sample `POST /api/hsn-classifications` request.
- Expected response shape.
- Test command.

### .editorconfig

Include basic C# formatting and analyzer severity alignment so code style enforcement works consistently.

### .gitignore

Include standard .NET build outputs, IDE files, logs, secrets, and local-only artifacts.

### Agent Files

Create one canonical `AGENTS.md` and symlink common agent files to it:

```text
AGENTS.md
CLAUDE.md -> AGENTS.md
GEMINI.md -> AGENTS.md
.github/copilot-instructions.md -> ../AGENTS.md
```

Codex uses `AGENTS.md`; no separate `CODEX.md` is required unless later requested.

## Implementation Steps

### Repository Scaffolding

1. Create `Sankra.HsnFinder.sln`.
2. Create `src/Sankra.HsnFinder.Api/Sankra.HsnFinder.Api.csproj`.
3. Create `tests/Sankra.HsnFinder.Api.Tests/Sankra.HsnFinder.Api.Tests.csproj`.
4. Add both projects to the solution.
5. Create `Directory.Build.props` with .NET 10, nullable, implicit usings, warnings-as-errors, analyzers, and code style enforcement.
6. Create `Directory.Packages.props` with Central Package Management and pinned versions listed above.
7. Add `.editorconfig`, `.gitignore`, and `README.md`.
8. Create canonical `AGENTS.md` and symlinks for `CLAUDE.md`, `GEMINI.md`, and `.github/copilot-instructions.md`.

### API Bootstrapping

1. Create `Program.cs`.
2. Register controllers.
3. Configure JSON options for camelCase.
4. Register OpenAPI document generation and development API UI.
5. Register `ProblemDetails` and global exception handling.
6. Register `GET /health`.
7. Register `AiProviderOptions` binding and startup validation.
8. Register `IHsnClassificationService`.
9. Register configured `IChatClient` provider using service collection extension methods.

### Configuration

1. Create `appsettings.json` with `AiProvider` placeholder config.
2. Create `appsettings.Development.json` defaulting to `Provider: "Fake"`.
3. Create `Options/AiProviderOptions.cs`.
4. Add provider-specific validation for `Fake` and `AzureOpenAI`.
5. Add default configurable system prompt.
6. Add fake response configuration.

### AI Provider Wiring

1. Add `Extensions/ServiceCollectionExtensions.cs`.
2. Implement `AddHsnFinderServices(...)`.
3. Implement `AddConfiguredAiProvider(...)`.
4. For `Fake`, register an `IChatClient` adapter that echoes the input product name and returns configured HSN/tax JSON.
5. For `AzureOpenAI`, create the Azure OpenAI client using endpoint, deployment name, API key, and adapt it to `IChatClient`.
6. Configure timeout handling from `AiProvider:TimeoutSeconds`.
7. Configure one retry for transient provider failures with Polly or Microsoft resilience support.

### Models and Controller

1. Create `Models/HsnClassificationRequest.cs`.
2. Add validation attributes or equivalent boundary validation for `ProductName`.
3. Create `Models/HsnClassificationResponse.cs`.
4. Create `Controllers/HsnClassificationsController.cs`.
5. Add `POST /api/hsn-classifications`.
6. Inject `IHsnClassificationService`.
7. Pass `CancellationToken` into the service.
8. Map success to `200 OK`.
9. Map `ErrorOr` validation errors to `400 ProblemDetails`.
10. Map malformed provider/AI response errors to `502 ProblemDetails`.
11. Map timeout errors to `504 ProblemDetails`.

### HSN Classification Service

1. Create `Services/IHsnClassificationService.cs`.
2. Create `Services/HsnClassificationService.cs`.
3. Trim and validate product name defensively.
4. Build AI prompt from configured system prompt and trimmed product name.
5. Call `IChatClient` with cancellation token.
6. Parse AI response as JSON using `System.Text.Json`.
7. Validate product-name consistency.
8. Validate and normalize HSN values.
9. Validate GST slab.
10. Return `ErrorOr<HsnClassificationResponse>` for expected failures.
11. Avoid throwing exceptions for expected service failures.

### API Samples

1. Create `src/Sankra.HsnFinder.Api/Sankra.HsnFinder.Api.http`.
2. Add sample health request.
3. Add sample `POST /api/hsn-classifications` request.

### Tests

1. Configure test project with xUnit v3, FluentAssertions, and WebApplicationFactory.
2. Add service unit tests using stub/mock `IChatClient`.
3. Add validation tests for request and service defensive validation.
4. Add malformed AI response tests.
5. Add HSN normalization/validation tests.
6. Add GST slab validation tests.
7. Add timeout and retry behavior tests.
8. Add API integration tests with configured `Fake` provider.
9. Add config validation tests for `Fake`, `AzureOpenAI`, and unsupported providers.

### CI

1. Create `.github/workflows/ci.yml`.
2. Configure triggers for pull requests and pushes to `main`.
3. Set up .NET 10 SDK.
4. Enable NuGet caching.
5. Run `dotnet restore`.
6. Run `dotnet build --no-restore`.
7. Run `dotnet test --no-build --verbosity normal`.

## Human Input Needed

- `[HITL]` Before deployment, decide production secret handling for Azure OpenAI API keys.
- `[HITL]` Before deployment, decide authentication/authorization scheme.
- `[HITL]` Before frontend/client integration, decide CORS allowed origins.
- `[HITL]` Before production release, decide hosting target, Docker need, and observability/correlation ID requirements.
- `[HITL]` Before real Azure testing, provide Azure OpenAI endpoint, deployment name, model name, and API key.
