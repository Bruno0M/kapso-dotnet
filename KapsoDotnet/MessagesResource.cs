using KapsoDotnet.Internal;

namespace KapsoDotnet;

/// <summary>
/// Sends WhatsApp messages, reached through <see cref="KapsoClient.Messages"/>.
/// </summary>
public sealed class MessagesResource
{
    private const string MessagingProduct = "whatsapp";
    private const string TextMessageType = "text";
    private const string TemplateMessageType = "template";
    private const string InteractiveMessageType = "interactive";
    private const string CtaUrlInteractiveType = "cta_url";
    private const string BodyComponentType = "body";
    private const string ButtonComponentType = "button";
    private const string ButtonUrlSubType = "url";
    private const string QuickReplySubType = "quick_reply";
    private const string PayloadParameterType = "payload";
    private const string ButtonIndex = "0";
    private const string TextParameterType = "text";

    private readonly KapsoClient _client;

    internal MessagesResource(KapsoClient client)
    {
        _client = client;
    }

    /// <summary>
    /// Sends a free-text message. Only accepted inside a 24-hour customer service window opened by
    /// the recipient — outside it, use <see cref="SendTemplateAsync"/> to start a new conversation.
    /// </summary>
    /// <param name="phoneNumberId">Id of the sending phone number.</param>
    /// <param name="to">Recipient, in the format the Cloud API expects.</param>
    /// <param name="text">Message body.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The send result, carrying the accepted message id and resolved contact.</returns>
    /// <exception cref="KapsoApiException">The API rejected the send.</exception>
    public Task<SendMessageResult> SendTextAsync(
        string phoneNumberId,
        string to,
        string text,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumberId);
        ArgumentException.ThrowIfNullOrWhiteSpace(to);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        return SendAsync(
            phoneNumberId,
            new SendMessageRequestEnvelope(MessagingProduct, to, TextMessageType, Text: new TextEnvelope(text)),
            cancellationToken);
    }

    /// <summary>
    /// Sends an interactive message with a call-to-action URL button. Like
    /// <see cref="SendTextAsync"/>, only accepted inside a 24-hour customer service window.
    /// </summary>
    /// <param name="phoneNumberId">Id of the sending phone number.</param>
    /// <param name="to">Recipient, in the format the Cloud API expects.</param>
    /// <param name="message">Body, button label and URL.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The send result, carrying the accepted message id and resolved contact.</returns>
    /// <exception cref="KapsoApiException">The API rejected the send.</exception>
    public Task<SendMessageResult> SendCtaUrlAsync(
        string phoneNumberId,
        string to,
        WhatsAppCtaUrlMessage message,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumberId);
        ArgumentException.ThrowIfNullOrWhiteSpace(to);
        ArgumentNullException.ThrowIfNull(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(message.Body);
        ArgumentException.ThrowIfNullOrWhiteSpace(message.ButtonText);
        ArgumentException.ThrowIfNullOrWhiteSpace(message.Url);

        var interactive = new InteractiveEnvelope(
            CtaUrlInteractiveType,
            new InteractiveBodyEnvelope(message.Body),
            new InteractiveActionEnvelope(CtaUrlInteractiveType, new CtaUrlParametersEnvelope(message.ButtonText, message.Url)));

        return SendAsync(
            phoneNumberId,
            new SendMessageRequestEnvelope(MessagingProduct, to, InteractiveMessageType, Interactive: interactive),
            cancellationToken);
    }

    /// <summary>
    /// Sends a template message. Works outside a 24-hour customer service window, and is what opens
    /// one.
    /// </summary>
    /// <param name="phoneNumberId">Id of the sending phone number.</param>
    /// <param name="to">Recipient, in the format the Cloud API expects.</param>
    /// <param name="template">The template to send, built by the caller.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The send result, carrying the accepted message id and resolved contact.</returns>
    /// <exception cref="KapsoApiException">The API rejected the send.</exception>
    public Task<SendMessageResult> SendTemplateAsync(
        string phoneNumberId,
        string to,
        WhatsAppTemplate template,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumberId);
        ArgumentException.ThrowIfNullOrWhiteSpace(to);
        ArgumentNullException.ThrowIfNull(template);

        if (template.ButtonUrlParameter is not null && template.QuickReplyPayload is not null)
        {
            throw new ArgumentException("A template can't carry both a URL button and a quick reply at index 0.", nameof(template));
        }

        if (template.Parameters is { Count: > 0 } && template.PositionalParameters is { Count: > 0 })
        {
            throw new ArgumentException("A template's body takes either named or positional parameters, not both.", nameof(template));
        }

        return SendAsync(
            phoneNumberId,
            new SendMessageRequestEnvelope(MessagingProduct, to, TemplateMessageType, Template: BuildTemplateEnvelope(template)),
            cancellationToken);
    }

    private async Task<SendMessageResult> SendAsync(
        string phoneNumberId,
        SendMessageRequestEnvelope request,
        CancellationToken cancellationToken)
    {
        var response = await _client.SendAsync(
            HttpMethod.Post,
            $"{phoneNumberId}/messages",
            request,
            KapsoJsonContext.Default.SendMessageRequestEnvelope,
            KapsoJsonContext.Default.SendMessageResponseEnvelope,
            cancellationToken).ConfigureAwait(false);

        return new SendMessageResult(
            response.Messages?.Select(static m => new SentMessage(m.Id)).ToArray() ?? [],
            response.Contacts?.Select(static c => new SentContact(c.WaId)).ToArray() ?? []);
    }

    private static TemplateEnvelope BuildTemplateEnvelope(WhatsAppTemplate template)
    {
        List<TemplateComponentEnvelope>? components = null;

        if (template.Parameters is { Count: > 0 } parameters)
        {
            components ??= [];
            components.Add(new TemplateComponentEnvelope(
                BodyComponentType,
                SubType: null,
                Index: null,
                Parameters: parameters
                    .Select(static p => new TemplateParameterEnvelope(TextParameterType, p.Name, p.Text))
                    .ToArray()));
        }

        if (template.PositionalParameters is { Count: > 0 } positionalParameters)
        {
            components ??= [];
            components.Add(new TemplateComponentEnvelope(
                BodyComponentType,
                SubType: null,
                Index: null,
                Parameters: positionalParameters
                    .Select(static text => new TemplateParameterEnvelope(TextParameterType, ParameterName: null, text))
                    .ToArray()));
        }

        if (template.ButtonUrlParameter is { } buttonParameter)
        {
            components ??= [];
            components.Add(new TemplateComponentEnvelope(
                ButtonComponentType,
                SubType: ButtonUrlSubType,
                Index: ButtonIndex,
                // Positional, not named: Meta rejects the whole message with a parameter error
                // if a button parameter carries parameter_name.
                Parameters: [new TemplateParameterEnvelope(TextParameterType, ParameterName: null, Text: buttonParameter)]));
        }

        if (template.QuickReplyPayload is { } payload)
        {
            components ??= [];
            components.Add(new TemplateComponentEnvelope(
                ButtonComponentType,
                SubType: QuickReplySubType,
                Index: ButtonIndex,
                Parameters: [new TemplateParameterEnvelope(PayloadParameterType, ParameterName: null, Text: null, Payload: payload)]));
        }

        return new TemplateEnvelope(template.Name, new TemplateLanguageEnvelope(template.LanguageCode), components);
    }
}
