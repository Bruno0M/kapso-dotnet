namespace KapsoDotnet;

/// <summary>
/// Base addresses for the Kapso APIs. A single API key authenticates all of them.
/// </summary>
public static class KapsoEndpoints
{
    /// <summary>
    /// WhatsApp API. Mirrors Meta's Graph API surface, so payloads built for Meta work here unchanged.
    /// </summary>
    public static Uri WhatsApp { get; } = new("https://api.kapso.ai/meta/whatsapp/v24.0/");

    /// <summary>
    /// Platform API: connections, conversations, webhooks and workflows.
    /// </summary>
    public static Uri Platform { get; } = new("https://api.kapso.ai/platform/v1/");
}
