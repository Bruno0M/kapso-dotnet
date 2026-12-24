namespace KapsoDotnet;

/// <summary>
/// Result of a message accepted by the Kapso API.
/// </summary>
/// <param name="Messages">Every message accepted by this call. Usually has exactly one entry.</param>
/// <param name="Contacts">Every contact the recipient resolved to. Usually has exactly one entry.</param>
public sealed record SendMessageResult(
    IReadOnlyList<SentMessage> Messages,
    IReadOnlyList<SentContact> Contacts)
{
    /// <summary>
    /// Id (<c>wamid</c>) of the first accepted message, for correlating a later status webhook back
    /// to this send. Null if the response carried no messages.
    /// </summary>
    public string? MessageId => Messages.Count > 0 ? Messages[0].Id : null;

    /// <summary>
    /// WhatsApp id the recipient resolved to. Null if the response carried no contacts.
    /// </summary>
    public string? WaId => Contacts.Count > 0 ? Contacts[0].WaId : null;
}

/// <summary>An accepted message, identified by its <c>wamid</c>.</summary>
/// <param name="Id">The message id.</param>
public sealed record SentMessage(string Id);

/// <summary>A contact the Cloud API resolved the recipient to.</summary>
/// <param name="WaId">WhatsApp id of the contact.</param>
public sealed record SentContact(string WaId);
