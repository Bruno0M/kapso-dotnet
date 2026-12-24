using System.Net;

namespace KapsoDotnet.Tests;

internal sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public HttpRequestMessage? LastRequest { get; private set; }

    /// <summary>
    /// The request content, captured synchronously while the request is still alive — the caller
    /// disposes <see cref="HttpRequestMessage"/> (and its <see cref="HttpContent"/>) right after
    /// awaiting the send, so reading it off <see cref="LastRequest"/> afterwards throws.
    /// </summary>
    public string? LastRequestBody { get; private set; }

    public static StubHandler Json(HttpStatusCode status, string body) => new(_ => new HttpResponseMessage(status)
    {
        Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
    });

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        LastRequest = request;
        LastRequestBody = request.Content is null
            ? null
            : await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        return respond(request);
    }
}
