using System.Text.Json.Nodes;

namespace MailerMine.Tests;

public class ErrorTests
{
    private static async Task<MailerMineException> Fail(int status, JsonNode? body, Action<HttpResponseMessage>? configure = null)
    {
        var api = new FakeApi().Enqueue(status, body, configure);
        using var client = TestClients.Create(api);
        return await Assert.ThrowsAnyAsync<MailerMineException>(() => client.Domains.ListAsync());
    }

    [Fact]
    public async Task MapsStatusCodesToTypes()
    {
        Assert.IsType<AuthenticationException>(await Fail(401, new JsonObject { ["message"] = "Unauthenticated." }));
        Assert.IsType<PlanException>(await Fail(403, new JsonObject { ["message"] = "Upgrade required." }));
        Assert.IsType<NotFoundException>(await Fail(404, new JsonObject { ["message"] = "Not found." }));
        Assert.IsType<RateLimitException>(await Fail(429, new JsonObject { ["message"] = "Too many." }));
        var server = await Fail(500, new JsonObject { ["message"] = "Boom" });
        Assert.Equal(typeof(MailerMineException), server.GetType());
        Assert.True(server.IsRetryable);
        Assert.Equal("Boom", server.Message);
    }

    [Fact]
    public async Task MissingScopeIsAPlanException()
    {
        var ex = await Fail(403, new JsonObject
        {
            ["message"] = "This API key is missing the domains.read scope.",
            ["errors"] = new JsonObject { ["scope"] = new JsonArray("domains.read") },
        });
        var scope = Assert.IsType<MissingScopeException>(ex);
        Assert.IsAssignableFrom<PlanException>(scope);
        Assert.Equal(["domains.read"], scope.MissingScopes);

        var single = Assert.IsType<MissingScopeException>(await Fail(403, new JsonObject { ["errors"] = new JsonObject { ["scope"] = "emails.send" } }));
        Assert.Equal(["emails.send"], single.MissingScopes);
    }

    [Fact]
    public async Task ValidationErrorsAreExposed()
    {
        var ex = Assert.IsType<ValidationException>(await Fail(422, new JsonObject
        {
            ["message"] = "The given data was invalid.",
            ["errors"] = new JsonObject { ["to"] = new JsonArray("The to field is required."), ["from"] = "bad" },
        }));
        Assert.Equal(422, ex.StatusCode);
        Assert.False(ex.IsRetryable);
        Assert.Equal(["The to field is required."], ex.Errors["to"]);
        Assert.Equal(["bad"], ex.Errors["from"]);
        Assert.Equal("The given data was invalid.", (string?)ex.Body!["message"]);
    }

    [Fact]
    public async Task FallsBackToTheErrorKeyThenTheReasonPhrase()
    {
        Assert.Equal("legacy", (await Fail(400, new JsonObject { ["error"] = "legacy" })).Message);
        Assert.Equal("Bad Request", (await Fail(400, null)).Message);
    }

    [Fact]
    public async Task NonJsonBodiesAreKeptAsText()
    {
        var api = new FakeApi().Enqueue(_ => FakeApi.Text(502, "Bad gateway from proxy"));
        using var client = TestClients.Create(api);
        var ex = await Assert.ThrowsAsync<MailerMineException>(() => client.Contacts.CreateAsync(new CreateContactRequest { Email = "a@b.co" }));
        Assert.Equal(502, ex.StatusCode);
        Assert.Equal("Bad gateway from proxy", ex.Body!.GetValue<string>());
    }

    [Fact]
    public async Task ErrorResponsesCarryRateLimitState()
    {
        var ex = await Fail(429, new JsonObject { ["message"] = "Too many." }, r =>
        {
            r.Headers.TryAddWithoutValidation("X-RateLimit-Limit", "10");
            r.Headers.TryAddWithoutValidation("X-RateLimit-Remaining", "0");
        });
        Assert.Equal(0, ex.RateLimit!.Remaining);
        Assert.Null(((RateLimitException)ex).RetryAfter);
    }
}
