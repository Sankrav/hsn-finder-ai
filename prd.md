## Problem Statement

Developers need a new C# Web API that accepts a product name and returns likely Indian HSN codes plus the applicable GST tax percentage. The API must avoid Minimal APIs, use controller-based ASP.NET Core, and keep the AI provider/model configurable so the project can start locally with a fake provider and later use Azure OpenAI deployments.

## Solution

Build `Sankra.HsnFinder.Api`, a .NET 10 controller-based Web API with a single classification endpoint. The endpoint accepts `productName`, validates it, calls an AI abstraction, validates the JSON returned by the AI provider, and responds with normalized HSN codes and one GST slab value. The service layer will use `Microsoft.Extensions.AI.IChatClient`, `ErrorOr` for expected failures, `ProblemDetails` for HTTP errors, and centralized configuration for provider selection.

## User Stories

1. As an API consumer, I want to submit a product name, so that I can receive likely HSN codes and GST tax percentage.
2. As an API consumer, I want invalid product names rejected clearly, so that I can fix request data.
3. As an API consumer, I want malformed AI responses hidden behind controlled error responses, so that the API contract remains stable.
4. As a developer, I want a fake provider, so that I can run and test the API without Azure credentials.
5. As a developer, I want Azure OpenAI configuration in appsettings, so that I can switch provider/model/deployment without changing application logic.
6. As a developer, I want the service to depend on `IChatClient`, so that provider-specific SDK details stay outside business logic.
7. As a developer, I want expected failures represented with `ErrorOr`, so that service code does not throw exceptions for normal error paths.
8. As a developer, I want strict response validation, so that bad AI output cannot leak to API clients.
9. As a developer, I want OpenAPI and an interactive development UI, so that I can manually exercise the endpoint.
10. As a developer, I want CI to restore, build, and test the solution, so that changes are automatically verified.
11. As a repository maintainer, I want shared agent instruction files, so that Codex, Claude, Gemini, and GitHub Copilot follow the same project guidance.

## Implementation Decisions

- Build a greenfield .NET 10 solution named `Sankra.HsnFinder`.
- Use controller-based ASP.NET Core Web API, not Minimal APIs.
- Keep one API project and one test project.
- Use flat folders for controllers, models, options, services, and extensions.
- Expose `POST /api/hsn-classifications`.
- Return `200 OK` with `productName`, `hsn`, and `taxPercentage`.
- Use `ProblemDetails` for `400`, `502`, `504`, and `500` error cases.
- Use `Microsoft.Extensions.AI` as the provider-neutral AI abstraction.
- Implement both `Fake` and `AzureOpenAI` provider wiring behind `IChatClient`.
- Use configurable `AiProvider` settings for provider, endpoint, deployment name, model, API key, timeout, prompt, and fake response.
- Default development config to the fake provider.
- Validate config at startup and fail fast for invalid provider settings.
- Use plain JSON prompting and strict local parsing/validation.
- Restrict GST tax percentage to `0`, `0.25`, `3`, `5`, `12`, `18`, or `28`.
- Normalize HSN values by trimming and removing duplicates while preserving order.
- Use Central Package Management with `Directory.Build.props` and `Directory.Packages.props`.
- Treat warnings as errors and enable nullable reference types, implicit usings, SDK analyzers, and code style enforcement.
- Include OpenAPI, health check, README, `.editorconfig`, `.gitignore`, sample `.http` file, GitHub Actions CI, and canonical agent instruction symlinks.
- Defer database, authentication, CORS, Docker, production secret strategy, and advanced observability.

## Testing Decisions

- Favor tests around external behavior and service contracts over implementation details.
- Use xUnit v3, FluentAssertions, and ASP.NET Core integration testing.
- Service tests will stub `IChatClient` to cover valid JSON, malformed JSON, mismatched product name, invalid HSN values, invalid GST slabs, timeout, and retry behavior.
- API integration tests will use `WebApplicationFactory` with the fake provider to verify success, validation errors, provider errors, and health checks.
- Config tests will verify fake provider, Azure OpenAI provider, and unsupported provider validation.

## Out of Scope

- Database persistence.
- User interface.
- Authentication and authorization.
- CORS policy.
- Docker/deployment assets.
- Production secret management.
- Real Azure credentials in repository files.
- Correlation ID middleware and advanced observability.
- API versioning.
- Provider-specific structured output features.

## Further Notes

The repo is currently greenfield except for `.codegraph/` and `technical_requirements.md`. Implementation issues should be dependency-aware and thin enough for `run-with-it` to execute later. `create-git-issue` provides routing hints only; `run-with-it` remains the final runtime routing authority.
