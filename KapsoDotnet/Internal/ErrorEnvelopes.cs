using System.Text.Json;
using System.Text.Json.Serialization;

namespace KapsoDotnet.Internal;

internal sealed record MetaErrorEnvelope(
    [property: JsonPropertyName("error")] MetaErrorBody? Error);

internal sealed record MetaErrorBody(
    [property: JsonPropertyName("message")] string? Message,
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("code")] int? Code,
    [property: JsonPropertyName("error_subcode")] int? ErrorSubcode,
    [property: JsonPropertyName("fbtrace_id")] string? FbtraceId);

internal sealed record PlatformErrorEnvelope(
    [property: JsonPropertyName("error")] string? Error,
    [property: JsonPropertyName("message")] string? Message,
    // Untyped so that a non-string code can't fail the parse and lose the message.
    [property: JsonPropertyName("code")] JsonElement? Code);
