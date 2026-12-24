# KapsoDotnet

Unofficial .NET client for the [Kapso](https://kapso.ai) API — the WhatsApp Cloud API surface and
the Platform API, both behind a single API key.

Community project, not affiliated with or endorsed by Kapso.

## Install

```bash
dotnet add package KapsoDotnet
```

Not published on NuGet yet. Until then, reference the project from a clone of the repository.

## Use

```csharp
using var client = new KapsoClient(new KapsoClientOptions { ApiKey = "..." });

// Free text — only inside a 24h window opened by the recipient.
await client.Messages.SendTextAsync(phoneNumberId: "123456", to: "5511999999999", text: "hi there");

// Interactive message with a URL button — same window rule as free text.
await client.Messages.SendCtaUrlAsync(
    phoneNumberId: "123456",
    to: "5511999999999",
    new WhatsAppCtaUrlMessage(Body: "New e-mail", ButtonText: "Open", Url: "https://example.com/e/abc"));

// Template — required outside that window, and what opens one.
var template = new WhatsAppTemplate(
    Name: "email_notification",
    LanguageCode: "pt_BR",
    Parameters:
    [
        new TemplateParameter("FromName", "Ana"),
        new TemplateParameter("Subject", "Meeting tomorrow"),
    ]);

var result = await client.Messages.SendTemplateAsync(phoneNumberId: "123456", to: "5511999999999", template);
// result.MessageId is the wamid, for correlating a later status webhook.
```

Templates with numbered variables (`{{1}}`) take `PositionalParameters` instead of `Parameters`.
Authentication templates with a copy code button work this way: the code goes in the body and again
in the button.

```csharp
var code = new WhatsAppTemplate(Name: "verification_code", LanguageCode: "en_US", ButtonUrlParameter: "123456")
{
    PositionalParameters = ["123456"],
};

await client.Messages.SendTemplateAsync(phoneNumberId: "123456", to: "5511999999999", code);
```

In a hosted app, register it through `IHttpClientFactory` with the companion package
`KapsoDotnet.DependencyInjection`:

```csharp
using Microsoft.Extensions.Http.Resilience;

builder.Services
    .AddKapsoClient(options => options.ApiKey = builder.Configuration["Kapso:ApiKey"]!)
    .AddStandardResilienceHandler(options => options.Retry.DisableForUnsafeHttpMethods());
```

`AddStandardResilienceHandler` comes from `Microsoft.Extensions.Http.Resilience`. By default it also
retries `POST` on timeouts and 5xx, which can deliver the same WhatsApp message twice; the option
above turns that off.

## Webhooks

`KapsoWebhook` checks the signature and reads incoming text messages. It takes the raw body, so it
works with any web framework. In ASP.NET Core:

```csharp
app.MapPost("/webhooks/kapso", async (HttpRequest request) =>
{
    using var buffer = new MemoryStream();
    await request.Body.CopyToAsync(buffer);
    var rawBody = buffer.ToArray();

    if (!KapsoWebhook.IsSignatureValid(rawBody, request.Headers[KapsoWebhook.SignatureHeader], webhookSecret))
    {
        return Results.Unauthorized();
    }

    if (request.Headers[KapsoWebhook.EventHeader] == KapsoWebhook.MessageReceivedEvent)
    {
        foreach (var message in KapsoWebhook.ReadTextMessages(rawBody))
        {
            // message.Id, message.From, message.Timestamp, message.Body
        }
    }

    return Results.Ok();
});
```

- Kapso expects a 200 within 10 seconds and retries otherwise. Deduplicate on the
  `X-Idempotency-Key` header (`KapsoWebhook.IdempotencyKeyHeader`), not on the message id.
- `From` is null when the contact hides their number; `FromUserId` identifies them then.
- With message buffering on, one delivery may carry several messages.
- Only payload version v2 is read, the default for new webhooks. A v1 delivery
  (`X-Webhook-Payload-Version: v1`) yields an empty list.

## Design

- **Core has no `Microsoft.Extensions.*` dependency.** DI wiring lives in the companion package.
- **No built-in retry policy.** `AddKapsoClient` returns an `IHttpClientBuilder`, so resilience is
  composed by the host. `KapsoApiException.RetryAfter` surfaces the header on 429.
- **AOT- and trim-safe.** Every call takes a source-generated `JsonTypeInfo<T>`; nothing is
  serialized by reflection.
- **Auth and base address travel per request**, so a shared `HttpClient` is never mutated.

## Coverage

Endpoints are added as they are needed, not swept in bulk. `KapsoClient.SendAsync` is the escape
hatch for anything not modelled yet.

## Base addresses

| API | Base address |
| --- | --- |
| WhatsApp (mirrors Meta Graph) | `https://api.kapso.ai/meta/whatsapp/v24.0/` |
| Platform | `https://api.kapso.ai/platform/v1/` |

## License

MIT.
