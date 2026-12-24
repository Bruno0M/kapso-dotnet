using System.Net;

namespace KapsoDotnet.Tests;

public sealed class KapsoClientTests
{
    private static KapsoClient CreateClient(StubHandler handler, Uri? baseAddress = null)
        => new(
            new HttpClient(handler),
            new KapsoClientOptions
            {
                ApiKey = "key-123",
                BaseAddress = baseAddress ?? KapsoEndpoints.WhatsApp,
            });

    [Fact]
    public async Task SendAsync_sends_the_api_key_header()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[{"id":"wamid.1"}]}""");
        using var client = CreateClient(handler);

        await client.SendAsync(HttpMethod.Get, "123/messages", TestJsonContext.Default.SendMessageResult);

        Assert.Equal(["key-123"], handler.LastRequest!.Headers.GetValues("X-API-Key"));
    }

    [Fact]
    public async Task SendAsync_resolves_the_path_against_the_base_address()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[]}""");
        using var client = CreateClient(handler);

        await client.SendAsync(HttpMethod.Get, "/123/messages", TestJsonContext.Default.SendMessageResult);

        Assert.Equal(
            "https://api.kapso.ai/meta/whatsapp/v24.0/123/messages",
            handler.LastRequest!.RequestUri!.ToString());
    }

    [Fact]
    public async Task SendAsync_keeps_the_whole_base_address_when_it_has_no_trailing_slash()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[]}""");
        using var client = CreateClient(handler, new Uri("https://api.kapso.ai/platform/v1"));

        await client.SendAsync(HttpMethod.Get, "webhooks", TestJsonContext.Default.SendMessageResult);

        Assert.Equal("https://api.kapso.ai/platform/v1/webhooks", handler.LastRequest!.RequestUri!.ToString());
    }

    [Fact]
    public async Task SendAsync_deserializes_the_response()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[{"id":"wamid.42"}]}""");
        using var client = CreateClient(handler);

        var result = await client.SendAsync(
            HttpMethod.Post,
            "123/messages",
            new SendMessageRequest("whatsapp", "5511999999999"),
            TestJsonContext.Default.SendMessageRequest,
            TestJsonContext.Default.SendMessageResult);

        Assert.Equal("wamid.42", Assert.Single(result.Messages).Id);
    }

    [Fact]
    public async Task SendAsync_maps_a_meta_error_body()
    {
        var handler = StubHandler.Json(
            HttpStatusCode.BadRequest,
            """
            {"error":{"message":"Invalid parameter","type":"OAuthException","code":100,"error_subcode":33,"fbtrace_id":"A1"}}
            """);
        using var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<KapsoApiException>(() =>
            client.SendAsync(HttpMethod.Get, "123/messages", TestJsonContext.Default.SendMessageResult));

        Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
        Assert.Equal("Invalid parameter", exception.Error!.Message);
        Assert.Equal("OAuthException", exception.Error.Type);
        Assert.Equal(100, exception.Error.Code);
        Assert.Equal(33, exception.Error.Subcode);
        Assert.Equal("A1", exception.Error.TraceId);
    }

    [Fact]
    public async Task SendAsync_maps_a_flat_platform_error_body()
    {
        var handler = StubHandler.Json(HttpStatusCode.NotFound, """{"error":"Connection not found"}""");
        using var client = CreateClient(handler, KapsoEndpoints.Platform);

        var exception = await Assert.ThrowsAsync<KapsoApiException>(() =>
            client.SendAsync(HttpMethod.Get, "connections/1", TestJsonContext.Default.SendMessageResult));

        Assert.Equal("Connection not found", exception.Error!.Message);
        Assert.Null(exception.Error.Code);
    }

    [Fact]
    public async Task SendAsync_maps_the_string_code_of_a_flat_error_body()
    {
        var handler = StubHandler.Json(
            HttpStatusCode.Conflict,
            """{"error":"Another message is in flight","code":"outbound_in_flight"}""");
        using var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<KapsoApiException>(() =>
            client.SendAsync(HttpMethod.Post, "123/messages", TestJsonContext.Default.SendMessageResult));

        Assert.Equal("Another message is in flight", exception.Error!.Message);
        Assert.Equal("outbound_in_flight", exception.Error.ErrorCode);
        Assert.Null(exception.Error.Code);
    }

    [Fact]
    public async Task SendAsync_keeps_the_message_when_a_flat_error_code_is_not_a_string()
    {
        var handler = StubHandler.Json(HttpStatusCode.Conflict, """{"error":"Conflict","code":409}""");
        using var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<KapsoApiException>(() =>
            client.SendAsync(HttpMethod.Post, "123/messages", TestJsonContext.Default.SendMessageResult));

        Assert.Equal("Conflict", exception.Error!.Message);
        Assert.Null(exception.Error.ErrorCode);
    }

    [Theory]
    [InlineData("page")]
    [InlineData("current_page")]
    public async Task SendAsync_reads_platform_pagination(string pageField)
    {
        var handler = StubHandler.Json(
            HttpStatusCode.OK,
            $$$"""{"data":[{"id":"1"}],"meta":{"{{{pageField}}}":2,"per_page":20,"total_pages":3,"total_count":41}}""");
        using var client = CreateClient(handler, KapsoEndpoints.Platform);

        var response = await client.SendAsync(
            HttpMethod.Get,
            "webhooks",
            TestJsonContext.Default.KapsoResponseSentMessageArray);

        Assert.Equal(new KapsoResponseMeta(CurrentPage: 2, TotalPages: 3, TotalCount: 41), response.Meta);
    }

    [Fact]
    public async Task SendAsync_keeps_an_unparseable_body_in_RawBody()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.BadGateway)
        {
            Content = new StringContent("<html>gateway down</html>", System.Text.Encoding.UTF8, "text/html"),
        });
        using var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<KapsoApiException>(() =>
            client.SendAsync(HttpMethod.Get, "123/messages", TestJsonContext.Default.SendMessageResult));

        Assert.Null(exception.Error);
        Assert.Equal("<html>gateway down</html>", exception.RawBody);
    }

    [Fact]
    public async Task SendAsync_surfaces_RetryAfter_on_429()
    {
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests)
            {
                Content = new StringContent("""{"error":"rate limited"}"""),
            };
            response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
            return response;
        });
        using var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<KapsoApiException>(() =>
            client.SendAsync(HttpMethod.Get, "123/messages", TestJsonContext.Default.SendMessageResult));

        Assert.Equal(TimeSpan.FromSeconds(30), exception.RetryAfter);
    }

    [Fact]
    public async Task SendAsync_throws_KapsoApiException_when_the_body_is_empty()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        using var client = CreateClient(handler);

        await Assert.ThrowsAsync<KapsoApiException>(() =>
            client.SendAsync(HttpMethod.Get, "123/messages", TestJsonContext.Default.SendMessageResult));
    }

    [Fact]
    public async Task SendAsync_throws_KapsoApiException_when_a_success_body_is_not_valid_json()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, "not json");
        using var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<KapsoApiException>(() =>
            client.SendAsync(HttpMethod.Get, "123/messages", TestJsonContext.Default.SendMessageResult));

        Assert.Equal("not json", exception.RawBody);
        Assert.IsType<System.Text.Json.JsonException>(exception.InnerException, exactMatch: false);
    }

    [Fact]
    public void Constructor_rejects_a_missing_api_key()
    {
        var options = new KapsoClientOptions { ApiKey = "  " };

        Assert.Throws<InvalidOperationException>(() => new KapsoClient(new HttpClient(), options));
    }
}
