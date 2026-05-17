using System.Text.Json;
using Azure.AI.Extensions.OpenAI;
using Azure.AI.Projects;
using Azure.Identity;
using ErrorOr;
using HsnFinder.Api.Configuration;
using HsnFinder.Api.Models.Agent;
using HsnFinder.Api.Models.Responses;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Polly;

namespace HsnFinder.Api.Services;

public sealed class HsnLookupService(
    IOptions<AzureAiSettings> azureSettings,
    IOptions<CacheSettings> cacheSettings,
    IMemoryCache cache,
    ResiliencePipeline resiliencePipeline,
    ILogger<HsnLookupService> logger) : IHsnLookupService
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private const string AgentPromptTemplate = """
        Return JSON only for the product "{0}" with this schema:
        {
          "name": "product name",
          "hsn": "string or array of strings",
          "tax_scenarios": [
            {
              "condition": "when this tax rate applies",
              "tax_percentage": "GST percentage as a string"
            }
          ]
        }
        """;

    public async Task<ErrorOr<HsnLookupResponse>> LookupAsync(string productName, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"hsn:{productName.ToLowerInvariant().Trim()}";

        if (cache.TryGetValue(cacheKey, out HsnLookupResponse? cached))
        {
            logger.LogInformation("Cache hit for product: {ProductName}", productName);
            return cached!;
        }

        try
        {
            var projectClient = new AIProjectClient(new Uri(azureSettings.Value.Endpoint), new DefaultAzureCredential());
            var agentRef = new AgentReference(name: azureSettings.Value.AgentName, version: azureSettings.Value.AgentVersion);
            var responseClient = projectClient.ProjectOpenAIClient.GetProjectResponsesClientForAgent(agentRef);

            var agentResponse = await resiliencePipeline.ExecuteAsync(
                ct =>
                {
                    ct.ThrowIfCancellationRequested();

                    var result = responseClient.CreateResponse(string.Format(AgentPromptTemplate, productName));
                    return ValueTask.FromResult(result.Value.GetOutputText());
                },
                cancellationToken);

            HsnAgentResult? agentResult;

            try
            {
                agentResult = JsonSerializer.Deserialize<HsnAgentResult>(agentResponse, JsonSerializerOptions);
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Failed to parse agent response for {ProductName}", productName);
                return Error.Unexpected("deserialization_failed", "Failed to parse agent response.");
            }

            if (agentResult is null)
            {
                logger.LogError("Failed to parse agent response for {ProductName}", productName);
                return Error.Unexpected("deserialization_failed", "Failed to parse agent response.");
            }

            var response = new HsnLookupResponse(
                agentResult.Name,
                agentResult.Hsn,
                agentResult.TaxScenarios
                    .Select(taxScenario => new TaxScenario(taxScenario.Condition, taxScenario.TaxPercentage))
                    .ToArray());

            cache.Set(cacheKey, response, TimeSpan.FromDays(cacheSettings.Value.TtlDays));
            logger.LogInformation("Cached HSN result for {ProductName} with TTL {TtlDays} days", productName, cacheSettings.Value.TtlDays);

            return response;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "All Azure AI retries exhausted for {ProductName}: {Message}", productName, ex.Message);
            return Error.Failure("azure_ai_unavailable", "Azure AI Foundry is currently unavailable.");
        }
    }
}
