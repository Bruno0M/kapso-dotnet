using System.Text;
using System.Text.Json;

namespace KapsoDotnet.Tests;

public sealed class KapsoWebhookTests
{
    private const string Secret = "whsec-test";

    // printf '{"text":"olá"}' | openssl dgst -sha256 -hmac 'whsec-test'
    private const string Signature = "0ad41df1ac2f48d441750a01c8214e37d1e2040095d8b5d78d408b1867d921b4";

    private static readonly byte[] SignedBody = Encoding.UTF8.GetBytes("""{"text":"olá"}""");

    [Fact]
    public void IsSignatureValid_accepts_the_right_signature()
        => Assert.True(KapsoWebhook.IsSignatureValid(SignedBody, Signature, Secret));

    [Fact]
    public void IsSignatureValid_rejects_a_wrong_signature_of_the_right_length()
        => Assert.False(KapsoWebhook.IsSignatureValid(SignedBody, new string('0', 64), Secret));

    [Fact]
    public void IsSignatureValid_rejects_another_secret()
        => Assert.False(KapsoWebhook.IsSignatureValid(SignedBody, Signature, "other-secret"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void IsSignatureValid_rejects_a_missing_signature(string? signature)
        => Assert.False(KapsoWebhook.IsSignatureValid(SignedBody, signature, Secret));

    [Fact]
    public void IsSignatureValid_rejects_a_signature_of_another_length()
    {
        Assert.False(KapsoWebhook.IsSignatureValid(SignedBody, Signature[..^2], Secret));
        Assert.False(KapsoWebhook.IsSignatureValid(SignedBody, Signature + "00", Secret));
        Assert.False(KapsoWebhook.IsSignatureValid(SignedBody, "sha256=" + Signature, Secret));
    }

    [Fact]
    public void IsSignatureValid_rejects_a_signature_that_is_not_hex()
        => Assert.False(KapsoWebhook.IsSignatureValid(SignedBody, new string('z', 64), Secret));

    [Theory]
    [InlineData("""{"text":"ola"}""")]
    [InlineData("""{"text": "olá"}""")]
    [InlineData("")]
    public void IsSignatureValid_rejects_a_changed_body(string body)
        => Assert.False(KapsoWebhook.IsSignatureValid(Encoding.UTF8.GetBytes(body), Signature, Secret));

    [Fact]
    public void IsSignatureValid_refuses_to_run_without_a_secret()
        => Assert.Throws<ArgumentException>(() => KapsoWebhook.IsSignatureValid(SignedBody, Signature, ""));

    [Fact]
    public void ReadTextMessages_reads_a_single_delivery()
    {
        var messages = KapsoWebhook.ReadTextMessages(
            """
            {
              "message": {
                "id": "wamid.123", "timestamp": "1730092800", "type": "text",
                "from": "16315551181", "from_user_id": "US.13491208655302741918", "username": "@testusername",
                "text": { "body": "Hello" },
                "kapso": { "direction": "inbound", "status": "received", "has_media": false, "content": "Hello" }
              },
              "conversation": { "id": "conv_123", "phone_number": "16315551181" },
              "is_new_conversation": true,
              "phone_number_id": "123456789012345"
            }
            """u8);

        Assert.Equal(
            new ReceivedTextMessage(
                "wamid.123",
                "16315551181",
                "US.13491208655302741918",
                new DateTimeOffset(2024, 10, 28, 5, 20, 0, TimeSpan.Zero),
                "Hello"),
            Assert.Single(messages));
    }

    [Fact]
    public void ReadTextMessages_reads_a_batch_in_order_taking_the_number_from_the_conversation()
    {
        var messages = KapsoWebhook.ReadTextMessages(
            """
            {
              "type": "whatsapp.message.received",
              "batch": true,
              "data": [
                { "message": { "id": "wamid.111", "timestamp": "1730092801", "type": "text", "text": { "body": "First" } },
                  "conversation": { "phone_number": "+15551234567" } },
                { "message": { "id": "wamid.112", "timestamp": "1730092802", "type": "image" },
                  "conversation": { "phone_number": "+15551234567" } },
                { "message": { "id": "wamid.113", "timestamp": "1730092803", "type": "text", "text": { "body": "Third" } },
                  "conversation": { "phone_number": "+15551234567" } }
              ],
              "batch_info": { "size": 3, "window_ms": 5000 }
            }
            """u8);

        Assert.Equal(["First", "Third"], messages.Select(m => m.Body));
        Assert.All(messages, m => Assert.Equal("15551234567", m.From));
    }

    [Fact]
    public void ReadTextMessages_keeps_a_sender_without_a_phone_number()
    {
        var messages = KapsoWebhook.ReadTextMessages(
            """
            {
              "message": { "id": "wamid.1", "timestamp": "1730092800", "type": "text",
                           "from_user_id": "US.1", "text": { "body": "Hi" } },
              "conversation": { "phone_number": null }
            }
            """u8);

        var message = Assert.Single(messages);
        Assert.Null(message.From);
        Assert.Equal("US.1", message.FromUserId);
    }

    [Theory]
    [InlineData("""{"message":{"id":"wamid.1","timestamp":"1730092800","type":"image"}}""")]
    [InlineData("""{"conversation":{"id":"conv_123"}}""")]
    public void ReadTextMessages_returns_nothing_when_there_is_no_text_message(string body)
        => Assert.Empty(KapsoWebhook.ReadTextMessages(Encoding.UTF8.GetBytes(body)));

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"message":{"id":"wamid.1","timestamp":"1730092800","type":"text"}}""")]
    public void ReadTextMessages_throws_JsonException_on_an_unusable_body(string body)
        => Assert.ThrowsAny<JsonException>(() => KapsoWebhook.ReadTextMessages(Encoding.UTF8.GetBytes(body)));
}
