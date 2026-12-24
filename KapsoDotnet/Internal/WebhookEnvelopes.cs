using System.Text.Json.Serialization;

namespace KapsoDotnet.Internal;

// A single delivery carries the message at the root; a batch carries the same items under `data`.
internal sealed record WebhookEnvelope(
    [property: JsonPropertyName("message")] WebhookMessageEnvelope? Message,
    [property: JsonPropertyName("conversation")] WebhookConversationEnvelope? Conversation,
    [property: JsonPropertyName("data")] IReadOnlyList<WebhookItemEnvelope>? Data);

internal sealed record WebhookItemEnvelope(
    [property: JsonPropertyName("message")] WebhookMessageEnvelope? Message,
    [property: JsonPropertyName("conversation")] WebhookConversationEnvelope? Conversation);

internal sealed record WebhookMessageEnvelope(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("from")] string? From,
    [property: JsonPropertyName("from_user_id")] string? FromUserId,
    [property: JsonPropertyName("timestamp")]
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long? Timestamp,
    [property: JsonPropertyName("text")] WebhookTextEnvelope? Text);

internal sealed record WebhookTextEnvelope(
    [property: JsonPropertyName("body")] string? Body);

internal sealed record WebhookConversationEnvelope(
    [property: JsonPropertyName("phone_number")] string? PhoneNumber);
