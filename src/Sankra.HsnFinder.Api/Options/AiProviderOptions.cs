namespace Sankra.HsnFinder.Api.Options;

public sealed class AiProviderOptions
{
    public const string SectionName = "AiProvider";

    public string Provider { get; set; } = string.Empty;
    public string? Endpoint { get; set; }
    public string? DeploymentName { get; set; }
    public string? Model { get; set; }
    public string? ApiKey { get; set; }
    public int TimeoutSeconds { get; set; }
    public string SystemPrompt { get; set; } = string.Empty;
    public FakeResponseOptions? FakeResponse { get; set; }

    public void Validate()
    {
        if (TimeoutSeconds <= 0)
            throw new InvalidOperationException(
                "AiProvider:TimeoutSeconds must be greater than 0.");

        if (string.IsNullOrWhiteSpace(SystemPrompt))
            throw new InvalidOperationException(
                "AiProvider:SystemPrompt must not be empty.");

        switch (Provider)
        {
            case "Fake":
                if (FakeResponse is null)
                    throw new InvalidOperationException(
                        "AiProvider:FakeResponse must be configured for the Fake provider.");
                if (FakeResponse.Hsn is null || FakeResponse.Hsn.Length == 0)
                    throw new InvalidOperationException(
                        "AiProvider:FakeResponse:Hsn must contain at least one value.");
                if (FakeResponse.TaxPercentage is null)
                    throw new InvalidOperationException(
                        "AiProvider:FakeResponse:TaxPercentage must be configured for the Fake provider.");
                break;

            case "AzureOpenAI":
            case "OpenAICompatible":
                if (string.IsNullOrWhiteSpace(Endpoint))
                    throw new InvalidOperationException(
                        $"AiProvider:Endpoint must be configured for the {Provider} provider.");
                if (string.IsNullOrWhiteSpace(DeploymentName))
                    throw new InvalidOperationException(
                        $"AiProvider:DeploymentName must be configured for the {Provider} provider.");
                if (string.IsNullOrWhiteSpace(ApiKey))
                    throw new InvalidOperationException(
                        $"AiProvider:ApiKey must be configured for the {Provider} provider.");
                break;

            default:
                throw new InvalidOperationException(
                    $"AiProvider:Provider '{Provider}' is not supported. Supported values: Fake, AzureOpenAI, OpenAICompatible.");
        }
    }
}

public sealed class FakeResponseOptions
{
    public string[] Hsn { get; set; } = [];
    public decimal? TaxPercentage { get; set; }
}
