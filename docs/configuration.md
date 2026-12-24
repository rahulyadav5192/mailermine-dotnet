# Configuration

```csharp
using var client = new MailerMineClient(apiKey, new MailerMineClientOptions
{
    BaseUrl = "https://mailermine.com/api/v1",
    Timeout = TimeSpan.FromSeconds(10),
    MaxRetries = 3,
    MaxRetryDelay = TimeSpan.FromSeconds(10),
    UserAgent = "billing-service/2.1",
    HttpClient = httpClient,
});
```

| Option | Default | Notes |
|---|---|---|
| `apiKey` (constructor) | `MAILERMINE_API_KEY` | Required. `new MailerMineClient()` reads the environment. |
| `BaseUrl` | `MAILERMINE_BASE_URL`, then `https://mailermine.com/api/v1` | Must be an absolute `http(s)` URL; a trailing slash is removed. |
| `Timeout` | 30 seconds | Per attempt, not per call: a call that retries can take longer. |
| `MaxRetries` | 2 | `0` disables retries. |
| `MaxRetryDelay` | 30 seconds | The longest single wait. A 429 asking to wait longer is thrown as `RateLimitException`. |
| `UserAgent` | `mailermine-dotnet/1.3.0` | Identify your app in MailerMine's logs. |
| `HttpClient` | a new `HttpClient` | Bring your own for proxies, handlers or `IHttpClientFactory`. |

The constructor throws `ArgumentException` for a missing key, an invalid URL, a
non-positive timeout or a negative retry count.

## One client, many requests

`MailerMineClient` is thread-safe. Create one per API key and share it. It implements
`IDisposable`, and disposes only an `HttpClient` it created itself.

### Dependency injection

```csharp
builder.Services.AddHttpClient("mailermine");
builder.Services.AddSingleton(sp => new MailerMineClient(
    builder.Configuration["MailerMine:ApiKey"],
    new MailerMineClientOptions { HttpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient("mailermine") }));
```

Then inject `MailerMineClient` where you need it. When you pass an `HttpClient`, its own
`Timeout` should be at least the SDK's `Timeout` (the SDK enforces its timeout per
attempt itself).

## Cancellation

Every `...Async` method takes an optional `CancellationToken` as its last argument.
Cancelling it stops the call, including any retry wait, and throws
`OperationCanceledException`. A timeout is different: it throws `MailerMineException` with
`StatusCode == 0` and a `TimeoutException` inside.

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
await client.Emails.SendAsync(request, cancellationToken: cts.Token);
```

In ASP.NET Core, pass `HttpContext.RequestAborted`.

## Retries

See [Errors: retries](errors.md#retries). In short: 429 is always retried (within
`MaxRetryDelay`); 502/503/504 and network errors are retried only for requests that are
safe to repeat (GET, PUT, DELETE, and email sends, which carry an idempotency key).

## Testing your code

Pass an `HttpClient` built on your own `HttpMessageHandler` to return canned responses,
and set `MaxRetries = 0` so failures surface immediately. The SDK's own tests do exactly
this; see `tests/MailerMine.Tests/FakeApi.cs`.
