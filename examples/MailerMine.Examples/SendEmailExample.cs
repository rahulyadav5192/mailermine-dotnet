namespace MailerMine.Examples;

/// <summary>Sends a transactional email with a tag, metadata, an attachment and an idempotency key.</summary>
public static class SendEmailExample
{
    public static async Task RunAsync(MailerMineClient client, TextWriter output)
    {
        var sent = await client.Emails.SendAsync(
            new SendEmailRequest
            {
                From = "Acme <hello@acme.com>",
                To = ["user@example.com"],
                Subject = "Your receipt",
                Html = "<h1>Thanks for your order</h1>",
                Text = "Thanks for your order",
                Tags = ["receipt"],
                Metadata = new() { ["order_id"] = "ord_123" },
                Attachments =
                [
                    new SendEmailRequestAttachmentsItem
                    {
                        Filename = "receipt.txt",
                        Content = Convert.ToBase64String("Order ord_123: paid"u8.ToArray()),
                    },
                ],
            },
            // The same key on a retry from your code never sends a second email.
            new Resources.SendOptions { IdempotencyKey = "receipt-ord_123" });

        output.WriteLine($"Queued {sent.Data.Uuid} ({sent.Data.Status})");

        var log = await client.Emails.GetAsync(sent.Data.Uuid);
        output.WriteLine($"Delivery status: {log.Data.Status}");
    }
}
