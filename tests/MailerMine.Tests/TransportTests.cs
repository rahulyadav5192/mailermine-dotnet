using System.Net;
using System.Text.Json.Nodes;

namespace MailerMine.Tests;

public class TransportTests
{
    private static SendEmailRequest Email() => new() { From = "a@b.co", To = ["c@d.co"], Subject = "Hi", Text = "Hi" };

    [Fact]
    public async Task SendsAuthUserAgentAndJsonHeaders()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await client.Emails.SendAsync(Email());

        var r = api.Last;
        Assert.Equal("Bearer test-key", r.Header("Authorization"));
        Assert.Equal("mailermine-dotnet/" + MailerMineClient.Version, r.Header("User-Agent"));
        Assert.Contains("application/json", r.Header("Accept"));
        Assert.StartsWith("application/json", r.ContentType);
        Assert.Equal("/api/v1/emails", r.Path);
        var body = r.Json!.AsObject();
        Assert.Equal("a@b.co", (string?)body["from"]);
        Assert.False(body.ContainsKey("cc")); // unset optional fields are omitted
    }

    [Fact]
    public async Task EmailSendsGetAnIdempotencyKeyReusedAcrossRetries()
    {
        var api = new FakeApi()
            .Enqueue(503, new JsonObject { ["message"] = "busy" })
            .Enqueue(502, null);
        using var client = TestClients.Create(api, maxRetries: 2);
        await client.Emails.SendAsync(Email());

        Assert.Equal(3, api.Requests.Count);
        var key = api.Requests[0].Header("Idempotency-Key");
        Assert.True(Guid.TryParse(key, out var guid));
        Assert.Equal(4, guid.ToString()[14] - '0'); // UUIDv4
        Assert.All(api.Requests, r => Assert.Equal(key, r.Header("Idempotency-Key")));
    }

    [Fact]
    public async Task CallerIdempotencyKeyIsSentAndValidated()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await client.Emails.SendAsync(Email(), new() { IdempotencyKey = "order-42" });
        Assert.Equal("order-42", api.Last.Header("Idempotency-Key"));

        await Assert.ThrowsAsync<ArgumentException>(() => client.Emails.SendAsync(Email(), new() { IdempotencyKey = "" }));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Emails.SendAsync(Email(), new() { IdempotencyKey = new string('k', 256) }));
        Assert.Single(api.Requests);
    }

    [Fact]
    public async Task OtherPostsAreNotRetriedOn5xxOrNetworkErrors()
    {
        var api = new FakeApi().Enqueue(503, null);
        using var client = TestClients.Create(api, maxRetries: 2);
        var ex = await Assert.ThrowsAsync<MailerMineException>(() => client.Contacts.CreateAsync(new CreateContactRequest { Email = "a@b.co" }));
        Assert.Equal(503, ex.StatusCode);
        Assert.True(ex.IsRetryable);
        Assert.Single(api.Requests);
        Assert.Null(api.Last.Header("Idempotency-Key"));

        api.Fallback = _ => throw new HttpRequestException("connection refused");
        var network = await Assert.ThrowsAsync<MailerMineException>(() => client.Contacts.CreateAsync(new CreateContactRequest { Email = "a@b.co" }));
        Assert.Equal(0, network.StatusCode);
        Assert.False(network.IsRetryable);
        Assert.IsType<HttpRequestException>(network.InnerException);
        Assert.Equal(2, api.Requests.Count);
    }

    [Fact]
    public async Task GetsAreRetriedOn5xxAndNetworkErrors()
    {
        var api = new FakeApi()
            .Enqueue(_ => throw new HttpRequestException("reset"))
            .Enqueue(504, null);
        using var client = TestClients.Create(api, maxRetries: 2);
        var res = await client.Projects.ListAsync();
        Assert.Equal(3, api.Requests.Count);
        Assert.True(res.Success);
    }

    [Fact]
    public async Task RateLimitIsRetriedHonouringRetryAfterUpToTheMaxDelay()
    {
        var api = new FakeApi()
            .Enqueue(429, new JsonObject { ["message"] = "slow down" }, r => r.Headers.TryAddWithoutValidation("Retry-After", "0"));
        using var client = TestClients.Create(api, maxRetries: 1);
        await client.Contacts.CreateAsync(new CreateContactRequest { Email = "a@b.co" });
        Assert.Equal(2, api.Requests.Count); // 429 retries even a plain POST

        var tooLong = new FakeApi().Enqueue(429, new JsonObject { ["message"] = "slow down" }, r => r.Headers.TryAddWithoutValidation("Retry-After", "60"));
        using var limited = TestClients.Create(tooLong, maxRetries: 3, maxRetryDelay: TimeSpan.FromSeconds(1));
        var ex = await Assert.ThrowsAsync<RateLimitException>(() => limited.Projects.ListAsync());
        Assert.Equal(60, ex.RetryAfter);
        Assert.Equal("slow down", ex.Message);
        Assert.Single(tooLong.Requests);
    }

    [Fact]
    public async Task RetriesStopAtMaxRetries()
    {
        var api = new FakeApi(_ => FakeApi.Respond(503, null));
        using var client = TestClients.Create(api, maxRetries: 2);
        await Assert.ThrowsAsync<MailerMineException>(() => client.Projects.ListAsync());
        Assert.Equal(3, api.Requests.Count);
    }

    [Fact]
    public async Task CapturesRateLimitHeaders()
    {
        var reset = DateTimeOffset.UtcNow.AddSeconds(30).ToUnixTimeSeconds();
        var api = new FakeApi().Enqueue(200, FakeApi.Ok(new JsonObject()), r =>
        {
            r.Headers.TryAddWithoutValidation("X-RateLimit-Limit", "100");
            r.Headers.TryAddWithoutValidation("X-RateLimit-Remaining", "99");
            r.Headers.TryAddWithoutValidation("X-RateLimit-Reset", reset.ToString());
        });
        using var client = TestClients.Create(api);
        Assert.Null(client.RateLimit);
        var res = await client.Projects.GetAsync("p1");

        Assert.Equal(100, res.RateLimit!.Limit);
        Assert.Equal(99, res.RateLimit.Remaining);
        Assert.InRange(res.RateLimit.SecondsUntilReset, 25, 31);
        Assert.Same(res.RateLimit, client.RateLimit);

        await client.Projects.GetAsync("p1"); // no headers: the last known state is kept
        Assert.Equal(99, client.RateLimit!.Remaining);
    }

    [Fact]
    public async Task TimeoutsBecomeNetworkErrorsAndCancellationPropagates()
    {
        var slow = new DelayingHandler(TimeSpan.FromSeconds(5));
        using var slowClient = new MailerMineClient("k", new MailerMineClientOptions { BaseUrl = TestClients.BaseUrl, HttpClient = new HttpClient(slow), Timeout = TimeSpan.FromMilliseconds(50), MaxRetries = 0 });
        var ex = await Assert.ThrowsAsync<MailerMineException>(() => slowClient.Projects.ListAsync());
        Assert.Equal(0, ex.StatusCode);
        Assert.Contains("timed out", ex.Message);
        Assert.IsType<TimeoutException>(ex.InnerException);

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        using var patient = new MailerMineClient("k", new MailerMineClientOptions { BaseUrl = TestClients.BaseUrl, HttpClient = new HttpClient(slow), Timeout = TimeSpan.FromSeconds(30) });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => patient.Projects.ListAsync(cancellationToken: cts.Token));
    }

    private sealed class DelayingHandler(TimeSpan delay) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(delay, cancellationToken);
            return FakeApi.Respond(200, FakeApi.Ok(null));
        }
    }

    [Fact]
    public async Task PathParametersAreEscapedAndRequired()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await client.Contacts.GetAsync("a/b c");
        Assert.EndsWith("/contacts/a%2Fb%20c", new Uri(TestClients.BaseUrl + "/contacts/" + Uri.EscapeDataString("a/b c")).AbsoluteUri);
        Assert.Equal("/api/v1/contacts/a/b c", api.Last.Path); // the fake unescapes

        var ex = await Assert.ThrowsAsync<ValidationException>(() => client.Contacts.GetAsync(" "));
        Assert.Equal(422, ex.StatusCode);
        Assert.Equal(["The contact field is required."], ex.Errors["contact"]);
        Assert.Single(api.Requests);
    }

    [Fact]
    public void ConstructorValidatesOptionsAndReadsTheEnvironment()
    {
        var originalKey = Environment.GetEnvironmentVariable("MAILERMINE_API_KEY");
        var originalUrl = Environment.GetEnvironmentVariable("MAILERMINE_BASE_URL");
        try
        {
            Environment.SetEnvironmentVariable("MAILERMINE_API_KEY", null);
            Environment.SetEnvironmentVariable("MAILERMINE_BASE_URL", null);
            Assert.Throws<ArgumentException>(() => new MailerMineClient());
            Assert.Throws<ArgumentException>(() => new MailerMineClient("  "));
            Assert.Throws<ArgumentException>(() => new MailerMineClient("k", new() { BaseUrl = "not a url" }));
            Assert.Throws<ArgumentException>(() => new MailerMineClient("k", new() { BaseUrl = "ftp://x.test" }));
            Assert.Throws<ArgumentException>(() => new MailerMineClient("k", new() { Timeout = TimeSpan.Zero }));
            Assert.Throws<ArgumentException>(() => new MailerMineClient("k", new() { MaxRetries = -1 }));
            Assert.Throws<ArgumentException>(() => new MailerMineClient("k", new() { MaxRetryDelay = TimeSpan.FromSeconds(-1) }));
            Assert.Throws<ArgumentException>(() => new MailerMineClient("k", new() { UserAgent = " " }));

            using (var defaults = new MailerMineClient("k"))
            {
                Assert.Equal("https://mailermine.com/api/v1", defaults.BaseUrl);
            }
            using (var trimmed = new MailerMineClient("k", new() { BaseUrl = "http://localhost:8000/api/v1/" }))
            {
                Assert.Equal("http://localhost:8000/api/v1", trimmed.BaseUrl);
            }

            Environment.SetEnvironmentVariable("MAILERMINE_API_KEY", "env-key");
            Environment.SetEnvironmentVariable("MAILERMINE_BASE_URL", "http://localhost:9999/api/v1");
            using var fromEnv = new MailerMineClient();
            Assert.Equal("http://localhost:9999/api/v1", fromEnv.BaseUrl);
            Assert.Equal("env-key", fromEnv.ApiKey);
        }
        finally
        {
            Environment.SetEnvironmentVariable("MAILERMINE_API_KEY", originalKey);
            Environment.SetEnvironmentVariable("MAILERMINE_BASE_URL", originalUrl);
        }
    }

    [Fact]
    public async Task CustomUserAgentIsSent()
    {
        var api = new FakeApi();
        using var client = new MailerMineClient("k", new() { BaseUrl = TestClients.BaseUrl, HttpClient = new HttpClient(api), UserAgent = "my-app/2.0" });
        await client.Projects.ListAsync();
        Assert.Equal("my-app/2.0", api.Last.Header("User-Agent"));
    }

    [Fact]
    public async Task InvalidJsonBodiesFailClearly()
    {
        var api = new FakeApi().Enqueue(_ => FakeApi.Text(200, "<html>oops</html>", "text/html"));
        using var client = TestClients.Create(api);
        var ex = await Assert.ThrowsAsync<MailerMineException>(() => client.Projects.GetAsync("p1"));
        Assert.Contains("not valid JSON", ex.Message);
    }

    [Fact]
    public void RetryAfterParsesSecondsAndDates()
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        response.Headers.TryAddWithoutValidation("Retry-After", "1.5");
        Assert.Equal(TimeSpan.FromSeconds(1.5), Internal.Transport.ParseRetryAfter(response.Headers));

        var dated = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        dated.Headers.TryAddWithoutValidation("Retry-After", DateTimeOffset.UtcNow.AddSeconds(10).ToString("R"));
        Assert.InRange(Internal.Transport.ParseRetryAfter(dated.Headers)!.Value.TotalSeconds, 8, 10.5);

        Assert.Null(Internal.Transport.ParseRetryAfter(new HttpResponseMessage().Headers));
    }
}
