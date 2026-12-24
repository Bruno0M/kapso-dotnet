using System.Text.Json.Serialization;

namespace KapsoDotnet.Internal;

// Optional fields (Text/Template on the request, absent components) must vanish from the JSON
// rather than serialize as null — Meta rejects some components on an explicit null.
[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(MetaErrorEnvelope))]
[JsonSerializable(typeof(PlatformErrorEnvelope))]
[JsonSerializable(typeof(SendMessageRequestEnvelope))]
[JsonSerializable(typeof(SendMessageResponseEnvelope))]
[JsonSerializable(typeof(WebhookEnvelope))]
internal sealed partial class KapsoJsonContext : JsonSerializerContext;
