using System.Net;
using System.Text.Json;

namespace KapsoDotnet.Tests;

public sealed class MessagesResourceTests
{
    private static KapsoClient CreateClient(StubHandler handler)
        => new(new HttpClient(handler), new KapsoClientOptions { ApiKey = "key-123" });

    [Fact]
    public async Task SendTextAsync_sends_the_exact_JSON_body_and_path()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[{"id":"wamid.1"}]}""");
        using var client = CreateClient(handler);

        await client.Messages.SendTextAsync("123456", "5511999999999", "hello from sandbox");

        Assert.Equal(
            "https://api.kapso.ai/meta/whatsapp/v24.0/123456/messages",
            handler.LastRequest!.RequestUri!.ToString());

        Assert.Equal(
            """{"messaging_product":"whatsapp","to":"5511999999999","type":"text","text":{"body":"hello from sandbox"}}""",
            handler.LastRequestBody);
    }

    [Fact]
    public async Task SendCtaUrlAsync_sends_the_exact_JSON_body()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[{"id":"wamid.1"}]}""");
        using var client = CreateClient(handler);

        await client.Messages.SendCtaUrlAsync(
            "123456",
            "5511999999999",
            new WhatsAppCtaUrlMessage("New e-mail", "Open", "https://example.com/e/abc"));

        Assert.Equal(
            """{"messaging_product":"whatsapp","to":"5511999999999","type":"interactive","interactive":{"type":"cta_url","body":{"text":"New e-mail"},"action":{"name":"cta_url","parameters":{"display_text":"Open","url":"https://example.com/e/abc"}}}}""",
            handler.LastRequestBody);
    }

    [Fact]
    public async Task SendTemplateAsync_with_named_parameters_sends_the_exact_JSON_body()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[{"id":"wamid.1"}]}""");
        using var client = CreateClient(handler);

        var template = new WhatsAppTemplate(
            "email_notification",
            "pt_BR",
            [
                new TemplateParameter("FromName", "Ana"),
                new TemplateParameter("Subject", "Meeting tomorrow"),
            ]);

        await client.Messages.SendTemplateAsync("123456", "5511999999999", template);

        Assert.Equal(
            """{"messaging_product":"whatsapp","to":"5511999999999","type":"template","template":{"name":"email_notification","language":{"code":"pt_BR"},"components":[{"type":"body","parameters":[{"type":"text","parameter_name":"FromName","text":"Ana"},{"type":"text","parameter_name":"Subject","text":"Meeting tomorrow"}]}]}}""",
            handler.LastRequestBody);
    }

    [Fact]
    public async Task SendTemplateAsync_with_button_url_parameter_sends_the_button_component()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[{"id":"wamid.1"}]}""");
        using var client = CreateClient(handler);

        var template = new WhatsAppTemplate(
            "email_notification",
            "pt_BR",
            [
                new TemplateParameter("FromName", "Ana"),
                new TemplateParameter("Subject", "Meeting tomorrow"),
            ],
            ButtonUrlParameter: "tok_ABC123");

        await client.Messages.SendTemplateAsync("123456", "5511999999999", template);

        Assert.Equal(
            """{"messaging_product":"whatsapp","to":"5511999999999","type":"template","template":{"name":"email_notification","language":{"code":"pt_BR"},"components":[{"type":"body","parameters":[{"type":"text","parameter_name":"FromName","text":"Ana"},{"type":"text","parameter_name":"Subject","text":"Meeting tomorrow"}]},{"type":"button","sub_type":"url","index":"0","parameters":[{"type":"text","text":"tok_ABC123"}]}]}}""",
            handler.LastRequestBody);
    }

    [Fact]
    public async Task SendTemplateAsync_with_button_url_parameter_does_not_send_parameter_name()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[{"id":"wamid.1"}]}""");
        using var client = CreateClient(handler);

        var template = new WhatsAppTemplate("email_notification", "pt_BR", ButtonUrlParameter: "tok_ABC123");

        await client.Messages.SendTemplateAsync("123456", "5511999999999", template);

        using var document = JsonDocument.Parse(handler.LastRequestBody!);
        var buttonParameter = document.RootElement
            .GetProperty("template").GetProperty("components")[0].GetProperty("parameters")[0];

        Assert.False(buttonParameter.TryGetProperty("parameter_name", out _));
        Assert.Equal("tok_ABC123", buttonParameter.GetProperty("text").GetString());
    }

    [Fact]
    public async Task SendTemplateAsync_with_quick_reply_payload_sends_the_quick_reply_component()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[{"id":"wamid.1"}]}""");
        using var client = CreateClient(handler);

        var template = new WhatsAppTemplate(
            "agent_notification",
            "pt_BR",
            [new TemplateParameter("summary", "Build verde")],
            QuickReplyPayload: "tok_ABC123");

        await client.Messages.SendTemplateAsync("123456", "5511999999999", template);

        Assert.Equal(
            """{"messaging_product":"whatsapp","to":"5511999999999","type":"template","template":{"name":"agent_notification","language":{"code":"pt_BR"},"components":[{"type":"body","parameters":[{"type":"text","parameter_name":"summary","text":"Build verde"}]},{"type":"button","sub_type":"quick_reply","index":"0","parameters":[{"type":"payload","payload":"tok_ABC123"}]}]}}""",
            handler.LastRequestBody);
    }

    [Fact]
    public async Task SendTemplateAsync_with_url_button_and_quick_reply_throws()
    {
        using var client = CreateClient(StubHandler.Json(HttpStatusCode.OK, "{}"));

        var template = new WhatsAppTemplate("t", "pt_BR", ButtonUrlParameter: "a", QuickReplyPayload: "b");

        await Assert.ThrowsAsync<ArgumentException>(
            () => client.Messages.SendTemplateAsync("123456", "5511999999999", template));
    }

    [Fact]
    public async Task SendTemplateAsync_with_positional_parameters_sends_the_copy_code_JSON_from_the_docs()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[{"id":"wamid.1"}]}""");
        using var client = CreateClient(handler);

        var template = new WhatsAppTemplate("verification_code", "en_US", ButtonUrlParameter: "123456")
        {
            PositionalParameters = ["123456"],
        };

        await client.Messages.SendTemplateAsync("123456", "5511999999999", template);

        Assert.Equal(
            """{"messaging_product":"whatsapp","to":"5511999999999","type":"template","template":{"name":"verification_code","language":{"code":"en_US"},"components":[{"type":"body","parameters":[{"type":"text","text":"123456"}]},{"type":"button","sub_type":"url","index":"0","parameters":[{"type":"text","text":"123456"}]}]}}""",
            handler.LastRequestBody);
    }

    [Fact]
    public async Task SendTemplateAsync_keeps_the_order_of_positional_parameters()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[{"id":"wamid.1"}]}""");
        using var client = CreateClient(handler);

        var template = new WhatsAppTemplate("order_update", "en_US") { PositionalParameters = ["Ana", "42"] };

        await client.Messages.SendTemplateAsync("123456", "5511999999999", template);

        Assert.Contains(
            """[{"type":"body","parameters":[{"type":"text","text":"Ana"},{"type":"text","text":"42"}]}]""",
            handler.LastRequestBody);
    }

    [Fact]
    public async Task SendTemplateAsync_with_named_and_positional_parameters_throws()
    {
        using var client = CreateClient(StubHandler.Json(HttpStatusCode.OK, "{}"));

        var template = new WhatsAppTemplate("t", "en_US", [new TemplateParameter("name", "Ana")]) { PositionalParameters = ["Ana"] };

        await Assert.ThrowsAsync<ArgumentException>(
            () => client.Messages.SendTemplateAsync("123456", "5511999999999", template));
    }

    [Fact]
    public async Task SendTemplateAsync_without_parameters_sends_no_components()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messages":[{"id":"wamid.1"}]}""");
        using var client = CreateClient(handler);

        var template = new WhatsAppTemplate("simple_ping", "pt_BR");

        await client.Messages.SendTemplateAsync("123456", "5511999999999", template);

        Assert.Equal(
            """{"messaging_product":"whatsapp","to":"5511999999999","type":"template","template":{"name":"simple_ping","language":{"code":"pt_BR"}}}""",
            handler.LastRequestBody);
    }

    [Fact]
    public async Task SendTextAsync_maps_the_wamid_and_wa_id_to_the_result()
    {
        var handler = StubHandler.Json(
            HttpStatusCode.OK,
            """{"messaging_product":"whatsapp","contacts":[{"wa_id":"5511999999999"}],"messages":[{"id":"wamid.HBg="}]}""");
        using var client = CreateClient(handler);

        var result = await client.Messages.SendTextAsync("123456", "5511999999999", "oi");

        Assert.Equal("wamid.HBg=", result.MessageId);
        Assert.Equal("5511999999999", result.WaId);
        Assert.Equal("wamid.HBg=", Assert.Single(result.Messages).Id);
        Assert.Equal("5511999999999", Assert.Single(result.Contacts).WaId);
    }

    [Fact]
    public async Task SendTextAsync_does_not_throw_when_the_response_has_no_messages()
    {
        var handler = StubHandler.Json(HttpStatusCode.OK, """{"messaging_product":"whatsapp"}""");
        using var client = CreateClient(handler);

        var result = await client.Messages.SendTextAsync("123456", "5511999999999", "oi");

        Assert.Null(result.MessageId);
        Assert.Null(result.WaId);
        Assert.Empty(result.Messages);
        Assert.Empty(result.Contacts);
    }

    [Fact]
    public async Task SendTemplateAsync_errors_still_surface_as_KapsoApiException()
    {
        var handler = StubHandler.Json(
            HttpStatusCode.BadRequest,
            """{"error":{"message":"Template not approved","type":"OAuthException","code":132001}}""");
        using var client = CreateClient(handler);

        var template = new WhatsAppTemplate("simple_ping", "pt_BR");

        var exception = await Assert.ThrowsAsync<KapsoApiException>(() =>
            client.Messages.SendTemplateAsync("123456", "5511999999999", template));

        Assert.Equal("Template not approved", exception.Error!.Message);
        Assert.Equal(132001, exception.Error.Code);
    }
}
