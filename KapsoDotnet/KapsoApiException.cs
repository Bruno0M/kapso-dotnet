using System.Net;
using System.Text.Json;
using KapsoDotnet.Internal;

namespace KapsoDotnet;

/// <summary>
/// Thrown for any non-success response from the Kapso API. Callers catch this single type
/// instead of <see cref="HttpRequestException"/> plus <see cref="JsonException"/>.
/// </summary>
public sealed class KapsoApiException : Exception
{
    internal KapsoApiException(
        string message,
        HttpStatusCode statusCode,
        KapsoError? error = null,
        string? rawBody = null,
        TimeSpan? retryAfter = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        Error = error;
        RawBody = rawBody;
        RetryAfter = retryAfter;
    }

    /// <summary>HTTP status code of the failed response.</summary>
    public HttpStatusCode StatusCode { get; }

    /// <summary>Parsed error payload, when the body was recognizable JSON.</summary>
    public KapsoError? Error { get; }

    /// <summary>Raw response body, kept verbatim for diagnostics.</summary>
    public string? RawBody { get; }

    /// <summary>
    /// Value of the <c>Retry-After</c> header, when present. Acting on it is the
    /// caller's job: this client deliberately ships no retry policy.
    /// </summary>
    public TimeSpan? RetryAfter { get; }

    internal static async Task<KapsoApiException> FromResponseAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var rawBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var error = TryParse(rawBody);
        var retryAfter = ReadRetryAfter(response);

        var message = error is null
            ? $"Kapso request failed with status {(int)response.StatusCode} ({response.StatusCode})."
            : $"Kapso request failed with status {(int)response.StatusCode} ({response.StatusCode}): {error.Message}";

        return new KapsoApiException(message, response.StatusCode, error, rawBody, retryAfter);
    }

    // The WhatsApp API uses two shapes: Meta's, with details nested under `error`, and Kapso's own,
    // with a flat `error` string and a string `code`. The Platform API only uses the flat one.
    private static KapsoError? TryParse(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            var meta = JsonSerializer.Deserialize(body, KapsoJsonContext.Default.MetaErrorEnvelope);
            if (meta?.Error is { } metaError && !string.IsNullOrWhiteSpace(metaError.Message))
            {
                return new KapsoError(
                    metaError.Message,
                    metaError.Type,
                    metaError.Code,
                    metaError.ErrorSubcode,
                    metaError.FbtraceId);
            }
        }
        catch (JsonException)
        {
            // Not the Meta shape — fall through.
        }

        try
        {
            var platform = JsonSerializer.Deserialize(body, KapsoJsonContext.Default.PlatformErrorEnvelope);
            var text = platform?.Error ?? platform?.Message;
            if (!string.IsNullOrWhiteSpace(text))
            {
                return new KapsoError(
                    text,
                    ErrorCode: platform?.Code is { ValueKind: JsonValueKind.String } code ? code.GetString() : null);
            }
        }
        catch (JsonException)
        {
            // Not JSON at all (HTML error page, proxy response).
        }

        return null;
    }

    private static TimeSpan? ReadRetryAfter(HttpResponseMessage response)
    {
        var retryAfter = response.Headers.RetryAfter;

        if (retryAfter?.Delta is { } delta)
        {
            return delta;
        }

        if (retryAfter?.Date is { } date)
        {
            var remaining = date - DateTimeOffset.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        return null;
    }
}
