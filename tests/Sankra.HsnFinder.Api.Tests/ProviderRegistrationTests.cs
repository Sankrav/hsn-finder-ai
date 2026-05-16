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
    public async Task Application_StartsSuccessfully_WithFakeProvider()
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
    public void AddConfiguredAiProvider_WithValidFakeConfig_RegistersIchatClient()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiProvider:Provider"] = "Fake",
                ["AiProvider:TimeoutSeconds"] = "30",
                ["AiProvider:SystemPrompt"] = "test prompt",
                ["AiProvider:FakeResponse:Hsn:0"] = "0000",
                ["AiProvider:FakeResponse:TaxPercentage"] = "0",
            })
            .Build();

        var services = new ServiceCollection();
        services.AddHsnFinderServices(config);

        using var provider = services.BuildServiceProvider();
        var chatClient = provider.GetService<Microsoft.Extensions.AI.IChatClient>();

        chatClient.Should().NotBeNull();
    }

    [Fact]
    public void AddConfiguredAiProvider_WithValidAzureOpenAIConfig_PassesValidation()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiProvider:Provider"] = "AzureOpenAI",
                ["AiProvider:Endpoint"] = "https://example.openai.azure.com/",
                ["AiProvider:DeploymentName"] = "my-deployment",
                ["AiProvider:ApiKey"] = "placeholder-key",
                ["AiProvider:TimeoutSeconds"] = "30",
                ["AiProvider:SystemPrompt"] = "test prompt",
            })
            .Build();

        var services = new ServiceCollection();

        // Validation passes (IChatClient factory is lazy — only fails when resolved)
        var act = () => services.AddConfiguredAiProvider(config);

        act.Should().NotThrow();
    }

    [Fact]
    public void AddConfiguredAiProvider_WithValidOpenAICompatibleConfig_PassesValidation()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiProvider:Provider"] = "OpenAICompatible",
                ["AiProvider:Endpoint"] = "https://example.services.ai.azure.com/openai/v1",
                ["AiProvider:DeploymentName"] = "gpt-5.4-pro",
                ["AiProvider:ApiKey"] = "placeholder-key",
                ["AiProvider:TimeoutSeconds"] = "30",
                ["AiProvider:SystemPrompt"] = "test prompt",
            })
            .Build();

        var services = new ServiceCollection();

        var act = () => services.AddConfiguredAiProvider(config);

        act.Should().NotThrow();
    }

    [Fact]
    public void AddConfiguredAiProvider_WithMissingFakeResponse_ThrowsInvalidOperationException()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiProvider:Provider"] = "Fake",
                ["AiProvider:TimeoutSeconds"] = "30",
                ["AiProvider:SystemPrompt"] = "test prompt",
            })
            .Build();

        var services = new ServiceCollection();

        var act = () => services.AddConfiguredAiProvider(config);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*FakeResponse*");
    }

    [Fact]
    public void AddConfiguredAiProvider_WithAzureOpenAIMissingEndpoint_ThrowsInvalidOperationException()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiProvider:Provider"] = "AzureOpenAI",
                ["AiProvider:DeploymentName"] = "deployment",
                ["AiProvider:ApiKey"] = "key",
                ["AiProvider:TimeoutSeconds"] = "30",
                ["AiProvider:SystemPrompt"] = "test prompt",
            })
            .Build();

        var services = new ServiceCollection();

        var act = () => services.AddConfiguredAiProvider(config);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Endpoint*");
    }
}
