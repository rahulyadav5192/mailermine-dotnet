# Errors

Every failed API call throws `MailerMineException` or a subclass. Full example:
[`ErrorsExample.cs`](../examples/MailerMine.Examples/ErrorsExample.cs).

| Status | Exception | Extra |
|---|---|---|
| 401 | `AuthenticationException` | |
| 403 with `errors.scope` | `MissingScopeException` (derives from `PlanException`) | `MissingScopes` |
| 403 | `PlanException` | |
| 404 | `NotFoundException` | |
| 422 | `ValidationException` | `Errors`: field name to messages |
| 429 | `RateLimitException` | `RetryAfter` in seconds, or null |
| other 4xx/5xx | `MailerMineException` | |
| network failure, timeout | `MailerMineException` with `StatusCode == 0` | `InnerException` |

Every exception has `StatusCode`, `Message` (the API's `message`, then its `error`, then
the HTTP reason phrase), `Body` (the JSON body as a `JsonNode`, or the raw text as a JSON
string), `RateLimit` and `IsRetryable` (true for 429 and 5xx).

```csharp
try
{
    await client.Emails.SendAsync(request);
}
catch (ValidationException e)
{
    foreach (var (field, messages) in e.Errors)
    {
        Console.WriteLine($"{field}: {string.Join(" ", messages)}");
    }
}
catch (MissingScopeException e)
{
    Console.WriteLine($"Key needs {string.Join(", ", e.MissingScopes)}");
}
catch (RateLimitException e)
{
    Console.WriteLine($"Retry in {e.RetryAfter}s");
}
catch (MailerMineException e) when (e.StatusCode == 0)
{
    Console.WriteLine($"Network problem: {e.InnerException?.Message}");
}
catch (MailerMineException e) when (e.IsRetryable)
{
    // queue it for later
}
```

Arguments the SDK can check itself throw `ArgumentException` before any request: an empty
contact id list, an idempotency key over 255 characters, a template test without a
recipient, an audience source other than `list`/`segment`, an invalid address in
`Suppressions.CheckAsync`. A missing path id (null or blank) throws a
`ValidationException` (422) with `"The <field> field is required."`, matching what the API
would say. A cancelled `CancellationToken` throws `OperationCanceledException`.

## Retries

The SDK retries automatically, up to `MaxRetries` (default 2) extra attempts:

- **429**: always retried, waiting for `Retry-After` (seconds or an HTTP date). If it asks
  for longer than `MaxRetryDelay` the SDK throws `RateLimitException` instead of waiting.
- **502, 503, 504 and network errors**: retried only when repeating is safe: GET, HEAD,
  OPTIONS, PUT, DELETE, or a request with an `Idempotency-Key` (every email send has one).
  A failed `Contacts.CreateAsync` is not retried, so it never creates a contact twice.
- Backoff is 500 ms × 2ⁿ plus up to 250 ms of jitter, capped at `MaxRetryDelay`.

## Rate limits

```csharp
if (client.RateLimit is { Remaining: < 10 } info) // from the latest response with X-RateLimit-* headers
{
    await Task.Delay(TimeSpan.FromSeconds(info.SecondsUntilReset));
}
```

Each `Response<T>`, `Collection<T>` and exception also carries the rate-limit state of its
own response.
