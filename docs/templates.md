# Templates

Templates keep your email content out of your code. Placeholders such as `{{first_name}}`
are filled from `Variables` when you send. Full example:
[`TemplatesExample.cs`](../examples/MailerMine.Examples/TemplatesExample.cs).

## Create

```csharp
var tpl = (await client.Templates.CreateAsync(new CreateTemplateRequest
{
    Name = "Password reset",
    Subject = "Reset your password, {{first_name}}",
    Html = "<p>Hi {{first_name}}, <a href=\"{{reset_url}}\">reset it here</a>.</p>",
    Text = "Hi {{first_name}}, reset it here: {{reset_url}}",
    Tags = ["auth"],
})).Data;
```

## Preview and test

```csharp
var vars = new Dictionary<string, object?> { ["first_name"] = "Ada", ["reset_url"] = "https://acme.com/r/abc" };

var preview = (await client.Templates.PreviewAsync(tpl.Id, new PreviewTemplateRequest { Variables = vars })).Data;
Console.WriteLine($"{preview.Subject}\n{preview.Html}");

// Sends a real test email. To falls back to Email; one of them is required.
await client.Templates.TestAsync(tpl.Id, new TestTemplateRequest { To = "qa@acme.com", Variables = vars });
```

## Send

```csharp
await client.Emails.SendAsync(new SendEmailRequest
{
    From = "Acme <security@acme.com>",
    To = ["ada@example.com"],
    TemplateId = tpl.Id,
    Variables = vars,
});
```

## Manage

```csharp
await client.Templates.ListAsync(new ListTemplatesParams { Search = "reset" });
await client.Templates.GetAsync(id);
await client.Templates.UpdateAsync(id, new UpdateTemplateRequest { Subject = "New subject" });
await client.Templates.DuplicateAsync(id, new DuplicateTemplateRequest { Name = "Password reset v2" });
await client.Templates.DeleteAsync(id);
```
