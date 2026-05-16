using Azure;
using Azure.AI.OpenAI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Sankra.HsnFinder.Api.Options;
using Sankra.HsnFinder.Api.Services;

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
        var options = configuration
            .GetSection(AiProviderOptions.SectionName)
            .Get<AiProviderOptions>()
            ?? throw new InvalidOperationException(
                $"Missing '{AiProviderOptions.SectionName}' configuration section.");

        options.Validate();

        switch (options.Provider)
        {
            case "Fake":
                services.AddSingleton<IChatClient>(sp =>
                {
                    var opts = sp.GetRequiredService<IOptions<AiProviderOptions>>().Value;
                    return new FakeChatClient(opts);
                });
                break;

            case "AzureOpenAI":
                services.AddSingleton<IChatClient>(sp =>
                {
                    var opts = sp.GetRequiredService<IOptions<AiProviderOptions>>().Value;
                    var azureClient = new AzureOpenAIClient(
                        new Uri(opts.Endpoint!),
                        new AzureKeyCredential(opts.ApiKey!));
                    return azureClient.GetChatClient(opts.DeploymentName!).AsIChatClient();
                });
                break;
        }

        return services;
    }
}
