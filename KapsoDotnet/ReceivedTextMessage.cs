namespace KapsoDotnet;

/// <summary>
/// A text message received from a contact, read by <see cref="KapsoWebhook.ReadTextMessages"/>.
/// </summary>
/// <param name="Id">The message id (<c>wamid</c>).</param>
/// <param name="From">
/// Sender's phone number, digits only. Null when WhatsApp hides the number; identify the sender by
/// <paramref name="FromUserId"/> then.
/// </param>
/// <param name="FromUserId">
/// Sender's business-scoped user id. Not a phone number: it is not accepted as the <c>to</c> of a send.
/// </param>
/// <param name="Timestamp">When the message was sent.</param>
/// <param name="Body">The text.</param>
public sealed record ReceivedTextMessage(
    string Id,
    string? From,
    string? FromUserId,
    DateTimeOffset Timestamp,
    string Body);
