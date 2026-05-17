using System.ClientModel;
using System.Net;
using System.Runtime.CompilerServices;
using FluentAssertions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Sankra.HsnFinder.Api.Models;
using Sankra.HsnFinder.Api.Options;
using Sankra.HsnFinder.Api.Services;
using Xunit;

namespace Sankra.HsnFinder.Api.Tests;

public class HsnClassificationServiceTests
{
    [Fact]
    public async Task ClassifyAsync_WithValidJson_ReturnsNormalizedResponse()
    {
        var chatClient = new StubChatClient(_ => Task.FromResult(JsonResponse(
            """
            {
              "productName": "cotton shirt",
              "hsn": [" 6109 ", "6109", "620520"],
              "taxPercentage": 12
            }
            """)));
        var service = CreateService(chatClient);

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "  cotton shirt  " },
            TestContext.Current.CancellationToken);

        result.IsError.Should().BeFalse();
        result.Value.ProductName.Should().Be("cotton shirt");
        result.Value.Hsn.Should().Equal("6109", "620520");
        result.Value.TaxPercentage.Should().Be(12m);
    }

    [Fact]
    public async Task ClassifyAsync_IncludesJsonOnlyPromptInstructions()
    {
        var chatClient = new StubChatClient(_ => Task.FromResult(JsonResponse(
            """
            {"productName":"cotton shirt","hsn":["6109"],"taxPercentage":12}
            """)));
        var service = CreateService(chatClient);

        await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "cotton shirt" },
            TestContext.Current.CancellationToken);

        var promptText = string.Join('\n', chatClient.CapturedMessages.Select(m => m.Text));
        promptText.Should().Contain("Return only JSON");
        promptText.Should().Contain("productName");
        promptText.Should().Contain("hsn");
        promptText.Should().Contain("taxPercentage");
        promptText.Should().Contain("cotton shirt");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("a")]
    public async Task ClassifyAsync_WithInvalidProductName_ReturnsValidationError(string productName)
    {
        var chatClient = new StubChatClient(_ => throw new InvalidOperationException("should not call AI"));
        var service = CreateService(chatClient);

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = productName },
            TestContext.Current.CancellationToken);

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("HsnClassification.InvalidProductName");
        chatClient.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task ClassifyAsync_WithMalformedJson_ReturnsProviderOutputError()
    {
        var service = CreateService(new StubChatClient(_ => Task.FromResult(JsonResponse("not-json"))));

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "cotton shirt" },
            TestContext.Current.CancellationToken);

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("HsnClassification.InvalidProviderResponse");
    }

    [Fact]
    public async Task ClassifyAsync_WithMissingFields_ReturnsProviderOutputError()
    {
        var service = CreateService(new StubChatClient(_ => Task.FromResult(JsonResponse(
            """{"productName":"cotton shirt","hsn":["6109"]}"""))));

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "cotton shirt" },
            TestContext.Current.CancellationToken);

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("HsnClassification.InvalidProviderResponse");
    }

    [Fact]
    public async Task ClassifyAsync_WithProductNameMismatch_ReturnsProviderOutputError()
    {
        var service = CreateService(new StubChatClient(_ => Task.FromResult(JsonResponse(
            """{"productName":"steel rod","hsn":["6109"],"taxPercentage":12}"""))));

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "cotton shirt" },
            TestContext.Current.CancellationToken);

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("HsnClassification.InvalidProviderResponse");
    }

    [Theory]
    [InlineData("""{"productName":"cotton shirt","hsn":[],"taxPercentage":12}""")]
    [InlineData("""{"productName":"cotton shirt","hsn":["61A9"],"taxPercentage":12}""")]
    [InlineData("""{"productName":"cotton shirt","hsn":["610"],"taxPercentage":12}""")]
    [InlineData("""{"productName":"cotton shirt","hsn":["610912345"],"taxPercentage":12}""")]
    public async Task ClassifyAsync_WithInvalidHsn_ReturnsProviderOutputError(string responseJson)
    {
        var service = CreateService(new StubChatClient(_ => Task.FromResult(JsonResponse(responseJson))));

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "cotton shirt" },
            TestContext.Current.CancellationToken);

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("HsnClassification.InvalidProviderResponse");
    }

    [Fact]
    public async Task ClassifyAsync_WithInvalidGstSlab_ReturnsProviderOutputError()
    {
        var service = CreateService(new StubChatClient(_ => Task.FromResult(JsonResponse(
            """{"productName":"cotton shirt","hsn":["6109"],"taxPercentage":7}"""))));

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "cotton shirt" },
            TestContext.Current.CancellationToken);

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("HsnClassification.InvalidProviderResponse");
    }

    [Fact]
    public async Task ClassifyAsync_WithTimeout_ReturnsTimeoutError()
    {
        var service = CreateService(
            new StubChatClient(_ => throw new TimeoutException("provider timed out")),
            timeoutSeconds: 1);

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "cotton shirt" },
            TestContext.Current.CancellationToken);

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("HsnClassification.ProviderTimeout");
    }

    [Fact]
    public async Task ClassifyAsync_RetriesOneTransientFailure()
    {
        var attempts = 0;
        var service = CreateService(new StubChatClient(_ =>
        {
            attempts++;
            if (attempts == 1)
                throw new HttpRequestException("busy", null, HttpStatusCode.ServiceUnavailable);

            return Task.FromResult(JsonResponse(
                """{"productName":"cotton shirt","hsn":["6109"],"taxPercentage":12}"""));
        }));

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "cotton shirt" },
            TestContext.Current.CancellationToken);

        result.IsError.Should().BeFalse();
        attempts.Should().Be(2);
    }

    [Fact]
    public async Task ClassifyAsync_WithClientResultException_ReturnsProviderUnavailable()
    {
        var chatClient = new StubChatClient(_ =>
            throw new ClientResultException("HTTP 404 (404) Resource not found", null, null));
        var service = CreateService(chatClient);

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "cotton shirt" },
            TestContext.Current.CancellationToken);

        result.IsError.Should().BeTrue();
        result.FirstError.Code.Should().Be("HsnClassification.ProviderUnavailable");
        chatClient.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task ClassifyAsync_DoesNotRetryParsingFailures()
    {
        var chatClient = new StubChatClient(_ => Task.FromResult(JsonResponse("not-json")));
        var service = CreateService(chatClient);

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "cotton shirt" },
            TestContext.Current.CancellationToken);

        result.IsError.Should().BeTrue();
        chatClient.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task ClassifyAsync_PropagatesCancellationTokenToChatClient()
    {
        using var cts = new CancellationTokenSource();
        var service = CreateService(new StubChatClient(call =>
        {
            call.CancellationToken.Should().Be(cts.Token);
            return Task.FromResult(JsonResponse(
                """{"productName":"cotton shirt","hsn":["6109"],"taxPercentage":12}"""));
        }));

        var result = await service.ClassifyAsync(
            new HsnClassificationRequest { ProductName = "cotton shirt" },
            cts.Token);

        result.IsError.Should().BeFalse();
    }

    private static HsnClassificationService CreateService(
        IChatClient chatClient,
        int timeoutSeconds = 30)
    {
        var options = Microsoft.Extensions.Options.Options.Create(new AiProviderOptions
        {
            Provider = "AzureAIAgent",
            Endpoint = "https://example.services.ai.azure.com/api/projects/proj-id/openai/v1",
            AgentName = "test-agent",
            TimeoutSeconds = timeoutSeconds,
            SystemPrompt = "You are an Indian GST and HSN classification assistant.",
        });

        return new HsnClassificationService(
            chatClient,
            options,
            NullLogger<HsnClassificationService>.Instance);
    }

    private static ChatResponse JsonResponse(string text)
        => new(new ChatMessage(ChatRole.Assistant, text));

    private sealed record ChatCall(
        IReadOnlyList<ChatMessage> Messages,
        ChatOptions? Options,
        CancellationToken CancellationToken);

    private sealed class StubChatClient : IChatClient
    {
        private readonly Func<ChatCall, Task<ChatResponse>> _handler;

        public StubChatClient(Func<ChatCall, Task<ChatResponse>> handler)
        {
            _handler = handler;
        }

        public int CallCount { get; private set; }
        public IReadOnlyList<ChatMessage> CapturedMessages { get; private set; } = [];
        public ChatClientMetadata Metadata { get; } = new("Stub", null, null);

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> chatMessages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            CapturedMessages = chatMessages.ToList();
            return _handler(new ChatCall(CapturedMessages, options, cancellationToken));
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> chatMessages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var response = await GetResponseAsync(chatMessages, options, cancellationToken);
            yield return new ChatResponseUpdate
            {
                Role = ChatRole.Assistant,
                Contents = [new TextContent(response.Text ?? string.Empty)],
            };
        }

        public object? GetService(Type serviceType, object? serviceKey = null)
            => serviceType.IsInstanceOfType(this) ? this : null;

        public void Dispose() { }
    }
}
