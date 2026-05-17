namespace Sankra.HsnFinder.Api.Options;

public sealed class AiProviderOptions
{
    public const string SectionName = "AiProvider";

    public string Provider { get; set; } = string.Empty;
    public string? Endpoint { get; set; }
    public string? ApiKey { get; set; }
    public string? AgentName { get; set; }
    public string? AgentVersion { get; set; }
    public int TimeoutSeconds { get; set; }
    public string SystemPrompt { get; set; } = string.Empty;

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
            case "AzureAIAgent":
                if (string.IsNullOrWhiteSpace(Endpoint))
                    throw new InvalidOperationException(
                        "AiProvider:Endpoint must be configured for the AzureAIAgent provider.");
                if (string.IsNullOrWhiteSpace(AgentName))
                    throw new InvalidOperationException(
                        "AiProvider:AgentName must be configured for the AzureAIAgent provider.");
                break;

            default:
                throw new InvalidOperationException(
                    $"AiProvider:Provider '{Provider}' is not supported. Supported values: AzureAIAgent.");
        }
    }
}
