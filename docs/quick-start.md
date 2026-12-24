# Quick start

1. [Install the package](installation.md) and set `MAILERMINE_API_KEY`.
2. [Verify a sending domain](domains.md) (or use the domain your workspace came with).
3. Send:

```csharp
using MailerMine;

using var client = new MailerMineClient(); // reads MAILERMINE_API_KEY

try
{
    var sent = await client.Emails.SendAsync(new SendEmailRequest
    {
        From = "Acme <hello@mail.acme.com>",
        To = ["you@example.com"],
        Subject = "Hello from MailerMine",
        Html = "<p>It works.</p>",
        Text = "It works.",
    });
    Console.WriteLine($"Queued {sent.Data.Uuid}");
}
catch (ValidationException e)
{
    foreach (var (field, messages) in e.Errors)
    {
        Console.Error.WriteLine($"{field}: {string.Join(" ", messages)}");
    }
}
catch (MailerMineException e)
{
    Console.Error.WriteLine($"Failed ({e.StatusCode}): {e.Message}");
}
```

`SendAsync` returns once MailerMine has queued the email. To see what happened next:

```csharp
var id = sent.Data.Uuid;
Console.WriteLine((await client.Emails.GetAsync(id)).Data.Status); // queued, sent, delivered, ...
foreach (var evt in await client.Emails.EventsAsync(id))
{
    Console.WriteLine($"{evt.EventType} at {evt.OccurredAt}");
}
```

In production, receive these as [webhooks](webhooks.md) instead of polling.

Next: [Configuration](configuration.md) · [Sending email](sending-email.md)
