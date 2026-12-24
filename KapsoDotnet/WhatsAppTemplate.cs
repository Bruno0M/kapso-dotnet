namespace KapsoDotnet;

/// <summary>
/// A WhatsApp template to send outside the 24-hour customer service window. Immutable and built
/// entirely by the caller — the SDK only translates it into the Cloud API wire format.
/// </summary>
/// <param name="Name">Template name, exactly as approved by Meta.</param>
/// <param name="LanguageCode">Template language code (e.g. <c>pt_BR</c>). Required; there is no default.</param>
/// <param name="Parameters">
/// Named parameters for the template's body component. Omit or leave empty for a template with no
/// variables — no empty component is sent in that case.
/// </param>
/// <param name="ButtonUrlParameter">
/// Value substituted into the template's dynamic URL button, at index 0 — the only button shape
/// this SDK supports today (one button, one text parameter). Meta's dynamic URL button only
/// accepts a variable in the URL suffix (the rest of the URL is fixed at template approval time),
/// so this is a short opaque value, never a full URL. Omit for a template with no button — no
/// button component is sent in that case.
/// </param>
/// <param name="QuickReplyPayload">
/// Payload of the template's quick reply button at index 0. It comes back in the inbound webhook
/// when the recipient taps the button, so it identifies what was tapped. Omit for a template
/// without a quick reply button. Can't be combined with <paramref name="ButtonUrlParameter"/>:
/// both target index 0.
/// </param>
public sealed record WhatsAppTemplate(
    string Name,
    string LanguageCode,
    IReadOnlyList<TemplateParameter>? Parameters = null,
    string? ButtonUrlParameter = null,
    string? QuickReplyPayload = null)
{
    /// <summary>
    /// Values for a body with numbered variables (<c>{{1}}</c>, <c>{{2}}</c>), in order. This is the
    /// format of Meta's authentication templates. Can't be combined with <see cref="Parameters"/>.
    /// </summary>
    public IReadOnlyList<string>? PositionalParameters { get; init; }
}

/// <summary>
/// A single named parameter substituted into a template's body component.
/// </summary>
/// <param name="Name">
/// The template variable name, matching <c>parameter_name</c> in Meta's named-parameter format.
/// </param>
/// <param name="Text">The value substituted for the variable.</param>
public sealed record TemplateParameter(string Name, string Text);
