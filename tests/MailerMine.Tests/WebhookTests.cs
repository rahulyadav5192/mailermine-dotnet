using System.Security.Cryptography;
using System.Text;

namespace MailerMine.Tests;

public class WebhookTests
{
    private const string Secret = "whsec_test";
    private const string Body = "{\"id\":\"evt_1\",\"type\":\"email.delivered\",\"email\":{\"id\":\"m1\",\"tags\":[\"a\"]},\"open\":null}";

    private static string Sign(string payload, long timestamp, string secret = Secret) =>
        "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{payload}"))).ToLowerInvariant();

    private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    [Fact]
    public void AcceptsAValidSignature()
    {
        var ts = Now;
        Assert.True(WebhookSignature.Verify(Body, Sign(Body, ts), Secret, ts.ToString()));
        Assert.True(WebhookSignature.Verify(Body, Sign(Body, ts).ToUpperInvariant().Replace("SHA256=", "SHA256="), Secret, ts.ToString()));
        Assert.True(WebhookSignature.Verify(Body, Sign(Body, ts)[7..], Secret, ts.ToString())); // no prefix
    }

    [Fact]
    public void RejectsTamperingWrongSecretsAndMalformedSignatures()
    {
        var ts = Now;
        var sig = Sign(Body, ts);
        Assert.False(WebhookSignature.Verify(Body + " ", sig, Secret, ts.ToString()));
        Assert.False(WebhookSignature.Verify(Body, sig, "other", ts.ToString()));
        Assert.False(WebhookSignature.Verify(Body, sig, Secret, (ts + 1).ToString()));
        Assert.False(WebhookSignature.Verify(Body, "sha256=zz", Secret, ts.ToString()));
        Assert.False(WebhookSignature.Verify(Body, "sha256=abcd", Secret, ts.ToString()));
        Assert.False(WebhookSignature.Verify(Body, "", Secret, ts.ToString()));
        Assert.False(WebhookSignature.Verify(Body, sig, "", ts.ToString()));
        Assert.False(WebhookSignature.Verify(Body, sig, Secret, "yesterday"));
    }

    [Fact]
    public void EnforcesTheToleranceUnlessDisabled()
    {
        var old = Now - 301;
        var sig = Sign(Body, old);
        Assert.False(WebhookSignature.Verify(Body, sig, Secret, old.ToString()));
        Assert.True(WebhookSignature.Verify(Body, sig, Secret, old.ToString(), TimeSpan.FromMinutes(10)));
        Assert.True(WebhookSignature.Verify(Body, sig, Secret, old.ToString(), TimeSpan.Zero));
        var future = Now + 400;
        Assert.False(WebhookSignature.Verify(Body, Sign(Body, future), Secret, future.ToString()));
        Assert.True(WebhookSignature.Verify(Body, Sign(Body, 1000), Secret, "1000", null, DateTimeOffset.FromUnixTimeSeconds(1200)));
    }

    [Fact]
    public void LegacyBodyOnlySignaturesNeedNoTimestamp()
    {
        var sig = "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret), Encoding.UTF8.GetBytes(Body))).ToLowerInvariant();
        Assert.True(WebhookSignature.Verify(Body, sig, Secret, null));
        Assert.False(WebhookSignature.Verify(Body, sig, Secret, Now.ToString()));
    }

    [Fact]
    public void VerifiesFromHeadersIncludingLegacyNames()
    {
        var ts = Now;
        var headers = new Dictionary<string, string> { ["x-mailermine-signature"] = Sign(Body, ts), ["X-MAILERMINE-TIMESTAMP"] = ts.ToString() };
        Assert.True(WebhookSignature.VerifyHeaders(Body, headers, Secret));

        var legacy = new Dictionary<string, string> { ["X-Relay-Signature"] = Sign(Body, ts), ["X-Relay-Timestamp"] = ts.ToString() };
        Assert.True(WebhookSignature.VerifyHeaders(Body, legacy, Secret));

        Assert.False(WebhookSignature.VerifyHeaders(Body, new Dictionary<string, string> { ["X-MailerMine-Signature"] = Sign(Body, ts) }, Secret));
        Assert.True(WebhookSignature.VerifyHeaders(Body, name => headers.FirstOrDefault(h => h.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value, Secret));

        using var client = new MailerMineClient("k");
        Assert.True(client.Webhooks.VerifyHeaders(Body, headers, Secret));
        Assert.True(client.Webhooks.Verify(Body, Sign(Body, ts), Secret, ts.ToString()));
    }

    [Fact]
    public void ParsesThePayloadLeniently()
    {
        var evt = WebhookEventPayload.Parse(Body);
        Assert.Equal("evt_1", evt.Id);
        Assert.Equal(WebhookEvents.EmailDelivered, evt.Type);
        Assert.Equal("m1", evt.Email.Id);
        Assert.Equal(["a"], evt.Email.Tags);
        Assert.Null(evt.Open);

        var odd = WebhookEventPayload.Parse("{\"id\":\"e\",\"email\":{\"tags\":\"not-a-list\",\"subject\":\"S\"}}");
        Assert.Equal("S", odd.Email.Subject);
        Assert.Empty(odd.Email.Tags);
    }

    [Fact]
    public void ListsEveryEventType()
    {
        Assert.Equal(22, WebhookEvents.All.Count);
        Assert.Equal(22, WebhookEvents.All.Distinct().Count());
        Assert.Equal(22, Scopes.All.Count);
        Assert.Equal([Scopes.EmailsSend], Scopes.PresetSendingOnly);
    }
}
