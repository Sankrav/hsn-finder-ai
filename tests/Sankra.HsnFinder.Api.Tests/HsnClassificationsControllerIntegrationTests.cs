using System.Net;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Sankra.HsnFinder.Api.Models;
using Xunit;

namespace Sankra.HsnFinder.Api.Tests;

public class HsnClassificationsControllerIntegrationTests
{
    [Fact]
    public async Task Post_HsnClassification_WithValidProduct_Returns200WithClassification()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        using var content = new StringContent(
            """{"productName":"cotton shirt"}""",
            Encoding.UTF8,
            "application/json");

        var response = await client.PostAsync(
            "/api/hsn-classifications",
            content,
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<HsnClassificationResponse>(
            cancellationToken: TestContext.Current.CancellationToken);

        result.Should().NotBeNull();
        result!.ProductName.Should().Be("cotton shirt");
        result.Hsn.Should().BeEquivalentTo(["6109", "6205"]);
        result.TaxPercentage.Should().Be(12m);
    }

    [Fact]
    public async Task Post_HsnClassification_WithInvalidProduct_Returns400ProblemDetails()
    {
        await using var factory = new TestWebApplicationFactory();
        using var client = factory.CreateClient();

        using var content = new StringContent(
            """{"productName":"   "}""",
            Encoding.UTF8,
            "application/json");

        var response = await client.PostAsync(
            "/api/hsn-classifications",
            content,
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(
            cancellationToken: TestContext.Current.CancellationToken);

        problem.Should().NotBeNull();
        problem!.Errors.Should().ContainKey("productName");
    }

    [Fact]
    public async Task Post_HsnClassification_WithMalformedProviderResponse_Returns502ProblemDetails()
    {
        var trackingClient = new TrackingChatClient(_ => Task.FromResult(NotJsonResponse()));

        await using var factory = new TestWebApplicationFactory(services =>
        {
            services.RemoveAll<IChatClient>();
            services.AddSingleton<IChatClient>(trackingClient);
        });
        using var client = factory.CreateClient();

        using var content = new StringContent(
            """{"productName":"cotton shirt"}""",
            Encoding.UTF8,
            "application/json");

        var response = await client.PostAsync(
            "/api/hsn-classifications",
            content,
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            cancellationToken: TestContext.Current.CancellationToken);

        problem.Should().NotBeNull();
        problem!.Status.Should().Be((int)HttpStatusCode.BadGateway);
        trackingClient.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task Get_Health_DoesNotInvokeAiProvider()
    {
        var trackingClient = new TrackingChatClient(_ => throw new InvalidOperationException("AI should not be called"));
        await using var factory = new TestWebApplicationFactory(services =>
        {
            services.RemoveAll<IChatClient>();
            services.AddSingleton<IChatClient>(trackingClient);
        });
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        trackingClient.CallCount.Should().Be(0);
    }

    private static ChatResponse NotJsonResponse()
        => new(new ChatMessage(ChatRole.Assistant, "not-json"));

    private sealed class TestWebApplicationFactory(
        Action<IServiceCollection>? configureServices = null)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AiProvider:Provider"] = "Fake",
                    ["AiProvider:TimeoutSeconds"] = "30",
                    ["AiProvider:SystemPrompt"] = "You are an Indian GST and HSN classification assistant.",
                    ["AiProvider:FakeResponse:Hsn:0"] = "6109",
                    ["AiProvider:FakeResponse:Hsn:1"] = "6205",
                    ["AiProvider:FakeResponse:TaxPercentage"] = "12",
                });
            });

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IChatClient>();
                services.AddSingleton<IChatClient>(
                    _ => new TrackingChatClient(call => Task.FromResult(ValidJsonResponse())));
                configureServices?.Invoke(services);
            });
        }
    }

    private static ChatResponse ValidJsonResponse()
        => new(new ChatMessage(
            ChatRole.Assistant,
            """{"productName":"cotton shirt","hsn":["6109","6205"],"taxPercentage":12}"""));

    private sealed class TrackingChatClient(
        Func<ChatCall, Task<ChatResponse>> handler)
        : IChatClient
    {
        private readonly Func<ChatCall, Task<ChatResponse>> _handler = handler;

        public int CallCount { get; private set; }

        public ChatClientMetadata Metadata { get; } = new("Tracking", null, null);

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> chatMessages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return _handler(new ChatCall(chatMessages, options, cancellationToken));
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

        public void Dispose()
        {
        }
    }

    private sealed record ChatCall(
        IEnumerable<ChatMessage> Messages,
        ChatOptions? Options,
        CancellationToken CancellationToken);
}
