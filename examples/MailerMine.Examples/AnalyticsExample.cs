using MailerMine.Resources;

namespace MailerMine.Examples;

/// <summary>Reads delivery and engagement analytics for the last 30 days.</summary>
public static class AnalyticsExample
{
    public static async Task RunAsync(MailerMineClient client, TextWriter output)
    {
        var range = new AnalyticsFilters
        {
            From = DateTime.UtcNow.AddDays(-30).ToString("yyyy-MM-dd"),
            To = DateTime.UtcNow.ToString("yyyy-MM-dd"),
        };

        var messages = await client.Analytics.MessagesAsync(range);
        output.WriteLine($"Sent {messages.Data.Totals.Sent}, delivered {messages.Data.Totals.Delivered}");

        var engagement = await client.Analytics.EngagementAsync(range);
        output.WriteLine($"Open rate {engagement.Data.OpenRate:P1}, click rate {engagement.Data.Ctr:P1}");

        // Untyped slices are JsonObjects keyed by the API's field names.
        var bounces = await client.Analytics.BouncesAsync(range);
        output.WriteLine($"Bounced: {bounces.Data["bounced"]}");
    }
}
