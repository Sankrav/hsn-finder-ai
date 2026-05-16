# Sankra HSN Finder API

A C# ASP.NET Core Web API for Indian GST and HSN code classification using AI.

## Quick Start

### Prerequisites

- .NET 10 SDK
- A code editor or IDE (Visual Studio, VS Code, etc.)

### Local Development

1. **Restore dependencies:**
   ```bash
   dotnet restore
   ```

2. **Build the solution:**
   ```bash
   dotnet build
   ```

3. **Run the API:**
   ```bash
   dotnet run --project src/Sankra.HsnFinder.Api
   ```

   The API will start on `https://localhost:5001` by default.

4. **Check health:**
   ```bash
   curl https://localhost:5001/health
   ```

### Configuration

By default, the API uses the **Fake** provider for local development. To switch to **Azure OpenAI**, edit `appsettings.Development.json`:

```json
{
  "AiProvider": {
    "Provider": "AzureOpenAI",
    "Endpoint": "https://YOUR-RESOURCE.openai.azure.com/",
    "DeploymentName": "YOUR-DEPLOYMENT-NAME",
    "ApiKey": "YOUR-API-KEY"
  }
}
```

### Sample API Request

**Health Check:**
```http
GET https://localhost:5001/health
```

**Classify Product:**
```http
POST https://localhost:5001/api/hsn-classifications
Content-Type: application/json

{
  "productName": "cotton shirt"
}
```

**Expected Response:**
```json
{
  "productName": "cotton shirt",
  "hsn": ["6109", "6205"],
  "taxPercentage": 12
}
```

### Running Tests

```bash
dotnet test
```

## Project Structure

- `src/Sankra.HsnFinder.Api/` — ASP.NET Core Web API project
- `tests/Sankra.HsnFinder.Api.Tests/` — xUnit test project
- `Directory.Build.props` — Shared build configuration (nullable, strict warnings, analysis)
- `Directory.Packages.props` — Central package version management

## Features

- **Fake Provider** — Returns configured HSN and tax values for local testing
- **Azure OpenAI Provider** — Production-ready LLM integration
- **Resilience** — Automatic retry for transient failures
- **Request Validation** — Strict input validation with meaningful error messages
- **OpenAPI** — Interactive API documentation at `/swagger`

## Agent Instructions

See [AGENTS.md](./AGENTS.md) for shared agent instructions. Symlinks to this file are available for common AI agent platforms:
- `CLAUDE.md` — Claude (GitHub Copilot)
- `GEMINI.md` — Gemini
- `.github/copilot-instructions.md` — GitHub Copilot (in-browser)

## Notes

- No authentication or CORS in v1
- No database persistence in v1
- Configuration secrets are for development/testing only; production secret management is deferred
