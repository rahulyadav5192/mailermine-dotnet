# Campaigns

A campaign sends one template to an audience, now or at a scheduled time. Full example:
[`CampaignExample.cs`](../examples/MailerMine.Examples/CampaignExample.cs).

Statuses (`CampaignStatus`): `draft`, `ready`, `scheduled`, `sending`, `paused`,
`completed`, `cancelled`, `failed`, `archived`.

## Build

```csharp
var c = (await client.Campaigns.CreateAsync(new UpdateCampaignRequest
{
    Name = "December newsletter",
    Subject = "What's new in December",
    PreviewText = "Three features and a discount",
    FromName = "Acme",
    FromEmail = "news@acme.com",
    ReplyTo = "hello@acme.com",
    TemplateUuid = templateId,
    SegmentUuid = segmentId,
})).Data;
var id = c.Uuid;
```

`CreateAsync` creates the draft with the name and then applies the other fields, so it
makes two requests (one when only the name is set). Each field also has a helper:

```csharp
await client.Campaigns.SetSubjectAsync(id, "New subject");
await client.Campaigns.SetSenderAsync(id, "news@acme.com", "Acme");
await client.Campaigns.SetReplyToAsync(id, "hello@acme.com");   // null clears it
await client.Campaigns.SetPreheaderAsync(id, null);
await client.Campaigns.SetTemplateAsync(id, templateId);
await client.Campaigns.AddSegmentAsync(id, segmentId);          // or AddAudienceAsync
await client.Campaigns.RemoveSegmentAsync(id);
```

## Check before sending

```csharp
var count = (await client.Campaigns.RecipientCountAsync(id)).Data; // Count, SubscribedCount, SuppressedCount...
await client.Campaigns.PreviewRecipientsAsync(id);
var render = (await client.Campaigns.PreviewAsync(id)).Data;       // rendered subject, HTML, text
var check = (await client.Campaigns.ValidateAsync(id)).Data;
if (!check.Valid)
{
    Console.WriteLine($"{check.Errors.Count} errors, {check.Warnings.Count} warnings");
}
await client.Campaigns.MarkReadyAsync(id);
```

## Send or schedule

```csharp
await client.Campaigns.SendAsync(id); // now
await client.Campaigns.ScheduleAsync(id, new ScheduleCampaignParams
{
    ScheduledAt = new DateTimeOffset(2026, 12, 27, 9, 0, 0, TimeSpan.Zero),
    Timezone = "Europe/London", // default UTC
});
await client.Campaigns.RescheduleAsync(id, new ScheduleCampaignParams { ScheduledAt = later });
await client.Campaigns.UnscheduleAsync(id);      // clears the schedule
await client.Campaigns.SendNowAsync(id);         // schedule for immediate send
await client.Campaigns.CancelScheduleAsync(id);
```

`ScheduledAt` is sent in UTC (`yyyy-MM-ddTHH:mm:ssZ`).

## Control a running campaign

```csharp
await client.Campaigns.PauseAsync(id);
await client.Campaigns.ResumeAsync(id);
await client.Campaigns.CancelAsync(id);
var progress = (await client.Campaigns.ProgressAsync(id)).Data; // QueuedCount, SentCount, CompletionPercentage
```

## Measure

```csharp
var stats = (await client.Campaigns.AnalyticsAsync(id)).Data;
Console.WriteLine($"{stats.Delivered} delivered, {stats.OpenRate:F1}% opened, {stats.ClickRate:F1}% clicked, {stats.BounceRate:F2}% bounced");

await client.Campaigns.LinksAsync(id);                                                     // per-link clicks
await client.Campaigns.RecipientsAsync(id, new CampaignRecipientsParams { Status = "bounced" });
await client.Campaigns.TimelineAsync(id);
var status = (await client.Campaigns.StatusAsync(id)).Data;                                // uuid, status, scheduled_at, ...
```

`OpensAsync`, `ClicksAsync`, `BouncesAsync`, `ComplaintsAsync`, `UnsubscribesAsync`,
`DeliveriesAsync` and `DeliveryAsync` each return one slice of the analytics as a
`JsonObject` keyed by the API's snake_case names (for example `opened`, `unique_opens`,
`open_rate`).

## Housekeeping

```csharp
await client.Campaigns.DuplicateAsync(id, new DuplicateCampaignRequest { IncludeSchedule = false });
await client.Campaigns.ArchiveAsync(id);  // status becomes "archived"
await client.Campaigns.DeleteAsync(id);   // moves it to the trash
await client.Campaigns.RestoreAsync(id);  // brings a deleted campaign back
```
