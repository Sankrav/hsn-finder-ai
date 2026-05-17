using FluentAssertions;
using Sankra.HsnFinder.Api.Options;
using Xunit;

namespace Sankra.HsnFinder.Api.Tests;

public class AiProviderOptionsTests
{
    private static AiProviderOptions ValidAgentOptions() => new()
    {
        Provider = "AzureAIAgent",
        Endpoint = "https://example.services.ai.azure.com/api/projects/proj-id/openai/v1",
        AgentName = "my-agent",
        TimeoutSeconds = 30,
        SystemPrompt = "You are a helpful assistant.",
    };

    [Fact]
    public void Validate_ValidAzureAIAgentConfig_DoesNotThrow()
    {
        var act = () => ValidAgentOptions().Validate();

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_UnsupportedProvider_ThrowsInvalidOperationException()
    {
        var options = ValidAgentOptions();
        options.Provider = "Unsupported";

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*'Unsupported'*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_InvalidTimeoutSeconds_ThrowsInvalidOperationException(int timeoutSeconds)
    {
        var options = ValidAgentOptions();
        options.TimeoutSeconds = timeoutSeconds;

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*TimeoutSeconds*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_EmptySystemPrompt_ThrowsInvalidOperationException(string systemPrompt)
    {
        var options = ValidAgentOptions();
        options.SystemPrompt = systemPrompt;

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*SystemPrompt*");
    }

    [Fact]
    public void Validate_AzureAIAgent_MissingEndpoint_ThrowsInvalidOperationException()
    {
        var options = ValidAgentOptions();
        options.Endpoint = null;

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Endpoint*");
    }

    [Fact]
    public void Validate_AzureAIAgent_MissingAgentName_ThrowsInvalidOperationException()
    {
        var options = ValidAgentOptions();
        options.AgentName = null;

        var act = () => options.Validate();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*AgentName*");
    }
}
