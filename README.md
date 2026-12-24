# MailerMine .NET SDK

Official .NET SDK for [MailerMine](https://mailermine.com): send transactional email, run
campaigns, manage contacts and domains, and read analytics.

[![CI](https://github.com/rahulyadav5192/mailermine-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/rahulyadav5192/mailermine-dotnet/actions/workflows/ci.yml)
[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

Same 18 resources and 174 methods as the [Node](https://github.com/rahulyadav5192/mailermine-node),
[Python](https://github.com/rahulyadav5192/mailermine-sdk-python),
[PHP](https://github.com/rahulyadav5192/mailermine-laravel-sdk),
[Go](https://github.com/rahulyadav5192/mailermine-go),
[Ruby](https://github.com/rahulyadav5192/mailermine-ruby) and
[Java](https://github.com/rahulyadav5192/mailermine-java) SDKs. Targets .NET 8 and later,
async throughout, no dependencies beyond the base class library.

**Documentation:** [guides](docs/README.md) · [API reference](docs/reference.md) ·
[examples](examples/MailerMine.Examples) · [HTTP API](https://mailermine.com/developers/docs)

## Installation

```bash
dotnet add package MailerMine
```

Requires .NET 8 or later. See [installation](docs/installation.md) for building from source.

## Quick start

```csharp
using MailerMine;

using var client = new MailerMineClient(); // reads MAILERMINE_API_KEY

var sent = await client.Emails.SendAsync(new SendEmailRequest
{
    From = "Acme <hello@acme.com>",
    To = ["user@example.com"],
    Subject = "Welcome to Acme",
    Html = "<p>Thanks for signing up.</p>",
    Text = "Thanks for signing up.",
});

Console.WriteLine($"{sent.Data.Uuid} {sent.Data.Status}");
```

## Configuration

```csharp
using var client = new MailerMineClient(apiKey, new MailerMineClientOptions
{
    BaseUrl = "https://mailermine.com/api/v1",  // default: MAILERMINE_BASE_URL, then production
    Timeout = TimeSpan.FromSeconds(10),         // per attempt, default 30s
    MaxRetries = 3,                             // default 2; 0 disables
    MaxRetryDelay = TimeSpan.FromSeconds(10),   // default 30s
    UserAgent = "my-app/1.0",
    HttpClient = httpClient,                    // e.g. from IHttpClientFactory
});
```

The constructor throws `ArgumentException` for a missing API key or an invalid option.
The client is thread-safe: create one and share it (register it as a singleton). Every
method takes an optional `CancellationToken`.

## Sending email

```csharp
await client.Emails.SendAsync(new SendEmailRequest
{
    From = "Acme <billing@acme.com>",
    To = ["user@example.com"],
    Cc = ["team@acme.com"],
    ReplyTo = "support@acme.com",
    Subject = "Your invoice",
    Html = "<p>Invoice attached.</p>",
    Tags = ["billing"],
    Metadata = new() { ["invoice_id"] = "inv_42" },
    Tracking = new SendEmailRequestTracking { Opens = false },
    Attachments =
    [
        new SendEmailRequestAttachmentsItem { Filename = "invoice.pdf", Content = Convert.ToBase64String(pdfBytes) },
    ],
});
```

Send with a template instead of inline content by setting `TemplateId` and `Variables`.

### Idempotency

Every send carries an `Idempotency-Key`. Without one the SDK generates a UUID and reuses
it across its own retries, so a retry never delivers twice. Pass your own key to make
retries from your code safe as well:

```csharp
await client.Emails.SendAsync(request, new SendOptions { IdempotencyKey = "order-1042-receipt" });
```

## Resources

| Property | Examples |
|---|---|
| `Emails` | `SendAsync`, `ListAsync`, `GetAsync`, `EventsAsync` |
| `Domains` | `CreateAsync`, `VerifyAsync`, `DnsRecordsAsync`, `StatusAsync` |
| `Templates` | `CreateAsync`, `PreviewAsync`, `DuplicateAsync`, `TestAsync` |
| `Contacts` | `CreateAsync`, `UpsertAsync`, `SearchAsync`, `IdentifyAsync`, `SubscribeAsync` |
| `Lists`, `Segments`, `Tags`, `Audiences` | membership, rule previews, bulk tagging |
| `Campaigns` | `CreateAsync`, `SetSubjectAsync`, `ScheduleAsync`, `SendNowAsync`, `PauseAsync`, `AnalyticsAsync` |
| `Analytics` | `OverviewAsync`, `UsageAsync`, `EngagementAsync`, `OpensAsync` (filter by date or campaign) |
| `Events`, `Messages` | delivery logs and per-message timelines |
| `Webhooks` | endpoints, deliveries, `ReplayAsync`, `RetryAsync`, `RotateSecretAsync`, `VerifyHeaders` |
| `Suppressions` | `AddAsync`, `RemoveAsync`, `CheckAsync` |
| `Imports`, `Exports` | CSV upload and download |
| `Projects`, `ApiKeys` | workspace administration |

Request and response classes (`SendEmailRequest`, `ContactResource`, `CampaignResource`, …)
are generated from the API's OpenAPI spec. Decoding is lenient: unknown fields are
ignored and a field with an unexpected type is skipped rather than failing the call, so a
newer API never breaks an older SDK. `Raw` holds the undecoded body for fields this
version does not model.

### Lists and pagination

```csharp
var page = await client.Contacts.ListAsync(new ListContactsParams { Status = "active", PerPage = 50, Page = 1 });
foreach (var contact in page)
{
    Console.WriteLine(contact.Email);
}
if (page.Pagination.HasNextPage) { /* fetch page 2 */ }
```

## Errors

Every API failure throws a `MailerMineException` or one of its subclasses:

| Status | Exception |
|---|---|
| 401 | `AuthenticationException` |
| 403 with `errors.scope` | `MissingScopeException` (derives from `PlanException`) |
| 403 | `PlanException` |
| 404 | `NotFoundException` |
| 422 | `ValidationException` (`Errors`: field to messages) |
| 429 | `RateLimitException` (`RetryAfter`) |
| network failure, timeout | `MailerMineException` with `StatusCode == 0` and the inner exception |

```csharp
try
{
    await client.Emails.SendAsync(request);
}
catch (ValidationException e)
{
    Console.WriteLine(string.Join(", ", e.Errors["to"]));
}
catch (MailerMineException e) when (e.IsRetryable)
{
    // 429 or 5xx: try again later
}
```

Invalid arguments caught before a request is sent (an empty contact id list, an invalid
email in `Suppressions.CheckAsync`) throw `ArgumentException`. Cancelling the token throws
`OperationCanceledException`, as usual.

## Retries and rate limits

The SDK retries 429 responses (honouring `Retry-After`, unless it exceeds
`MaxRetryDelay`) and, for requests that are safe to repeat (GET, PUT, DELETE, or any
request with an `Idempotency-Key`), 502/503/504 and network errors. Backoff is exponential
with jitter.

```csharp
if (client.RateLimit is { } info) // latest X-RateLimit-* state
{
    Console.WriteLine($"{info.Remaining} of {info.Limit} left; resets in {info.SecondsUntilReset}s");
}
```

## Webhooks

Verify signatures against the **raw** request body. In ASP.NET Core:

```csharp
app.MapPost("/webhooks/mailermine", async (HttpRequest request) =>
{
    using var reader = new StreamReader(request.Body);
    var body = await reader.ReadToEndAsync();
    if (!WebhookSignature.VerifyHeaders(body, name => request.Headers[name], secret))
    {
        return Results.Unauthorized();
    }
    var evt = WebhookEventPayload.Parse(body);
    if (evt.Type == WebhookEvents.EmailBounced)
    {
        // suppress the address in your app
    }
    return Results.NoContent();
});
```

Signatures older than five minutes are rejected; pass a `TimeSpan` tolerance to change
that (`TimeSpan.Zero` disables the age check). More in [docs/webhooks.md](docs/webhooks.md).

## API key scopes

```csharp
await client.ApiKeys.CreateAsync(projectId, new CreateApiKeyRequest
{
    Name = "Transactional mailer",
    Scopes = [.. Scopes.PresetSendingOnly],
});
```

Constants: `Scopes.EmailsSend`, `Scopes.DomainsRead`, … `Scopes.Admin`; presets
`PresetSendingOnly`, `PresetSendingAndLogs`, `PresetMarketing`.

## Documentation and examples

| Guide | |
|---|---|
| [Quick start](docs/quick-start.md) | first email in five minutes |
| [Configuration](docs/configuration.md) | options, dependency injection, `IHttpClientFactory`, cancellation |
| [Sending email](docs/sending-email.md) | templates, attachments, tracking, idempotency |
| [Domains](docs/domains.md) · [Templates](docs/templates.md) | setup |
| [Contacts and audiences](docs/contacts.md) | lists, tags, segments, CSV import/export |
| [Campaigns](docs/campaigns.md) · [Analytics and logs](docs/analytics.md) | marketing |
| [Webhooks](docs/webhooks.md) · [Suppressions](docs/suppressions.md) | events and deliverability |
| [Projects and API keys](docs/api-keys.md) · [Errors](docs/errors.md) · [Troubleshooting](docs/troubleshooting.md) | operations |

Runnable examples in [`examples/MailerMine.Examples`](examples/MailerMine.Examples):
`send-email`, `templates`, `domains`, `contacts`, `campaign`, `analytics`,
`webhook-server`, `errors`, `import-export`, `api-keys`. Run one with
`MAILERMINE_API_KEY=... dotnet run --project examples/MailerMine.Examples -- send-email`.
The test suite runs each one against a fake API.

## Development

```bash
python3 scripts/generate.py     # regenerate src/MailerMine/Generated from openapi.json
dotnet build -c Release         # warnings are errors
dotnet test                     # net8.0 and net10.0
```

The files in `src/MailerMine/Generated/` are generated from `openapi.json`; never edit
them by hand. See [CONTRIBUTING.md](CONTRIBUTING.md) for the checks and the release
process. Report security issues as described in [SECURITY.md](SECURITY.md).

## License

MIT
