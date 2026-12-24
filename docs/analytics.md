# Analytics and logs

Full example: [`AnalyticsExample.cs`](../examples/MailerMine.Examples/AnalyticsExample.cs).

## Account analytics

Every method takes an optional `AnalyticsFilters`:

```csharp
var f = new AnalyticsFilters { From = "2026-12-01", To = "2026-12-24" }; // YYYY-MM-DD
```

| Method | Returns |
|---|---|
| `MessagesAsync(f)` | `AnalyticsMessages`: totals (sent, delivered, opened, clicked, bounced, complained), by status, daily |
| `EngagementAsync(f)` | `AnalyticsEngagement`: open/click counts and rates, by tracking domain |
| `CampaignsAsync(f)` | per-campaign performance |
| `DomainsAsync(f)` | per sending domain |
| `ProjectsAsync(f)` | per project |
| `ProvidersAsync(f)` | per delivery provider |
| `OverviewAsync(f)` | dashboard summary as `JsonObject` |
| `DeliveriesAsync`, `OpensAsync`, `ClicksAsync`, `BouncesAsync`, `ComplaintsAsync`, `UnsubscribesAsync`, `UsageAsync` | one slice each, as `JsonObject` |
| `ActivityAsync(f)` | recent events, as a `Collection<JsonObject>` |

Set `Campaign` to narrow a slice to one campaign; the SDK then reads that campaign's
analytics:

```csharp
await client.Analytics.OpensAsync(new AnalyticsFilters { Campaign = campaignId });
```

`UnsubscribesAsync` without a campaign lists `email.unsubscribed` events (100 per page, or
`PerPage`) and returns `{"count": n, "events": [...]}`.

Methods that return a `JsonObject` keep the API's JSON keys, so new metrics appear without
an SDK upgrade: `slice["open_rate"]?.GetValue<double>()`. Typed methods ignore fields they
don't model; `Raw` has the full body.

## Delivery logs

`Messages` and `Emails.ListAsync` read the same delivery log.

```csharp
await client.Messages.ListAsync(new ListMessagesParams { Status = "delivered", PerPage = 100 });
await client.Messages.SearchAsync("ada@example.com");
await client.Messages.GetAsync(messageId);
await client.Messages.TimelineAsync(messageId);
```

## Events

Every state change (queued, sent, delivered, opened, clicked, bounced, ...) is an event.

```csharp
await client.Events.ListAsync(new ListEventsParams { EventType = "email.bounced", From = "2026-12-01", PerPage = 100 });
await client.Events.GetAsync(eventId);
await client.Events.TimelineAsync(messageId); // all events for one email
```

To react to events as they happen, use [webhooks](webhooks.md) instead of polling.
