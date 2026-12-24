using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using MailerMine.Examples;

namespace MailerMine.Tests;

/// <summary>Runs every example against the fake API, so the examples compile and work.</summary>
public class ExamplesTests
{
    public static IEnumerable<object[]> Examples() => new (string, Func<MailerMineClient, TextWriter, Task>)[]
    {
        ("send-email", SendEmailExample.RunAsync),
        ("templates", TemplatesExample.RunAsync),
        ("domains", DomainsExample.RunAsync),
        ("contacts", ContactsExample.RunAsync),
        ("campaign", CampaignExample.RunAsync),
        ("analytics", AnalyticsExample.RunAsync),
        ("errors", ErrorsExample.RunAsync),
        ("import-export", ImportExportExample.RunAsync),
        ("api-keys", ApiKeysExample.RunAsync),
    }.Select(e => new object[] { e.Item1, e.Item2 });

    [Theory]
    [MemberData(nameof(Examples))]
    public async Task RunsAgainstTheFakeApi(string name, Func<MailerMineClient, TextWriter, Task> run)
    {
        var api = new FakeApi(r => FakeApi.Respond(200, r.Method == "GET" && !r.ApiPath().Contains("/d") && r.ApiPath().Split('/').Length == 2
            ? FakeApi.Page([])
            : FakeApi.Ok(new JsonObject { ["uuid"] = "x", ["id"] = "x", ["status"] = "completed", ["key"] = "mm_live_secret" })));
        using var client = TestClients.Create(api);
        var output = new StringWriter();
        await run(client, output);
        Assert.NotEmpty(api.Requests);
        Assert.False(string.IsNullOrWhiteSpace(output.ToString()), name);
    }

    [Fact]
    public async Task ErrorsExampleReportsValidationErrors()
    {
        var api = new FakeApi().Enqueue(422, new JsonObject { ["message"] = "Invalid.", ["errors"] = new JsonObject { ["from"] = new JsonArray("The from domain is not verified.") } });
        using var client = TestClients.Create(api);
        var output = new StringWriter();
        await ErrorsExample.RunAsync(client, output);
        Assert.Contains("from: The from domain is not verified.", output.ToString());
    }

    [Fact]
    public void WebhookHandlerVerifiesAndDispatches()
    {
        const string secret = "whsec_example";
        var body = "{\"id\":\"evt_1\",\"type\":\"email.delivered\",\"email\":{\"id\":\"m1\",\"to\":\"ada@example.com\"}}";
        var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var sig = "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{ts}.{body}"))).ToLowerInvariant();
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["X-MailerMine-Signature"] = sig, ["X-MailerMine-Timestamp"] = ts };

        var output = new StringWriter();
        Assert.Equal(200, WebhookServerExample.Handle(body, n => headers.GetValueOrDefault(n), secret, output));
        Assert.Contains("Delivered m1 to ada@example.com", output.ToString());
        Assert.Equal(401, WebhookServerExample.Handle(body + " ", n => headers.GetValueOrDefault(n), secret, output));
    }
}
