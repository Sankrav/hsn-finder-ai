# Agent Instructions for Sankra HSN Finder

This document provides canonical instructions for AI agents (Copilot, Claude, Gemini, etc.) to understand the project structure, design decisions, and workflow.

## Project Overview

**Sankra HSN Finder** is a C# ASP.NET Core Web API that classifies products by Indian HSN (Harmonized System of Nomenclature) codes and GST tax percentages using AI.

- **Repository**: `Sankrav/hsn-finder-ai`
- **Technology Stack**: .NET 10, ASP.NET Core Web API, xUnit, ErrorOr pattern
- **Style**: Strict build policy, nullable enabled, implicit usings, warnings-as-errors, latest analyzers

## Core Decisions

1. **Framework**: .NET 10 LTS with ASP.NET Core Web API (controller-based, not Minimal APIs)
2. **Namespace**: `Sankra.*`
3. **Build**: Central package management, strict compiler settings, code style enforcement
4. **API Design**: Sealed records for DTOs, camelCase JSON serialization, `ProblemDetails` for errors
5. **Error Handling**: `ErrorOr` result pattern for expected failures; exceptions for bugs
6. **AI Integration**: Configurable provider (Fake for dev/test, Azure OpenAI for production)
7. **Resilience**: Single retry for transient provider failures; no retry for validation or parsing errors
8. **Testing**: xUnit v3, FluentAssertions, `WebApplicationFactory` for integration tests
9. **No v1 Features**: No authentication, CORS, database, or Docker

## Project Structure

```
Sankra.HsnFinder.sln
Directory.Build.props (shared settings)
Directory.Packages.props (central package versions)
.editorconfig
.gitignore
README.md
AGENTS.md
CLAUDE.md -> AGENTS.md (symlink)
GEMINI.md -> AGENTS.md (symlink)
.github/copilot-instructions.md -> ../AGENTS.md (symlink)
.github/workflows/ci.yml (GitHub Actions)
src/Sankra.HsnFinder.Api/
  - Sankra.HsnFinder.Api.csproj
  - Program.cs (service registration, middleware)
  - appsettings.json (default config with placeholders)
  - appsettings.Development.json (dev overrides, Fake provider by default)
  - Sankra.HsnFinder.Api.http (HTTP request samples)
  - Controllers/HsnClassificationsController.cs (POST /api/hsn-classifications, GET /health)
  - Models/HsnClassificationRequest.cs (sealed record, trimmed productName 2-200 chars)
  - Models/HsnClassificationResponse.cs (sealed record: productName, hsn[], taxPercentage)
  - Options/AiProviderOptions.cs (config binding, startup validation)
  - Services/IHsnClassificationService.cs (service interface)
  - Services/HsnClassificationService.cs (core logic: validation, AI call, response parsing)
  - Extensions/ServiceCollectionExtensions.cs (AddHsnFinderServices, AddConfiguredAiProvider)
tests/Sankra.HsnFinder.Api.Tests/
  - Sankra.HsnFinder.Api.Tests.csproj
  - Unit tests for HsnClassificationService (mocked IChatClient)
  - Integration tests using WebApplicationFactory with Fake provider
  - Config validation tests
```

## API Contract

**Endpoint**: `POST /api/hsn-classifications`

**Request**:
```json
{
  "productName": "cotton shirt"
}
```

**Success Response (200 OK)**:
```json
{
  "productName": "cotton shirt",
  "hsn": ["6109", "6205"],
  "taxPercentage": 12
}
```

**Error Responses**:
- `400 Bad Request` — invalid request (e.g., productName too short/long, whitespace-only, missing)
- `502 Bad Gateway` — malformed AI response, inconsistent productName, invalid HSN/tax
- `504 Gateway Timeout` — AI provider timeout
- `500 Internal Server Error` — unexpected bug (caught by global exception handler)

**Health Endpoint**: `GET /health` (no AI call, returns `200 OK`)

## Request Validation Rules

- `productName` required, trimmed, minimum 2 characters, maximum 200 characters
- Reject whitespace-only input after trimming
- Validate at API boundary and defensively in service

## Response Validation Rules (HSN Classification Service)

- Product name match (case-insensitive) with trimmed input
- `hsn` array non-empty, at least one value
- Each HSN: trimmed, digits only, length 4/6/8
- Remove duplicates while preserving order
- `taxPercentage` must be a GST slab value: 0, 0.25, 3, 5, 12, 18, 28
- Malformed, incomplete, or invalid response → `502 Bad Gateway`

## Configuration

Both `appsettings.json` and `appsettings.Development.json` include `AiProvider` section:

```json
{
  "AiProvider": {
    "Provider": "Fake" or "AzureOpenAI",
    "Endpoint": "https://YOUR-RESOURCE.openai.azure.com/",
    "DeploymentName": "YOUR-DEPLOYMENT-NAME",
    "Model": "YOUR-MODEL-NAME",
    "ApiKey": "PLACEHOLDER_API_KEY",
    "TimeoutSeconds": 30,
    "SystemPrompt": "You are an Indian GST and HSN classification assistant...",
    "FakeResponse": { "Hsn": ["0000"], "TaxPercentage": 0 }
  }
}
```

Development defaults to `Fake` provider. Azure OpenAI is for production deployment.

## Service Implementation

`HsnClassificationService` depends on `Microsoft.Extensions.AI.IChatClient` (injected).

1. Trim and validate input
2. Build AI prompt from configured system prompt + product name
3. Call `IChatClient` with cancellation token
4. Parse JSON response using `System.Text.Json`
5. Validate all fields (name match, HSN format, tax slab)
6. Return `ErrorOr<HsnClassificationResponse>` or error

Retry once for transient provider failures (HTTP 429/500/502/503/504, network errors).
Do not retry validation errors, parsing failures, or bad config.

## Build and Test

### Build Settings (Directory.Build.props)
- Target: .NET 10
- Nullable: enabled
- Implicit usings: enabled
- Treat warnings as errors: true
- Analysis level: latest
- Enforce code style: true

### CI Workflow (.github/workflows/ci.yml)
```bash
dotnet restore
dotnet build --no-restore
dotnet test --no-build --verbosity normal
```

Runs on pull requests and pushes to `main`.

## Common Tasks for Agents

### Adding a new endpoint
1. Create a request record in `Models/`
2. Create a response record in `Models/`
3. Add validation attributes if needed
4. Implement logic in `Services/`
5. Add controller action in `Controllers/`
6. Add tests (unit + integration)
7. Run `dotnet build` and `dotnet test`

### Modifying AI provider logic
1. Review `Services/HsnClassificationService.cs`
2. Update validation rules if needed
3. Update service unit tests (mock `IChatClient`)
4. Run focused tests: `dotnet test --filter NamePattern`
5. Run full suite: `dotnet test`

### Adding configuration
1. Extend `AiProviderOptions.cs` with new field
2. Add to both `appsettings.json` (placeholder) and `appsettings.Development.json` (override)
3. Add validation logic to `AiProviderOptions.cs`
4. Inject `IOptions<AiProviderOptions>` in service or controller as needed
5. Add config validation tests

### Running locally
```bash
cd src/Sankra.HsnFinder.Api
dotnet run
# API at https://localhost:5001
# OpenAPI at https://localhost:5001/swagger
# Health at https://localhost:5001/health
```

### Testing
```bash
# Run all tests
dotnet test

# Run specific test class
dotnet test --filter ServiceTests

# Run with verbosity
dotnet test --verbosity detailed
```

## Constraints

- No external databases in v1
- No authentication/authorization in v1
- No CORS in v1
- Controller-based API only (no Minimal APIs)
- Use `ErrorOr` for all expected service failures
- Use exceptions only for unexpected bugs
- No provider-specific structured output; use plain JSON
- Do not commit secrets (use placeholders in config files)

## Key Files to Know

- `Directory.Build.props` — Build configuration (edit here for global settings)
- `Directory.Packages.props` — Package versions (edit here for NuGet updates)
- `src/Sankra.HsnFinder.Api/Program.cs` — Service registration and middleware setup
- `src/Sankra.HsnFinder.Api/Services/HsnClassificationService.cs` — Core business logic
- `tests/Sankra.HsnFinder.Api.Tests/` — All test projects
- `.github/workflows/ci.yml` — CI pipeline

## Deferred Decisions

These will be made later:

- Production secret management (API keys, connection strings)
- Authentication and authorization scheme
- CORS allowed origins
- Hosting target and Docker requirements
- Observability, correlation IDs, advanced logging
- Database persistence (if needed)
- Frontend/client integration
