using MailerMine.Resources;

namespace MailerMine.Examples;

/// <summary>Creates a campaign for a segment, validates it and schedules it.</summary>
public static class CampaignExample
{
    public static async Task RunAsync(MailerMineClient client, TextWriter output)
    {
        var segment = await client.Segments.CreateAsync(new CreateSegmentRequest
        {
            Name = "Active subscribers",
            Rules = new CreateSegmentRequestRules
            {
                Logic = "and",
                Rules = [new CreateSegmentRequestRulesRulesItem { Field = "status", Operator = "equals", Value = "active" }],
            },
        });

        var campaign = await client.Campaigns.CreateAsync(new UpdateCampaignRequest
        {
            Name = "December newsletter",
            Subject = "What's new in December",
            FromEmail = "news@acme.com",
            FromName = "Acme",
            TemplateUuid = "tmpl_123",
            SegmentUuid = segment.Data.Id,
        });
        output.WriteLine($"Campaign {campaign.Data.Uuid} is {campaign.Data.Status}");

        var count = await client.Campaigns.RecipientCountAsync(campaign.Data.Uuid);
        output.WriteLine($"Will reach {count.Data.Count} contacts");

        var validation = await client.Campaigns.ValidateAsync(campaign.Data.Uuid);
        output.WriteLine($"Ready to send: {validation.Data.Valid}");

        await client.Campaigns.ScheduleAsync(campaign.Data.Uuid, new ScheduleCampaignParams
        {
            ScheduledAt = DateTimeOffset.UtcNow.AddDays(1),
            Timezone = "Europe/London",
        });
        output.WriteLine("Scheduled for tomorrow");
    }
}
