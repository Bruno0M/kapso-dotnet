using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KapsoDotnet.Internal;

namespace KapsoDotnet;

/// <summary>
/// Verifies and reads Kapso webhooks. Works on the raw request body, with no web framework involved.
/// </summary>
public static class KapsoWebhook
{
    /// <summary>Header carrying the signature checked by <see cref="IsSignatureValid"/>.</summary>
    public const string SignatureHeader = "X-Webhook-Signature";

    /// <summary>Header carrying the event name.</summary>
    public const string EventHeader = "X-Webhook-Event";

    /// <summary>
    /// Header that stays the same across retries of one delivery. Deduplicate on it, not on the message id.
    /// </summary>
    public const string IdempotencyKeyHeader = "X-Idempotency-Key";

    /// <summary>Name of the event read by <see cref="ReadTextMessages"/>.</summary>
    public const string MessageReceivedEvent = "whatsapp.message.received";

    /// <summary>
    /// Checks the HMAC-SHA256 signature of a webhook in constant time.
    /// </summary>
    /// <param name="rawBody">Request body exactly as received. Re-serialized JSON does not match.</param>
    /// <param name="signature">Value of <see cref="SignatureHeader"/>, or null when it is absent.</param>
    /// <param name="secret">Secret configured on the webhook.</param>
    /// <returns>
    /// True when the signature matches. A missing or malformed signature is false, never an exception.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="secret"/> is null or blank.</exception>
    public static bool IsSignatureValid(ReadOnlySpan<byte> rawBody, string? signature, string secret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);

        if (signature?.Length != HMACSHA256.HashSizeInBytes * 2)
        {
            return false;
        }

        Span<byte> received = stackalloc byte[HMACSHA256.HashSizeInBytes];
        if (Convert.FromHexString(signature, received, out _, out _) != OperationStatus.Done)
        {
            return false;
        }

        Span<byte> expected = stackalloc byte[HMACSHA256.HashSizeInBytes];
        HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), rawBody, expected);

        return CryptographicOperations.FixedTimeEquals(received, expected);
    }

    /// <summary>
    /// Reads the text messages of a <see cref="MessageReceivedEvent"/> webhook, in the order received.
    /// Check the signature and <see cref="EventHeader"/> first: the body does not always name its event.
    /// </summary>
    /// <param name="rawBody">Request body exactly as received.</param>
    /// <returns>
    /// One entry for a single delivery, or several when message buffering is enabled on the webhook.
    /// Messages of other types are skipped, so the list may be empty.
    /// </returns>
    /// <exception cref="JsonException">The body is not valid JSON, or a text message lacks a required field.</exception>
    public static IReadOnlyList<ReceivedTextMessage> ReadTextMessages(ReadOnlySpan<byte> rawBody)
    {
        var webhook = JsonSerializer.Deserialize(rawBody, KapsoJsonContext.Default.WebhookEnvelope);
        if (webhook is null)
        {
            return [];
        }

        var messages = new List<ReceivedTextMessage>();
        foreach (var item in webhook.Data ?? [new WebhookItemEnvelope(webhook.Message, webhook.Conversation)])
        {
            if (item.Message is not { Type: "text" } message)
            {
                continue;
            }

            if (message is not { Id: { } id, Timestamp: { } timestamp, Text.Body: { } body })
            {
                throw new JsonException("A text message in the webhook has no id, timestamp or text.body.");
            }

            messages.Add(new ReceivedTextMessage(
                id,
                (message.From ?? item.Conversation?.PhoneNumber)?.TrimStart('+'),
                message.FromUserId,
                DateTimeOffset.FromUnixTimeSeconds(timestamp),
                body));
        }

        return messages;
    }
}
