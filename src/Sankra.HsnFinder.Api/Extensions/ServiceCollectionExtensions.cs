using Azure.AI.Extensions.OpenAI;
using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Sankra.HsnFinder.Api.Options;
using Sankra.HsnFinder.Api.Services;

#pragma warning disable OPENAI001

namespace Sankra.HsnFinder.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddHsnFinderServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<AiProviderOptions>()
            .Bind(configuration.GetSection(AiProviderOptions.SectionName));

        services.AddConfiguredAiProvider(configuration);
        services.AddScoped<IHsnClassificationService, HsnClassificationService>();

        return services;
    }

    public static IServiceCollection AddConfiguredAiProvider(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        AiProviderOptions options = configuration
            .GetSection(AiProviderOptions.SectionName)
            .Get<AiProviderOptions>()
            ?? throw new InvalidOperationException(
                $"Missing '{AiProviderOptions.SectionName}' configuration section.");

        options.Validate();

        _ = services.AddSingleton<IChatClient>(sp =>
        {
            AiProviderOptions opts = sp.GetRequiredService<IOptions<AiProviderOptions>>().Value;

            AIProjectClient projectClient = new(
                endpoint: new Uri(opts.Endpoint!),
                tokenProvider: new DefaultAzureCredential());

            AgentReference agentReference = new(
                name: opts.AgentName!,
                version: opts.AgentVersion ?? "1");

            ProjectResponsesClient responseClient =
                projectClient.OpenAI.GetProjectResponsesClientForAgent(agentReference);

            return new FoundryAgentChatClient(responseClient);
        });

        return services;
    }
}
