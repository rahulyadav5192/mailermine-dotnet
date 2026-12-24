# Sending email

`client.Emails.SendAsync` queues one email. It returns as soon as MailerMine accepts it;
delivery happens in the background. Full example:
[`SendEmailExample.cs`](../examples/MailerMine.Examples/SendEmailExample.cs).

```csharp
var res = await client.Emails.SendAsync(new SendEmailRequest
{
    From = "Acme <hello@acme.com>",
    To = ["ada@example.com"],
    Cc = ["accounts@example.com"],
    Bcc = ["archive@acme.com"],
    ReplyTo = "support@acme.com",
    Subject = "Your invoice",
    Html = "<p>Your invoice is attached.</p>",
    Text = "Your invoice is attached.",
    Tags = ["billing", "invoice"],
    Metadata = new() { ["invoice_id"] = "inv_42", ["customer_id"] = 1042 },
    Headers = new() { ["X-Entity-Ref-ID"] = "inv_42" },
});
Console.WriteLine($"{res.Data.Uuid} {res.Data.Status}");
```

| Property | Notes |
|---|---|
| `From` | `"Name <email@domain>"` or `"email@domain"`. The domain must be verified. |
| `To`, `Cc`, `Bcc` | One or more addresses. |
| `Subject`, `Html`, `Text` | Required unless you send a template. Always include `Text`: it helps deliverability. |
| `ReplyTo` | Where replies go. |
| `Tags` | Labels you can filter logs and analytics by. |
| `Metadata` | Your own key/values. Returned in logs and in every webhook for this email. |
| `Headers` | Custom headers. Needs the custom-headers capability on your plan. |
| `Tracking` | Per-email open/click tracking override, below. |
| `Attachments` | Base64 content, below. |
| `TemplateId`, `Variables` | Send a stored template instead of `Subject`/`Html`/`Text`. |

## Templates

```csharp
await client.Emails.SendAsync(new SendEmailRequest
{
    From = "Acme <hello@acme.com>",
    To = ["ada@example.com"],
    TemplateId = "tmpl_uuid",
    Variables = new() { ["first_name"] = "Ada", ["reset_url"] = "https://acme.com/r/abc" },
});
```

See [Templates](templates.md) to create and preview them.

## Attachments

```csharp
var pdf = await File.ReadAllBytesAsync("invoice.pdf");
request.Attachments =
[
    new SendEmailRequestAttachmentsItem
    {
        Filename = "invoice.pdf",
        Content = Convert.ToBase64String(pdf),
        ContentType = "application/pdf", // optional; guessed from the extension
    },
];
```

Attachment count and size limits depend on your plan; going over throws a
`ValidationException`.

## Open and click tracking

Tracking defaults to your project settings. Override it for one email, for example to keep
a password-reset link untracked:

```csharp
request.Tracking = new SendEmailRequestTracking { Opens = false, Clicks = false };
```

## Idempotency

Every `SendAsync` carries an `Idempotency-Key` header. If you don't pass one, the SDK
generates a UUID and **reuses it for its own retries**, so a timeout followed by a retry
never sends twice.

Your own retries (a job queue re-running a task, a user double-clicking) are a different
call, so pass a key derived from the thing you're sending:

```csharp
await client.Emails.SendAsync(request, new SendOptions { IdempotencyKey = "order-1042-receipt" });
```

How the API treats a repeated key (per project, for 24 hours):

- Same key, same body: the original response is returned again and no second email is sent.
- Same key, different body: rejected with a `ValidationException` (422).
- Same key while the first request is still running: a 409 `MailerMineException`.

Keys must be 1 to 255 characters; anything else throws `ArgumentException` before the
request is sent.

## Delivery status

`SendAsync` tells you the email was accepted, not delivered. To follow it:

```csharp
var entry = await client.Emails.GetAsync(res.Data.Uuid);      // entry.Data.Status
foreach (var e in await client.Emails.EventsAsync(res.Data.Uuid)) // queued → sent → delivered → opened ...
{
    Console.WriteLine($"{e.EventType} {e.OccurredAt}");
}
```

Statuses are `MessageStatus` constants: `Queued`, `Held` (anti-abuse review), `Sending`,
`Sent`, `Delivered`, `Deferred`, `Bounced`, `Complained`, `Rejected`, `Failed`. Opens and
clicks are events, not statuses. In production, use [webhooks](webhooks.md) rather than polling.

## Listing sent email

```csharp
var logs = await client.Emails.ListAsync(new ListMessagesParams
{
    Status = "bounced", From = "2026-12-01", To = "2026-12-24", PerPage = 50,
});
```

More filters and search: [Analytics and logs](analytics.md#delivery-logs).
