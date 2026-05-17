using System.Runtime.CompilerServices;
using Azure.AI.Extensions.OpenAI;
using Microsoft.Extensions.AI;
using OpenAI.Responses;

#pragma warning disable OPENAI001

namespace Sankra.HsnFinder.Api.Services;

internal sealed class FoundryAgentChatClient(ProjectResponsesClient client) : IChatClient
{
    public ChatClientMetadata Metadata { get; } = new("AzureAIFoundryAgent", null, null);

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var msgList = messages.ToList();
        var systemText = msgList.FirstOrDefault(m => m.Role == ChatRole.System)?.Text;
        var userText = msgList.Where(m => m.Role == ChatRole.User).LastOrDefault()?.Text
            ?? string.Empty;

        ResponseItem userItem = ResponseItem.CreateUserMessageItem(userText);

        var result = await client.CreateResponseAsync(
            [userItem],
            systemText,
            cancellationToken: cancellationToken);

        return new ChatResponse(new ChatMessage(ChatRole.Assistant, result.Value.GetOutputText()));
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken);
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
