namespace KapsoDotnet;

/// <summary>
/// Configuration for a <see cref="KapsoClient"/>.
/// </summary>
public sealed class KapsoClientOptions
{
    /// <summary>
    /// Kapso API key, sent as the <c>X-API-Key</c> header. Required.
    /// </summary>
    public required string ApiKey { get; set; }

    /// <summary>
    /// Base address every relative request path is resolved against.
    /// Defaults to <see cref="KapsoEndpoints.WhatsApp"/>.
    /// </summary>
    public Uri BaseAddress { get; set; } = KapsoEndpoints.WhatsApp;

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            throw new InvalidOperationException($"{nameof(KapsoClientOptions)}.{nameof(ApiKey)} is required.");
        }

        if (!BaseAddress.IsAbsoluteUri)
        {
            throw new InvalidOperationException($"{nameof(KapsoClientOptions)}.{nameof(BaseAddress)} must be an absolute URI.");
        }
    }
}
