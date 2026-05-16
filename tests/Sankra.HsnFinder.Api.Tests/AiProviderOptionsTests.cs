using FluentAssertions;
using Sankra.HsnFinder.Api.Options;
using Xunit;

namespace Sankra.HsnFinder.Api.Tests;

public class AiProviderOptionsTests
{
    [Fact]
    public void Validate_ValidFakeConfig_DoesNotThrow()
    {
        var options = new AiProviderOptions
        {
            Provider = "Fake",
            TimeoutSeconds = 30,
            SystemPrompt = "You are a helpful assistant.",
            FakeResponse = new FakeResponseOptions { Hsn = ["0000"], TaxPercentage = 0 },
        };

        var act = () => options.Validate();

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_ValidAzureOpenAIConfig_DoesNotThrow()
    {
        var options = new AiProviderOptions
        {
            Provider = "AzureOpenAI",
            Endpoint = "https://example.openai.azure.com/",
            DeploymentName = "my-deployment",
            ApiKey = "my-api-key",
            TimeoutSeconds = 30,
            SystemPrompt = "You are a helpful assistant.",
        };

        var act = () => options.Validate();

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_ValidOpenAICompatibleConfig_DoesNotThrow()
    {
        var options = new AiProviderOptions
        {
            Provider = "OpenAICompatible",
            Endpoint = "https://example.services.ai.azure.com/openai/v1",
            DeploymentName = "gpt-5.4-pro",
            ApiKey = "my-api-key",
            TimeoutSeconds = 30,
            SystemPrompt = "You are a helpful assistant.",
        };

        var act = () => options.Validate();

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_UnsupportedProvider_ThrowsInvalidOperationException()
    {
        var options = new AiProviderOptions
        {
            Provider = "Unsupported",
            TimeoutSeconds = 30,
            SystemPrompt = "You are a helpful assistant.",
        };

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*'Unsupported'*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_InvalidTimeoutSeconds_ThrowsInvalidOperationException(int timeoutSeconds)
    {
        var options = new AiProviderOptions
        {
            Provider = "Fake",
            TimeoutSeconds = timeoutSeconds,
            SystemPrompt = "You are a helpful assistant.",
            FakeResponse = new FakeResponseOptions { Hsn = ["0000"], TaxPercentage = 0 },
        };

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*TimeoutSeconds*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_EmptySystemPrompt_ThrowsInvalidOperationException(string systemPrompt)
    {
        var options = new AiProviderOptions
        {
            Provider = "Fake",
            TimeoutSeconds = 30,
            SystemPrompt = systemPrompt,
            FakeResponse = new FakeResponseOptions { Hsn = ["0000"], TaxPercentage = 0 },
        };

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*SystemPrompt*");
    }

    [Fact]
    public void Validate_FakeProvider_MissingFakeResponse_ThrowsInvalidOperationException()
    {
        var options = new AiProviderOptions
        {
            Provider = "Fake",
            TimeoutSeconds = 30,
            SystemPrompt = "You are a helpful assistant.",
            FakeResponse = null,
        };

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*FakeResponse*");
    }

    [Fact]
    public void Validate_FakeProvider_EmptyHsnArray_ThrowsInvalidOperationException()
    {
        var options = new AiProviderOptions
        {
            Provider = "Fake",
            TimeoutSeconds = 30,
            SystemPrompt = "You are a helpful assistant.",
            FakeResponse = new FakeResponseOptions { Hsn = [], TaxPercentage = 0 },
        };

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*FakeResponse:Hsn*");
    }

    [Fact]
    public void Validate_AzureOpenAI_MissingEndpoint_ThrowsInvalidOperationException()
    {
        var options = new AiProviderOptions
        {
            Provider = "AzureOpenAI",
            Endpoint = null,
            DeploymentName = "deployment",
            ApiKey = "key",
            TimeoutSeconds = 30,
            SystemPrompt = "You are a helpful assistant.",
        };

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Endpoint*");
    }

    [Fact]
    public void Validate_AzureOpenAI_MissingDeploymentName_ThrowsInvalidOperationException()
    {
        var options = new AiProviderOptions
        {
            Provider = "AzureOpenAI",
            Endpoint = "https://example.openai.azure.com/",
            DeploymentName = null,
            ApiKey = "key",
            TimeoutSeconds = 30,
            SystemPrompt = "You are a helpful assistant.",
        };

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*DeploymentName*");
    }

    [Fact]
    public void Validate_AzureOpenAI_MissingApiKey_ThrowsInvalidOperationException()
    {
        var options = new AiProviderOptions
        {
            Provider = "AzureOpenAI",
            Endpoint = "https://example.openai.azure.com/",
            DeploymentName = "deployment",
            ApiKey = null,
            TimeoutSeconds = 30,
            SystemPrompt = "You are a helpful assistant.",
        };

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*ApiKey*");
    }

    [Fact]
    public void Validate_OpenAICompatible_MissingDeploymentName_ThrowsInvalidOperationException()
    {
        var options = new AiProviderOptions
        {
            Provider = "OpenAICompatible",
            Endpoint = "https://example.services.ai.azure.com/openai/v1",
            DeploymentName = null,
            ApiKey = "key",
            TimeoutSeconds = 30,
            SystemPrompt = "You are a helpful assistant.",
        };

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*DeploymentName*");
    }
}
