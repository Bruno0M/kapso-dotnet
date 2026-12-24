using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace KapsoDotnet;

/// <summary>
/// Transport for the Kapso API: resolves paths against the configured base address, attaches the
/// API key, and turns non-success responses into <see cref="KapsoApiException"/>.
/// </summary>
/// <remarks>
/// Resource methods are layered on top of this type. The <c>SendAsync</c> overloads are public on
/// purpose: while endpoint coverage is partial, they are the escape hatch for anything the SDK
/// does not model yet.
/// </remarks>
public sealed class KapsoClient : IDisposable
{
    private const string ApiKeyHeader = "X-API-Key";

    private readonly HttpClient _httpClient;
    private readonly KapsoClientOptions _options;
    private readonly bool _ownsHttpClient;

    /// <summary>
    /// Sends WhatsApp messages. See <see cref="MessagesResource"/>.
    /// </summary>
    public MessagesResource Messages { get; }

    /// <summary>
    /// Creates a client that owns its <see cref="HttpClient"/>. Prefer the
    /// <see cref="KapsoClient(HttpClient, KapsoClientOptions)"/> overload in hosted applications so
    /// the connection pool is managed by <c>IHttpClientFactory</c>.
    /// </summary>
    /// <param name="options">Client configuration.</param>
    public KapsoClient(KapsoClientOptions options)
        : this(new HttpClient(), options, ownsHttpClient: true)
    {
    }

    /// <summary>
    /// Creates a client over a caller-supplied <see cref="HttpClient"/>.
    /// </summary>
    /// <param name="httpClient">Transport. Its lifetime stays with the caller.</param>
    /// <param name="options">Client configuration.</param>
    public KapsoClient(HttpClient httpClient, KapsoClientOptions options)
        : this(httpClient, options, ownsHttpClient: false)
    {
    }

    private KapsoClient(HttpClient httpClient, KapsoClientOptions options, bool ownsHttpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        _httpClient = httpClient;
        _options = options;
        _ownsHttpClient = ownsHttpClient;
        Messages = new MessagesResource(this);
    }

    /// <summary>
    /// Sends a request with no body and deserializes the response.
    /// </summary>
    /// <typeparam name="TResponse">Response payload type.</typeparam>
    /// <param name="method">HTTP method.</param>
    /// <param name="path">Path relative to the configured base address.</param>
    /// <param name="responseTypeInfo">Source-generated metadata for <typeparamref name="TResponse"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The deserialized response payload.</returns>
    /// <exception cref="KapsoApiException">The API returned a non-success status, or an empty body.</exception>
    public Task<TResponse> SendAsync<TResponse>(
        HttpMethod method,
        string path,
        JsonTypeInfo<TResponse> responseTypeInfo,
        CancellationToken cancellationToken = default)
        => SendCoreAsync(method, path, content: null, responseTypeInfo, cancellationToken);

    /// <summary>
    /// Sends a request with a JSON body and deserializes the response.
    /// </summary>
    /// <typeparam name="TRequest">Request payload type.</typeparam>
    /// <typeparam name="TResponse">Response payload type.</typeparam>
    /// <param name="method">HTTP method.</param>
    /// <param name="path">Path relative to the configured base address.</param>
    /// <param name="body">Request payload, serialized as JSON.</param>
    /// <param name="requestTypeInfo">Source-generated metadata for <typeparamref name="TRequest"/>.</param>
    /// <param name="responseTypeInfo">Source-generated metadata for <typeparamref name="TResponse"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The deserialized response payload.</returns>
    /// <exception cref="KapsoApiException">The API returned a non-success status, or an empty body.</exception>
    public Task<TResponse> SendAsync<TRequest, TResponse>(
        HttpMethod method,
        string path,
        TRequest body,
        JsonTypeInfo<TRequest> requestTypeInfo,
        JsonTypeInfo<TResponse> responseTypeInfo,
        CancellationToken cancellationToken = default)
        => SendCoreAsync(
            method,
            path,
            JsonContent.Create(body, requestTypeInfo),
            responseTypeInfo,
            cancellationToken);

    /// <summary>
    /// Sends a request and discards the response body. For endpoints whose only meaningful
    /// output is the status code.
    /// </summary>
    /// <param name="method">HTTP method.</param>
    /// <param name="path">Path relative to the configured base address.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="KapsoApiException">The API returned a non-success status.</exception>
    public async Task SendAsync(
        HttpMethod method,
        string path,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendRawAsync(method, path, content: null, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    private async Task<TResponse> SendCoreAsync<TResponse>(
        HttpMethod method,
        string path,
        HttpContent? content,
        JsonTypeInfo<TResponse> responseTypeInfo,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(responseTypeInfo);

        using var response = await SendRawAsync(method, path, content, cancellationToken)
            .ConfigureAwait(false);

        TResponse? payload;
        try
        {
            payload = await response.Content
                .ReadFromJsonAsync(responseTypeInfo, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (JsonException exception)
        {
            var rawBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            throw new KapsoApiException(
                $"Kapso returned status {(int)response.StatusCode} with a body that is not valid {typeof(TResponse).Name} JSON.",
                response.StatusCode,
                rawBody: rawBody,
                innerException: exception);
        }

        return payload ?? throw new KapsoApiException(
            $"Kapso returned status {(int)response.StatusCode} with an empty body where {typeof(TResponse).Name} was expected.",
            response.StatusCode);
    }

    private async Task<HttpResponseMessage> SendRawAsync(
        HttpMethod method,
        string path,
        HttpContent? content,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        using var request = new HttpRequestMessage(method, BuildUri(path))
        {
            Content = content,
        };

        // Auth and base address travel on the request, never on the HttpClient: the instance may be
        // shared and pre-configured by IHttpClientFactory, and mutating it would leak across callers.
        request.Headers.TryAddWithoutValidation(ApiKeyHeader, _options.ApiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            try
            {
                throw await KapsoApiException.FromResponseAsync(response, cancellationToken)
                    .ConfigureAwait(false);
            }
            finally
            {
                response.Dispose();
            }
        }

        return response;
    }

    private Uri BuildUri(string path)
    {
        // Without a trailing slash, Uri resolution drops the last segment of the base ("v1").
        var baseAddress = _options.BaseAddress.AbsoluteUri.TrimEnd('/') + "/";
        return new Uri(new Uri(baseAddress), path.TrimStart('/'));
    }
}
