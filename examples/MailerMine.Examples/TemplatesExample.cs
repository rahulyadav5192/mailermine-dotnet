namespace MailerMine.Examples;

/// <summary>Creates a template, previews it with variables and sends an email from it.</summary>
public static class TemplatesExample
{
    public static async Task RunAsync(MailerMineClient client, TextWriter output)
    {
        var template = await client.Templates.CreateAsync(new CreateTemplateRequest
        {
            Name = "Welcome",
            Subject = "Welcome, {{first_name}}!",
            HtmlContent = "<p>Hi {{first_name}}, thanks for joining.</p>",
        });
        output.WriteLine($"Created template {template.Data.Id}");

        var preview = await client.Templates.PreviewAsync(template.Data.Id, new PreviewTemplateRequest
        {
            Variables = new() { ["first_name"] = "Ada" },
        });
        output.WriteLine($"Preview subject: {preview.Data.Subject}");

        var sent = await client.Emails.SendAsync(new SendEmailRequest
        {
            From = "Acme <hello@acme.com>",
            To = ["ada@example.com"],
            TemplateId = template.Data.Id,
            Variables = new() { ["first_name"] = "Ada" },
        });
        output.WriteLine($"Sent {sent.Data.Uuid}");
    }
}
