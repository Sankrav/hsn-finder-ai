using System.ClientModel;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Azure;
using ErrorOr;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using Sankra.HsnFinder.Api.Models;
using Sankra.HsnFinder.Api.Options;

namespace Sankra.HsnFinder.Api.Services;

internal sealed class HsnClassificationService : IHsnClassificationService
{
    private const int MaxAttempts = 2;
    private static readonly Action<ILogger, Exception?> InvalidProductNameLog =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(1000, nameof(InvalidProductNameLog)),
            "HSN classification rejected invalid product name.");

    private static readonly Action<ILogger, Exception?> ProviderTimeoutLog =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(1001, nameof(ProviderTimeoutLog)),
            "HSN classification provider timed out.");

    private static readonly Action<ILogger, Exception?> ClassificationCancelledLog =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(1002, nameof(ClassificationCancelledLog)),
            "HSN classification was cancelled.");

    private static readonly Action<ILogger, Exception?> TransientRetryLog =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(1003, nameof(TransientRetryLog)),
            "HSN classification provider transient failure; retrying once.");

    private static readonly Action<ILogger, Exception?> TransientExhaustedLog =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(1004, nameof(TransientExhaustedLog)),
            "HSN classification provider transient failure after retry.");

    private static readonly Action<ILogger, Exception?> ProviderFailureLog =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(1010, nameof(ProviderFailureLog)),
            "HSN classification provider request failed.");

    private static readonly Action<ILogger, Exception?> MalformedJsonLog =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(1005, nameof(MalformedJsonLog)),
            "HSN classification provider returned malformed JSON.");

    private static readonly Action<ILogger, Exception?> IncompleteResponseLog =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(1006, nameof(IncompleteResponseLog)),
            "HSN classification provider response was incomplete.");

    private static readonly Action<ILogger, Exception?> ProductMismatchLog =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(1007, nameof(ProductMismatchLog)),
            "HSN classification provider response product mismatch.");

    private static readonly Action<ILogger, Exception?> InvalidHsnLog =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(1008, nameof(InvalidHsnLog)),
            "HSN classification provider response contained invalid HSN values.");

    private static readonly Action<ILogger, Exception?> InvalidGstSlabLog =
        LoggerMessage.Define(
            LogLevel.Warning,
            new EventId(1009, nameof(InvalidGstSlabLog)),
            "HSN classification provider response contained invalid GST slab.");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false,
    };

    private static readonly HashSet<decimal> SupportedGstSlabs =
    [
        0m,
        0.25m,
        3m,
        5m,
        12m,
        18m,
        28m,
    ];

    private readonly IChatClient _chatClient;
    private readonly AiProviderOptions _options;
    private readonly ILogger<HsnClassificationService> _logger;

    public HsnClassificationService(
        IChatClient chatClient,
        IOptions<AiProviderOptions> options,
        ILogger<HsnClassificationService> logger)
    {
        _chatClient = chatClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<ErrorOr<HsnClassificationResponse>> ClassifyAsync(
        HsnClassificationRequest request,
        CancellationToken cancellationToken)
    {
        var productName = request.ProductName?.Trim();
        if (string.IsNullOrWhiteSpace(productName) || productName.Length is < 2 or > 200)
        {
            InvalidProductNameLog(_logger, null);
            return Error.Validation(
                code: "HsnClassification.InvalidProductName",
                description: "Product name must be between 2 and 200 characters.");
        }

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                var responseText = await GetProviderResponseAsync(
                    productName,
                    cancellationToken);

                return ParseAndValidate(responseText, productName);
            }
            catch (TimeoutException)
            {
                ProviderTimeoutLog(_logger, null);
                return Error.Failure(
                    code: "HsnClassification.ProviderTimeout",
                    description: "The AI provider timed out.");
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                ClassificationCancelledLog(_logger, null);
                return Error.Failure(
                    code: "HsnClassification.Cancelled",
                    description: "The classification request was cancelled.");
            }
            catch (Exception ex) when (IsTransientProviderFailure(ex) && attempt < MaxAttempts)
            {
                TransientRetryLog(_logger, null);
            }
            catch (Exception ex) when (IsTransientProviderFailure(ex))
            {
                TransientExhaustedLog(_logger, null);
                return Error.Failure(
                    code: "HsnClassification.ProviderUnavailable",
                    description: "The AI provider failed after a retry.");
            }
            catch (Exception ex) when (IsProviderFailure(ex))
            {
                ProviderFailureLog(_logger, ex);
                return Error.Failure(
                    code: "HsnClassification.ProviderUnavailable",
                    description: "The AI provider request failed.");
            }
        }

        return Error.Failure(
            code: "HsnClassification.ProviderUnavailable",
            description: "The AI provider failed after a retry.");
    }

    private async Task<string> GetProviderResponseAsync(
        string productName,
        CancellationToken cancellationToken)
    {
        var messages = BuildMessages(productName);
        var timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
        var response = await _chatClient
            .GetResponseAsync(messages, cancellationToken: cancellationToken)
            .WaitAsync(timeout, cancellationToken);

        return response.Text ?? string.Empty;
    }

    private List<ChatMessage> BuildMessages(string productName) =>
    [
        new(
            ChatRole.System,
            $$"""
            {{_options.SystemPrompt.Trim()}}

            Classify this product for Indian GST HSN.

            Product name: "{{productName}}"

            Return only JSON with this exact shape:
            {
              "productName": "{{productName}}",
              "hsn": ["0000"],
              "taxPercentage": 0
            }
            """),
        new(ChatRole.User, productName),
    ];

    private ErrorOr<HsnClassificationResponse> ParseAndValidate(
        string responseText,
        string requestProductName)
    {
        ProviderResponse? providerResponse;
        try
        {
            providerResponse = JsonSerializer.Deserialize<ProviderResponse>(
                responseText,
                JsonOptions);
        }
        catch (JsonException)
        {
            MalformedJsonLog(_logger, null);
            return InvalidProviderResponse();
        }

        if (providerResponse is null
            || string.IsNullOrWhiteSpace(providerResponse.ProductName)
            || providerResponse.Hsn is null
            || providerResponse.TaxPercentage is null)
        {
            IncompleteResponseLog(_logger, null);
            return InvalidProviderResponse();
        }

        if (!string.Equals(
                providerResponse.ProductName.Trim(),
                requestProductName,
                StringComparison.OrdinalIgnoreCase))
        {
            ProductMismatchLog(_logger, null);
            return InvalidProviderResponse();
        }

        var normalizedHsn = NormalizeHsn(providerResponse.Hsn);
        if (normalizedHsn is null)
        {
            InvalidHsnLog(_logger, null);
            return InvalidProviderResponse();
        }

        if (!SupportedGstSlabs.Contains(providerResponse.TaxPercentage.Value))
        {
            InvalidGstSlabLog(_logger, null);
            return InvalidProviderResponse();
        }

        return new HsnClassificationResponse(
            requestProductName,
            normalizedHsn,
            providerResponse.TaxPercentage.Value);
    }

    private static string[]? NormalizeHsn(string?[] hsnValues)
    {
        if (hsnValues.Length == 0)
            return null;

        var values = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var value in hsnValues)
        {
            var normalized = value?.Trim();
            if (string.IsNullOrEmpty(normalized)
                || normalized.Any(static c => !char.IsDigit(c))
                || normalized.Length is not (4 or 6 or 8))
            {
                return null;
            }

            if (seen.Add(normalized))
                values.Add(normalized);
        }

        return values.Count == 0 ? null : [.. values];
    }

    private static bool IsTransientProviderFailure(Exception exception)
        => exception switch
        {
            HttpRequestException { StatusCode: HttpStatusCode.TooManyRequests
                or HttpStatusCode.InternalServerError
                or HttpStatusCode.BadGateway
                or HttpStatusCode.ServiceUnavailable
                or HttpStatusCode.GatewayTimeout } => true,
            HttpRequestException { StatusCode: null } => true,
            RequestFailedException { Status: 429 or 500 or 502 or 503 or 504 } => true,
            ClientResultException { Status: 429 or 500 or 502 or 503 or 504 } => true,
            _ => false,
        };

    private static bool IsProviderFailure(Exception exception)
        => exception is HttpRequestException
            or RequestFailedException
            or ClientResultException;

    private static Error InvalidProviderResponse()
        => Error.Failure(
            code: "HsnClassification.InvalidProviderResponse",
            description: "The AI provider response was invalid.");

    private sealed class ProviderResponse
    {
        [JsonPropertyName("productName")]
        public string? ProductName { get; set; }

        [JsonPropertyName("hsn")]
        public string[]? Hsn { get; set; }

        [JsonPropertyName("taxPercentage")]
        public decimal? TaxPercentage { get; set; }
    }
}
