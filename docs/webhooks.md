# Webhooks

MailerMine POSTs a JSON event to your endpoint when an email is delivered, bounces, is
opened, and so on. Full receiver: [`WebhookServerExample.cs`](../examples/MailerMine.Examples/WebhookServerExample.cs).

## Create an endpoint

```csharp
var hook = (await client.Webhooks.CreateAsync(new CreateWebhookRequest
{
    Name = "Production",
    Url = "https://api.acme.com/webhooks/mailermine",
    SubscribedEvents = [WebhookEvents.EmailDelivered, WebhookEvents.EmailBounced, WebhookEvents.EmailComplained],
})).Data;
var secret = hook.SigningSecret; // shown only now and after RotateSecretAsync: store it
```

## Verify every request

Each delivery is signed with HMAC-SHA256 over `"{timestamp}.{raw body}"`, sent in the
`X-MailerMine-Signature` (`sha256=<hex>`) and `X-MailerMine-Timestamp` headers.
`WebhookSignature` needs no client.

### ASP.NET Core (minimal API)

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
    // evt.Id, evt.Type, evt.Email?.To, evt.Email?.Metadata, evt.Click?.Url
    return Results.NoContent();
});
```

### ASP.NET Core (controller)

```csharp
[HttpPost("webhooks/mailermine")]
public async Task<IActionResult> Receive()
{
    using var reader = new StreamReader(Request.Body);
    var body = await reader.ReadToEndAsync();
    return WebhookSignature.VerifyHeaders(body, name => Request.Headers[name], _secret)
        ? NoContent()
        : Unauthorized();
}
```

Read the body as a string (don't bind it to a model) so the bytes are exactly what was
signed.

### Rules

- Verify the **raw** bytes. Decoding and re-encoding the JSON changes it and breaks the
  signature.
- Signatures older than 5 minutes are rejected (replay protection). Pass a tolerance to
  change it: `VerifyHeaders(body, lookup, secret, TimeSpan.FromMinutes(10))`;
  `TimeSpan.Zero` disables the check.
- `WebhookSignature.Verify(body, signature, secret, timestamp)` takes the values directly;
  a `VerifyHeaders` overload takes any `IEnumerable<KeyValuePair<string, string>>`.
- Legacy `X-Relay-Signature` / `X-Relay-Timestamp` headers are still accepted.
- `client.Webhooks.Verify(...)` and `VerifyHeaders(...)` do the same as the static methods.

## Respond fast, deduplicate

Return a 2xx within a few seconds and do slow work in the background. Failed deliveries
(non-2xx or timeout) are retried after 60s, 5m, 15m, 30m and 1h: up to six attempts.
Every attempt carries the same event, so **deduplicate on `evt.Id`**.

## Events

`WebhookEvents` constants (`WebhookEvents.All` lists them):

| Email | Campaign | Other |
|---|---|---|
| `email.queued`, `email.sent`, `email.delivered`, `email.delivery_delayed`, `email.failed`, `email.bounced`, `email.complained`, `email.opened`, `email.clicked`, `email.suppressed`, `email.unsubscribed` | `campaign.created`, `campaign.scheduled`, `campaign.started`, `campaign.completed` | `contact.created`, `contact.updated`, `contact.deleted`, `domain.verified`, `project.created`, `api_key.created`, `test.webhook` |

## Manage endpoints and deliveries

```csharp
await client.Webhooks.TestAsync(id, new TestWebhookRequest { EventType = "email.delivered" });
await client.Webhooks.DisableAsync(id);
await client.Webhooks.EnableAsync(id);
await client.Webhooks.RotateSecretAsync(id); // returns the new SigningSecret

foreach (var d in await client.Webhooks.FailuresAsync(id, new ListWebhookDeliveriesParams { PerPage = 50 }))
{
    Console.WriteLine($"{d.Id} {d.EventType} {d.HttpStatus} {d.Attempt}");
}
await client.Webhooks.RetryAsync(deliveryId); // one delivery

// Re-send everything that failed during an outage:
await client.Webhooks.ReplayAsync(id, new ReplayWebhookRequest { FailedOnly = true, From = "2026-12-24T00:00:00Z" });
```
