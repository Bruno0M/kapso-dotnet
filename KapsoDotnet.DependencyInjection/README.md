# KapsoDotnet.DependencyInjection

`IServiceCollection` wiring for [`KapsoDotnet`](../KapsoDotnet/README.md).
Kept out of the core package so the client itself carries no `Microsoft.Extensions.*` dependency.

Community project, not affiliated with or endorsed by Kapso. Not published on NuGet yet.

```csharp
using Microsoft.Extensions.Http.Resilience;

builder.Services
    .AddKapsoClient(options => options.ApiKey = builder.Configuration["Kapso:ApiKey"]!)
    .AddStandardResilienceHandler(options => options.Retry.DisableForUnsafeHttpMethods());
```

`AddStandardResilienceHandler` comes from `Microsoft.Extensions.Http.Resilience`. By default it also
retries `POST` on timeouts and 5xx, which can deliver the same WhatsApp message twice; the option
above turns that off.

`AddKapsoClient` registers `KapsoClient` as a typed client over `IHttpClientFactory` and returns the
`IHttpClientBuilder`, so retry and timeout policies are composed by the host rather than baked into
the SDK.

## License

MIT.
