using System.Text.Json.Serialization;

namespace KapsoDotnet.Tests;

internal sealed record SendMessageRequest(
    [property: JsonPropertyName("messaging_product")] string MessagingProduct,
    [property: JsonPropertyName("to")] string To);

internal sealed record SendMessageResult(
    [property: JsonPropertyName("messages")] IReadOnlyList<SentMessage> Messages);

internal sealed record SentMessage([property: JsonPropertyName("id")] string Id);

[JsonSerializable(typeof(SendMessageRequest))]
[JsonSerializable(typeof(SendMessageResult))]
[JsonSerializable(typeof(KapsoResponse<SentMessage[]>))]
internal sealed partial class TestJsonContext : JsonSerializerContext;
