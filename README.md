# kapso-dotnet

Unofficial .NET client for the [Kapso](https://kapso.ai) API (WhatsApp Cloud API and Platform).

This is a community project. It is not affiliated with, endorsed by, or supported by Kapso, Meta or
WhatsApp.

| Project | Purpose |
| --- | --- |
| [`KapsoDotnet`](KapsoDotnet/README.md) | The client: messages, error model, JSON envelopes. No external dependencies. |
| [`KapsoDotnet.DependencyInjection`](KapsoDotnet.DependencyInjection/README.md) | `AddKapsoClient` over `IHttpClientFactory`. |
| `KapsoDotnet.Tests` | xUnit tests over a stubbed `HttpMessageHandler`. They never call the real API. |

The packages are not on NuGet yet. Usage examples are in each project's README.

## Build

Requires the .NET 10 SDK.

```bash
dotnet build
dotnet test
```

## Known limits

- Only text, URL button and template messages are modelled. `KapsoClient.SendAsync` reaches any other
  endpoint.
- Contacts without a phone number can't be messaged yet: sending takes a number in `to`, not a
  business-scoped user id in `recipient`.
- Payloads follow the official documentation as of December 2026. The test suite does not check them
  against the live API.

## License

[MIT](LICENSE)
