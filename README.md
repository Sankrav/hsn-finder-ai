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

5. **Open local API docs:**
   ```bash
   Browse to https://localhost:5001/swagger
   ```
   (Only enabled in Development).

### Configuration

By default, the API uses the **Fake** provider for local development with values under:

```json
{
  "AiProvider": {
    "Provider": "Fake",
    "FakeResponse": {
      "Hsn": ["6109", "6205"],
      "TaxPercentage": 12
    }
  }
}
```

To switch to **Azure OpenAI**, edit `appsettings.Development.json`:

```json
{
  "AiProvider": {
    "Provider": "AzureOpenAI",
    "Endpoint": "https://YOUR-RESOURCE.openai.azure.com/",
    "DeploymentName": "YOUR-DEPLOYMENT-NAME",
    "Model": "gpt-4o-mini",
    "ApiKey": "YOUR_API_KEY",
    "TimeoutSeconds": 30
  }
}
```

## Fake Provider behavior

- Echoes the request `productName` (trimmed).
- Uses the configured `AiProvider:FakeResponse` values for `hsn` and `taxPercentage` to return deterministic responses for local testing.

## API samples

### Health Check
```http
GET https://localhost:5001/health
```

### Classify Product
```http
POST https://localhost:5001/api/hsn-classifications
Content-Type: application/json

{
  "productName": "cotton shirt"
}
```

**Expected success response**
```json
{
  "productName": "cotton shirt",
  "hsn": ["6109", "6205"],
  "taxPercentage": 12
}
```

**Expected validation error (400)**
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "productName": [
      "Product name must be between 2 and 200 characters."
    ]
  }
}
```

**Expected provider response mapping error (502)**
```json
{
  "title": "The AI provider returned an invalid response.",
  "status": 502
}
```

### Run Tests

```bash
dotnet test
```

Issue #5 verification commands:
```bash
dotnet restore
dotnet build --no-restore
dotnet test --no-build --verbosity normal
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

## Notes

- No authentication or CORS in v1
- No database persistence in v1
- Configuration secrets are for development/testing only; production secret management is deferred
- See [AGENTS.md](./AGENTS.md) for shared agent instructions.
