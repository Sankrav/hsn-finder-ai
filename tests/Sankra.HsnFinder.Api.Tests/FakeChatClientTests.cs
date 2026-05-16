using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.AI;
using Sankra.HsnFinder.Api.Options;
using Sankra.HsnFinder.Api.Services;
using Xunit;

namespace Sankra.HsnFinder.Api.Tests;

public class FakeChatClientTests
{
    private static AiProviderOptions BuildOptions(string[] hsn, decimal taxPercentage) =>
        new()
        {
            Provider = "Fake",
            TimeoutSeconds = 30,
            SystemPrompt = "You are a helpful assistant.",
            FakeResponse = new FakeResponseOptions { Hsn = hsn, TaxPercentage = taxPercentage },
        };

    [Fact]
    public async Task GetResponseAsync_ReturnsAssistantMessageWithJson()
    {
        var client = new FakeChatClient(BuildOptions(["6109"], 12));
        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, "You are a helpful assistant."),
            new(ChatRole.User, "cotton shirt"),
        };

        var response = await client.GetResponseAsync(messages, cancellationToken: TestContext.Current.CancellationToken);

        response.Messages[0].Role.Should().Be(ChatRole.Assistant);
        response.Text.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetResponseAsync_EchosProductNameFromLastUserMessage()
    {
        var client = new FakeChatClient(BuildOptions(["6109"], 12));
        var messages = new List<ChatMessage> { new(ChatRole.User, "cotton shirt") };

        var response = await client.GetResponseAsync(messages, cancellationToken: TestContext.Current.CancellationToken);

        var json = JsonDocument.Parse(response.Text!);
        json.RootElement.GetProperty("productName").GetString()
            .Should().Be("cotton shirt");
    }

    [Fact]
    public async Task GetResponseAsync_ReturnsConfiguredHsnAndTax()
    {
        var client = new FakeChatClient(BuildOptions(["6109", "6205"], 12));
        var messages = new List<ChatMessage> { new(ChatRole.User, "cotton shirt") };

        var response = await client.GetResponseAsync(messages, cancellationToken: TestContext.Current.CancellationToken);

        var json = JsonDocument.Parse(response.Text!);
        var hsn = json.RootElement.GetProperty("hsn").EnumerateArray()
            .Select(e => e.GetString())
            .ToArray();
        var tax = json.RootElement.GetProperty("taxPercentage").GetDecimal();

        hsn.Should().BeEquivalentTo(["6109", "6205"]);
        tax.Should().Be(12m);
    }

    [Fact]
    public async Task GetResponseAsync_TrimsProductName()
    {
        var client = new FakeChatClient(BuildOptions(["0000"], 0));
        var messages = new List<ChatMessage> { new(ChatRole.User, "  cotton shirt  ") };

        var response = await client.GetResponseAsync(messages, cancellationToken: TestContext.Current.CancellationToken);

        var json = JsonDocument.Parse(response.Text!);
        json.RootElement.GetProperty("productName").GetString()
            .Should().Be("cotton shirt");
    }

    [Fact]
    public async Task GetResponseAsync_UsesLastUserMessage_WhenMultipleMessagesPresent()
    {
        var client = new FakeChatClient(BuildOptions(["0000"], 0));
        var messages = new List<ChatMessage>
        {
            new(ChatRole.User, "cotton shirt"),
            new(ChatRole.Assistant, "some response"),
            new(ChatRole.User, "steel rod"),
        };

        var response = await client.GetResponseAsync(messages, cancellationToken: TestContext.Current.CancellationToken);

        var json = JsonDocument.Parse(response.Text!);
        json.RootElement.GetProperty("productName").GetString()
            .Should().Be("steel rod");
    }

    [Fact]
    public async Task GetStreamingResponseAsync_YieldsAssistantContent()
    {
        var client = new FakeChatClient(BuildOptions(["6109"], 12));
        var messages = new List<ChatMessage> { new(ChatRole.User, "cotton shirt") };

        var updates = new List<ChatResponseUpdate>();
        await foreach (var update in client.GetStreamingResponseAsync(messages, cancellationToken: TestContext.Current.CancellationToken))
        {
            updates.Add(update);
        }

        updates.Should().HaveCount(1);
        updates[0].Role.Should().Be(ChatRole.Assistant);
        updates[0].Text.Should().NotBeNullOrEmpty();
    }
}
