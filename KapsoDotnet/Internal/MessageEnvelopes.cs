using System.Text.Json.Serialization;

namespace KapsoDotnet.Internal;

internal sealed record SendMessageRequestEnvelope(
    [property: JsonPropertyName("messaging_product")] string MessagingProduct,
    [property: JsonPropertyName("to")] string To,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("text")] TextEnvelope? Text = null,
    [property: JsonPropertyName("template")] TemplateEnvelope? Template = null,
    [property: JsonPropertyName("interactive")] InteractiveEnvelope? Interactive = null);

internal sealed record TextEnvelope(
    [property: JsonPropertyName("body")] string Body);

internal sealed record InteractiveEnvelope(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("body")] InteractiveBodyEnvelope Body,
    [property: JsonPropertyName("action")] InteractiveActionEnvelope Action);

internal sealed record InteractiveBodyEnvelope(
    [property: JsonPropertyName("text")] string Text);

internal sealed record InteractiveActionEnvelope(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("parameters")] CtaUrlParametersEnvelope Parameters);

internal sealed record CtaUrlParametersEnvelope(
    [property: JsonPropertyName("display_text")] string DisplayText,
    [property: JsonPropertyName("url")] string Url);

internal sealed record TemplateEnvelope(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("language")] TemplateLanguageEnvelope Language,
    [property: JsonPropertyName("components")] IReadOnlyList<TemplateComponentEnvelope>? Components = null);

internal sealed record TemplateLanguageEnvelope(
    [property: JsonPropertyName("code")] string Code);

internal sealed record TemplateComponentEnvelope(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("sub_type")] string? SubType,
    [property: JsonPropertyName("index")] string? Index,
    [property: JsonPropertyName("parameters")] IReadOnlyList<TemplateParameterEnvelope> Parameters);

internal sealed record TemplateParameterEnvelope(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("parameter_name")] string? ParameterName,
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("payload")] string? Payload = null);

internal sealed record SendMessageResponseEnvelope(
    [property: JsonPropertyName("messaging_product")] string? MessagingProduct,
    [property: JsonPropertyName("contacts")] IReadOnlyList<SentContactEnvelope>? Contacts,
    [property: JsonPropertyName("messages")] IReadOnlyList<SentMessageEnvelope>? Messages);

internal sealed record SentContactEnvelope(
    [property: JsonPropertyName("wa_id")] string WaId);

internal sealed record SentMessageEnvelope(
    [property: JsonPropertyName("id")] string Id);
