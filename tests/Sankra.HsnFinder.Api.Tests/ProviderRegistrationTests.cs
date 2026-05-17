using System.Collections.Generic;
using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sankra.HsnFinder.Api.Extensions;
using Xunit;

namespace Sankra.HsnFinder.Api.Tests;

public class ProviderRegistrationTests
{
    [Fact]
    public async Task Application_StartsSuccessfully_WithAzureAIAgentProvider()
    {
        await using var factory = new WebApplicationFactory<Program>();

        var client = factory.CreateClient();
        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public void AddConfiguredAiProvider_WithUnsupportedProvider_ThrowsInvalidOperationException()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiProvider:Provider"] = "UnsupportedProvider",
                ["AiProvider:TimeoutSeconds"] = "30",
                ["AiProvider:SystemPrompt"] = "test prompt",
            })
            .Build();

        var services = new ServiceCollection();

        var act = () => services.AddConfiguredAiProvider(config);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*'UnsupportedProvider'*");
    }

    [Fact]
    public void AddConfiguredAiProvider_WithMissingSection_ThrowsInvalidOperationException()
    {
        var config = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();

        var act = () => services.AddConfiguredAiProvider(config);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void AddConfiguredAiProvider_WithValidAzureAIAgentConfig_RegistersIChatClient()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiProvider:Provider"] = "AzureAIAgent",
                ["AiProvider:Endpoint"] = "https://example.services.ai.azure.com/api/projects/proj-id/openai/v1",
                ["AiProvider:AgentName"] = "my-agent",
                ["AiProvider:TimeoutSeconds"] = "30",
                ["AiProvider:SystemPrompt"] = "test prompt",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddHsnFinderServices(config);

        using var provider = services.BuildServiceProvider();
        var chatClient = provider.GetService<Microsoft.Extensions.AI.IChatClient>();

        chatClient.Should().NotBeNull();
    }

    [Fact]
    public void AddConfiguredAiProvider_WithAzureAIAgent_MissingEndpoint_ThrowsInvalidOperationException()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiProvider:Provider"] = "AzureAIAgent",
                ["AiProvider:AgentName"] = "my-agent",
                ["AiProvider:TimeoutSeconds"] = "30",
                ["AiProvider:SystemPrompt"] = "test prompt",
            })
            .Build();

        var services = new ServiceCollection();

        var act = () => services.AddConfiguredAiProvider(config);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Endpoint*");
    }

    [Fact]
    public void AddConfiguredAiProvider_WithAzureAIAgent_MissingAgentName_ThrowsInvalidOperationException()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiProvider:Provider"] = "AzureAIAgent",
                ["AiProvider:Endpoint"] = "https://example.services.ai.azure.com/api/projects/proj-id/openai/v1",
                ["AiProvider:TimeoutSeconds"] = "30",
                ["AiProvider:SystemPrompt"] = "test prompt",
            })
            .Build();

        var services = new ServiceCollection();

        var act = () => services.AddConfiguredAiProvider(config);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*AgentName*");
    }
}
