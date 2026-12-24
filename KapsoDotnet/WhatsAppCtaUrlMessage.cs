namespace KapsoDotnet;

/// <summary>
/// An interactive message with a body and a single call-to-action URL button. Free-form like
/// text: only accepted inside a 24-hour customer service window opened by the recipient.
/// </summary>
/// <param name="Body">Message body, up to 1024 characters.</param>
/// <param name="ButtonText">Button label, up to 20 characters.</param>
/// <param name="Url">Full URL the button opens.</param>
public sealed record WhatsAppCtaUrlMessage(string Body, string ButtonText, string Url);
