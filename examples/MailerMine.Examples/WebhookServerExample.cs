using System.Net;
using System.Text;

namespace MailerMine.Examples;

/// <summary>
/// Receives webhooks on http://localhost:8080/webhooks/mailermine with <see cref="HttpListener"/>,
/// verifies the signature and handles the event. Set MAILERMINE_WEBHOOK_SECRET.
/// (With ASP.NET Core, see docs/webhooks.md.)
/// </summary>
public static class WebhookServerExample
{
    /// <summary>Verifies and handles one delivery. Returns the HTTP status to answer with.</summary>
    public static int Handle(string body, Func<string, string?> header, string secret, TextWriter output)
    {
        if (!WebhookSignature.VerifyHeaders(body, header, secret))
        {
            return 401;
        }
        var evt = WebhookEventPayload.Parse(body);
        switch (evt.Type)
        {
            case WebhookEvents.EmailDelivered:
                output.WriteLine($"Delivered {evt.Email.Id} to {evt.Email.To}");
                break;
            case WebhookEvents.EmailBounced:
                output.WriteLine($"Bounced: {evt.Email.To}");
                break;
            default:
                output.WriteLine($"Received {evt.Type} ({evt.Id})");
                break;
        }
        return 200; // answer 2xx quickly; failed deliveries are retried
    }

    public static async Task RunAsync(TextWriter output, CancellationToken cancellationToken)
    {
        var secret = Environment.GetEnvironmentVariable("MAILERMINE_WEBHOOK_SECRET")
            ?? throw new InvalidOperationException("Set MAILERMINE_WEBHOOK_SECRET.");
        using var listener = new HttpListener();
        listener.Prefixes.Add("http://localhost:8080/webhooks/mailermine/");
        listener.Start();
        output.WriteLine("Listening on http://localhost:8080/webhooks/mailermine/");

        while (!cancellationToken.IsCancellationRequested)
        {
            var context = await listener.GetContextAsync().WaitAsync(cancellationToken);
            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var body = await reader.ReadToEndAsync(cancellationToken);
            context.Response.StatusCode = Handle(body, name => context.Request.Headers[name], secret, output);
            context.Response.Close();
        }
    }
}
