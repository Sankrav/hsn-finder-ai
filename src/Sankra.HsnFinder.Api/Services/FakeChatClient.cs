using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Sankra.HsnFinder.Api.Options;

namespace Sankra.HsnFinder.Api.Services;

internal sealed class FakeChatClient : IChatClient
{
    private readonly AiProviderOptions _options;

    public FakeChatClient(AiProviderOptions options)
    {
        _options = options;
    }

    public ChatClientMetadata Metadata { get; } = new("Fake", null, null);

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> chatMessages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var messageList = chatMessages.ToList();
        var productName = ExtractProductName(messageList);
        var json = BuildFakeJson(productName);
        var response = new ChatResponse(new ChatMessage(ChatRole.Assistant, json));
        return Task.FromResult(response);
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> chatMessages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var completion = await GetResponseAsync(chatMessages, options, cancellationToken);
        var text = completion.Text ?? string.Empty;
        yield return new ChatResponseUpdate
        {
            Role = ChatRole.Assistant,
            Contents = [new TextContent(text)],
        };
    }

    public object? GetService(Type serviceType, object? serviceKey = null)
        => serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose() { }

    private static string ExtractProductName(List<ChatMessage> messages)
    {
        for (var i = messages.Count - 1; i >= 0; i--)
        {
            if (messages[i].Role == ChatRole.User)
                return messages[i].Text?.Trim() ?? string.Empty;
        }

        return messages.Count > 0
            ? messages[^1].Text?.Trim() ?? string.Empty
            : string.Empty;
    }

    private string BuildFakeJson(string productName)
    {
        var fakeResponse = _options.FakeResponse!;
        return JsonSerializer.Serialize(new
        {
            productName,
            hsn = fakeResponse.Hsn,
            taxPercentage = fakeResponse.TaxPercentage!.Value,
        });
    }
}

