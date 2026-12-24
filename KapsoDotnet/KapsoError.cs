namespace KapsoDotnet;

/// <summary>
/// Error details parsed from a failed Kapso response.
/// </summary>
/// <param name="Message">Human-readable description returned by the API.</param>
/// <param name="Type">Meta error type, e.g. <c>OAuthException</c>. Null outside the WhatsApp API.</param>
/// <param name="Code">Meta error code. Null outside the WhatsApp API.</param>
/// <param name="Subcode">Meta error subcode, when present.</param>
/// <param name="TraceId">Meta <c>fbtrace_id</c>, worth quoting in support tickets.</param>
/// <param name="ErrorCode">
/// Kapso's own string code, e.g. <c>outbound_in_flight</c> or <c>insufficient_credits</c>. Match on
/// this rather than on <paramref name="Message"/>. Null on errors in Meta's shape.
/// </param>
public sealed record KapsoError(
    string Message,
    string? Type = null,
    int? Code = null,
    int? Subcode = null,
    string? TraceId = null,
    string? ErrorCode = null);
