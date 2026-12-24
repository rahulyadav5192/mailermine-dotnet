using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using MailerMine.Internal;

namespace MailerMine.Resources;

/// <summary>Narrows analytics. Every property is optional.</summary>
public sealed class AnalyticsFilters
{
    /// <summary>Start of the range (ISO-8601 date or date-time).</summary>
    public string? From { get; set; }

    /// <summary>End of the range (ISO-8601 date or date-time).</summary>
    public string? To { get; set; }

    /// <summary>Switches the metric methods to that campaign's analytics.</summary>
    public string? Campaign { get; set; }

    /// <summary>Used by <see cref="AnalyticsResource.UnsubscribesAsync"/> when it lists events (default 100).</summary>
    public int? PerPage { get; set; }

    internal List<KeyValuePair<string, string>> ToQuery()
    {
        var query = new List<KeyValuePair<string, string>>();
        if (!string.IsNullOrEmpty(From))
        {
            query.Add(new("from", From));
        }
        if (!string.IsNullOrEmpty(To))
        {
            query.Add(new("to", To));
        }
        return query;
    }
}

/// <summary>Reads account-wide delivery and engagement analytics.</summary>
public sealed class AnalyticsResource : ResourceBase
{
    private readonly CampaignsResource _campaigns;

    internal AnalyticsResource(Transport transport, CampaignsResource campaigns) : base(transport)
    {
        _campaigns = campaigns;
    }

    /// <summary>Returns headline metrics, or a campaign's analytics with a <c>Campaign</c> filter.</summary>
    public Task<Response<JsonObject>> OverviewAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(filters?.Campaign))
        {
            return CallSingle<JsonObject>(new ApiRequest(Operations.CampaignAnalytics, filters.Campaign), cancellationToken);
        }
        return CallSingle<JsonObject>(new ApiRequest(Operations.AnalyticsOverview) { Query = filters?.ToQuery() }, cancellationToken);
    }

    /// <summary>Returns sent and delivered totals.</summary>
    public Task<Response<JsonObject>> DeliveriesAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        !string.IsNullOrEmpty(filters?.Campaign)
            ? _campaigns.DeliveriesAsync(filters.Campaign, cancellationToken)
            : MessageSlice(filters, cancellationToken, "sent", "delivered");

    /// <summary>Returns open metrics.</summary>
    public Task<Response<JsonObject>> OpensAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        !string.IsNullOrEmpty(filters?.Campaign)
            ? _campaigns.OpensAsync(filters.Campaign, cancellationToken)
            : EngagementSlice(filters, cancellationToken, "opens", "unique_opens", "open_rate", "sent", "delivered");

    /// <summary>Returns click metrics.</summary>
    public Task<Response<JsonObject>> ClicksAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        !string.IsNullOrEmpty(filters?.Campaign)
            ? _campaigns.ClicksAsync(filters.Campaign, cancellationToken)
            : EngagementSlice(filters, cancellationToken, "clicks", "unique_clicks", "ctr", "ctor", "sent", "delivered");

    /// <summary>Returns bounce totals.</summary>
    public Task<Response<JsonObject>> BouncesAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        !string.IsNullOrEmpty(filters?.Campaign)
            ? _campaigns.BouncesAsync(filters.Campaign, cancellationToken)
            : MessageSlice(filters, cancellationToken, "bounced", "sent", "delivered");

    /// <summary>Returns complaint totals.</summary>
    public Task<Response<JsonObject>> ComplaintsAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        !string.IsNullOrEmpty(filters?.Campaign)
            ? _campaigns.ComplaintsAsync(filters.Campaign, cancellationToken)
            : MessageSlice(filters, cancellationToken, "complained", "sent", "delivered");

    /// <summary>Returns <c>{"count", "events"}</c> built from <c>email.unsubscribed</c> events.</summary>
    public async Task<Response<JsonObject>> UnsubscribesAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrEmpty(filters?.Campaign))
        {
            return await _campaigns.UnsubscribesAsync(filters.Campaign, cancellationToken).ConfigureAwait(false);
        }
        var query = new ListEventsParams
        {
            EventType = WebhookEvents.EmailUnsubscribed,
            PerPage = filters?.PerPage is > 0 ? filters.PerPage : 100,
            From = filters?.From,
            To = filters?.To,
        };
        var events = await CallList<JsonObject>(new ApiRequest(Operations.ListEvents) { Query = query.ToQuery() }, cancellationToken).ConfigureAwait(false);
        var items = new JsonArray(events.Select(e => (JsonNode?)e.DeepClone()).ToArray());
        var data = new JsonObject { ["count"] = events.Count, ["events"] = items };
        return new Response<JsonObject>(data, "OK", true, events.RateLimit, events.Raw);
    }

    /// <summary>
    /// Returns sending totals (sent, delivered, opened, clicked, bounced, complained), or a
    /// campaign's delivery metrics with a <c>Campaign</c> filter.
    /// </summary>
    public Task<Response<JsonObject>> UsageAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        !string.IsNullOrEmpty(filters?.Campaign)
            ? _campaigns.DeliveryAsync(filters.Campaign, cancellationToken)
            : MessageSlice(filters, cancellationToken, "sent", "delivered", "opened", "clicked", "bounced", "complained");

    /// <summary>Lists recent activity from the overview.</summary>
    public async Task<Collection<JsonObject>> ActivityAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default)
    {
        var overview = await OverviewAsync(filters, cancellationToken).ConfigureAwait(false);
        var raw = overview.Data?["recentActivity"] ?? overview.Data?["recent_activity"];
        var items = (raw as JsonArray)?.OfType<JsonObject>().Select(o => (JsonObject)o.DeepClone()).ToList() ?? new List<JsonObject>();
        return new Collection<JsonObject>(items, new Pagination(1, items.Count, items.Count, 1), overview.Message, overview.Success, overview.RateLimit, overview.Raw);
    }

    /// <summary>Returns message totals, a per-status breakdown and a daily series.</summary>
    public Task<Response<AnalyticsMessages>> MessagesAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        CallSingle<AnalyticsMessages>(new ApiRequest(Operations.AnalyticsMessages) { Query = filters?.ToQuery() }, cancellationToken);

    /// <summary>Returns open and click metrics, including per tracking domain.</summary>
    public Task<Response<AnalyticsEngagement>> EngagementAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        CallSingle<AnalyticsEngagement>(new ApiRequest(Operations.AnalyticsEngagement) { Query = filters?.ToQuery() }, cancellationToken);

    /// <summary>Returns per-campaign metrics.</summary>
    public Task<Response<AnalyticsCampaigns>> CampaignsAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        CallSingle<AnalyticsCampaigns>(new ApiRequest(Operations.AnalyticsCampaigns) { Query = filters?.ToQuery() }, cancellationToken);

    /// <summary>Returns per-domain metrics.</summary>
    public Task<Response<AnalyticsDomains>> DomainsAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        CallSingle<AnalyticsDomains>(new ApiRequest(Operations.AnalyticsDomains) { Query = filters?.ToQuery() }, cancellationToken);

    /// <summary>Returns per-project metrics.</summary>
    public Task<Response<AnalyticsProjects>> ProjectsAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        CallSingle<AnalyticsProjects>(new ApiRequest(Operations.AnalyticsProjects) { Query = filters?.ToQuery() }, cancellationToken);

    /// <summary>Returns per-provider metrics.</summary>
    public Task<Response<AnalyticsProviders>> ProvidersAsync(AnalyticsFilters? filters = null, CancellationToken cancellationToken = default) =>
        CallSingle<AnalyticsProviders>(new ApiRequest(Operations.AnalyticsProviders) { Query = filters?.ToQuery() }, cancellationToken);

    private async Task<Response<JsonObject>> MessageSlice(AnalyticsFilters? filters, CancellationToken cancellationToken, params string[] keys)
    {
        var res = await CallSingle<JsonObject>(new ApiRequest(Operations.AnalyticsMessages) { Query = filters?.ToQuery() }, cancellationToken).ConfigureAwait(false);
        var totals = res.Data?["totals"] as JsonObject ?? res.Data;
        return res.With(PickKeys(totals, keys));
    }

    private async Task<Response<JsonObject>> EngagementSlice(AnalyticsFilters? filters, CancellationToken cancellationToken, params string[] keys)
    {
        var res = await CallSingle<JsonObject>(new ApiRequest(Operations.AnalyticsEngagement) { Query = filters?.ToQuery() }, cancellationToken).ConfigureAwait(false);
        return res.With(PickKeys(res.Data, keys));
    }
}

/// <summary>Reads message and delivery lifecycle events.</summary>
public sealed class EventsResource : ResourceBase
{
    internal EventsResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Lists events across messages and campaigns.</summary>
    public Task<Collection<TimelineEvent>> ListAsync(ListEventsParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<TimelineEvent>(new ApiRequest(Operations.ListEvents) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves one event.</summary>
    public Task<Response<TimelineEvent>> GetAsync(string eventId, CancellationToken cancellationToken = default) =>
        CallSingle<TimelineEvent>(new ApiRequest(Operations.GetEvent, eventId), cancellationToken);

    /// <summary>Lists the events of one message.</summary>
    public Task<Collection<TimelineEvent>> TimelineAsync(string messageId, CancellationToken cancellationToken = default) =>
        CallList<TimelineEvent>(new ApiRequest(Operations.MessageEvents, messageId), cancellationToken);

    /// <summary>Alias of <see cref="TimelineAsync"/>.</summary>
    public Task<Collection<TimelineEvent>> HistoryAsync(string messageId, CancellationToken cancellationToken = default) =>
        TimelineAsync(messageId, cancellationToken);

    /// <summary>Retrieves the message an event belongs to.</summary>
    public Task<Response<DeliveryLog>> MessageAsync(string messageId, CancellationToken cancellationToken = default) =>
        CallSingle<DeliveryLog>(new ApiRequest(Operations.GetMessage, messageId), cancellationToken);
}

/// <summary>Reads delivery logs.</summary>
public sealed class MessagesResource : ResourceBase
{
    internal MessagesResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Lists delivery logs.</summary>
    public Task<Collection<DeliveryLog>> ListAsync(ListMessagesParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<DeliveryLog>(new ApiRequest(Operations.ListMessages) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves one message.</summary>
    public Task<Response<DeliveryLog>> GetAsync(string messageId, CancellationToken cancellationToken = default) =>
        CallSingle<DeliveryLog>(new ApiRequest(Operations.GetMessage, messageId), cancellationToken);

    /// <summary>Lists messages matching <paramref name="search"/>.</summary>
    public Task<Collection<DeliveryLog>> SearchAsync(string search, ListMessagesParams? query = null, CancellationToken cancellationToken = default)
    {
        var p = query?.Clone() ?? new ListMessagesParams();
        p.Search = search;
        return ListAsync(p, cancellationToken);
    }

    /// <summary>Alias of <see cref="ListAsync"/>.</summary>
    public Task<Collection<DeliveryLog>> FilterAsync(ListMessagesParams? query = null, CancellationToken cancellationToken = default) =>
        ListAsync(query, cancellationToken);

    /// <summary>Lists the events of one message.</summary>
    public Task<Collection<TimelineEvent>> EventsAsync(string messageId, CancellationToken cancellationToken = default) =>
        CallList<TimelineEvent>(new ApiRequest(Operations.MessageEvents, messageId), cancellationToken);

    /// <summary>Alias of <see cref="EventsAsync"/>.</summary>
    public Task<Collection<TimelineEvent>> TimelineAsync(string messageId, CancellationToken cancellationToken = default) =>
        EventsAsync(messageId, cancellationToken);
}

/// <summary>
/// Manages webhook endpoints and deliveries. Signature verification is also available as
/// <see cref="WebhookSignature"/>, which needs no client.
/// </summary>
public sealed class WebhooksResource : ResourceBase
{
    internal WebhooksResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Creates a webhook. Its signing secret is returned only once.</summary>
    public Task<Response<WebhookWithSecret>> CreateAsync(CreateWebhookRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<WebhookWithSecret>(new ApiRequest(Operations.CreateWebhook) { Body = request }, cancellationToken);

    /// <summary>Lists webhooks.</summary>
    public Task<Collection<Webhook>> ListAsync(ListWebhooksParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<Webhook>(new ApiRequest(Operations.ListWebhooks) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves a webhook.</summary>
    public Task<Response<Webhook>> GetAsync(string webhookId, CancellationToken cancellationToken = default) =>
        CallSingle<Webhook>(new ApiRequest(Operations.GetWebhook, webhookId), cancellationToken);

    /// <summary>Updates a webhook.</summary>
    public Task<Response<Webhook>> UpdateAsync(string webhookId, UpdateWebhookRequest? request = null, CancellationToken cancellationToken = default) =>
        CallSingle<Webhook>(new ApiRequest(Operations.UpdateWebhook, webhookId) { Body = EmptyToNull(request) }, cancellationToken);

    /// <summary>Deletes a webhook.</summary>
    public Task<Response<DeleteResult>> DeleteAsync(string webhookId, CancellationToken cancellationToken = default) =>
        CallDelete(new ApiRequest(Operations.DeleteWebhook, webhookId), cancellationToken);

    /// <summary>Queues a test delivery.</summary>
    public Task<Response<WebhookDelivery>> TestAsync(string webhookId, TestWebhookRequest? request = null, CancellationToken cancellationToken = default) =>
        CallSingle<WebhookDelivery>(new ApiRequest(Operations.TestWebhook, webhookId) { Body = EmptyToNull(request) }, cancellationToken);

    /// <summary>Rotates the signing secret. The new secret is returned only once.</summary>
    public Task<Response<WebhookWithSecret>> RotateSecretAsync(string webhookId, CancellationToken cancellationToken = default) =>
        CallSingle<WebhookWithSecret>(new ApiRequest(Operations.RotateWebhookSecret, webhookId), cancellationToken);

    /// <summary>Enables a webhook.</summary>
    public Task<Response<Webhook>> EnableAsync(string webhookId, CancellationToken cancellationToken = default) =>
        CallSingle<Webhook>(new ApiRequest(Operations.EnableWebhook, webhookId), cancellationToken);

    /// <summary>Disables a webhook.</summary>
    public Task<Response<Webhook>> DisableAsync(string webhookId, CancellationToken cancellationToken = default) =>
        CallSingle<Webhook>(new ApiRequest(Operations.DisableWebhook, webhookId), cancellationToken);

    /// <summary>Lists a webhook's deliveries.</summary>
    public Task<Collection<WebhookDelivery>> DeliveriesAsync(string webhookId, ListWebhookDeliveriesParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<WebhookDelivery>(new ApiRequest(Operations.ListWebhookDeliveries, webhookId) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves one delivery.</summary>
    public Task<Response<WebhookDelivery>> DeliveryAsync(string deliveryId, CancellationToken cancellationToken = default) =>
        CallSingle<WebhookDelivery>(new ApiRequest(Operations.GetWebhookDelivery, deliveryId), cancellationToken);

    /// <summary>Alias of <see cref="DeliveriesAsync"/>.</summary>
    public Task<Collection<WebhookDelivery>> LogsAsync(string webhookId, ListWebhookDeliveriesParams? query = null, CancellationToken cancellationToken = default) =>
        DeliveriesAsync(webhookId, query, cancellationToken);

    /// <summary>Lists a webhook's failed deliveries.</summary>
    public Task<Collection<WebhookDelivery>> FailuresAsync(string webhookId, ListWebhookDeliveriesParams? query = null, CancellationToken cancellationToken = default)
    {
        var p = query?.Clone() ?? new ListWebhookDeliveriesParams();
        p.Status = "failed";
        return DeliveriesAsync(webhookId, p, cancellationToken);
    }

    /// <summary>Replays deliveries in bulk.</summary>
    public Task<Response<WebhookReplay>> ReplayAsync(string webhookId, ReplayWebhookRequest? request = null, CancellationToken cancellationToken = default) =>
        CallSingle<WebhookReplay>(new ApiRequest(Operations.ReplayWebhookDeliveries, webhookId) { Body = EmptyToNull(request) }, cancellationToken);

    /// <summary>Retries one delivery.</summary>
    public Task<Response<WebhookDelivery>> RetryAsync(string deliveryId, CancellationToken cancellationToken = default) =>
        CallSingle<WebhookDelivery>(new ApiRequest(Operations.ReplayWebhookDelivery, deliveryId), cancellationToken);

    /// <summary>Same as <see cref="WebhookSignature.Verify(string, string?, string?, string?, TimeSpan?)"/>.</summary>
    public bool Verify(string payload, string? signature, string? secret, string? timestamp, TimeSpan? tolerance = null) =>
        WebhookSignature.Verify(payload, signature, secret, timestamp, tolerance);

    /// <summary>Same as <see cref="WebhookSignature.VerifyHeaders(string, Func{string, string?}, string?, TimeSpan?)"/>.</summary>
    public bool VerifyHeaders(string payload, Func<string, string?> header, string? secret, TimeSpan? tolerance = null) =>
        WebhookSignature.VerifyHeaders(payload, header, secret, tolerance);

    /// <summary>Same as <see cref="WebhookSignature.VerifyHeaders(string, IEnumerable{KeyValuePair{string, string}}, string?, TimeSpan?)"/>.</summary>
    public bool VerifyHeaders(string payload, IEnumerable<KeyValuePair<string, string>> headers, string? secret, TimeSpan? tolerance = null) =>
        WebhookSignature.VerifyHeaders(payload, headers, secret, tolerance);
}

/// <summary>Returned by <see cref="SuppressionsResource.CheckAsync"/>.</summary>
public sealed class SuppressionCheck
{
    public string Email { get; init; } = "";
    public bool Suppressed { get; init; }
    public Suppression? Suppression { get; init; }
}

/// <summary>Manages the account suppression list.</summary>
public sealed partial class SuppressionsResource : ResourceBase
{
    internal SuppressionsResource(Transport transport) : base(transport)
    {
    }

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    private static partial Regex EmailPattern();

    /// <summary>Lists suppressed addresses.</summary>
    public Task<Collection<Suppression>> ListAsync(ListSuppressionsParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<Suppression>(new ApiRequest(Operations.ListSuppressions) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves a suppression.</summary>
    public Task<Response<Suppression>> GetAsync(string suppressionId, CancellationToken cancellationToken = default) =>
        CallSingle<Suppression>(new ApiRequest(Operations.GetSuppression, suppressionId), cancellationToken);

    /// <summary>Suppresses an address.</summary>
    public Task<Response<Suppression>> AddAsync(CreateSuppressionRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<Suppression>(new ApiRequest(Operations.CreateSuppression) { Body = request }, cancellationToken);

    /// <summary>Deletes a suppression.</summary>
    public Task<Response<DeleteResult>> RemoveAsync(string suppressionId, CancellationToken cancellationToken = default) =>
        CallDelete(new ApiRequest(Operations.DeleteSuppression, suppressionId), cancellationToken);

    /// <summary>Lifts a suppression.</summary>
    public Task<Response<Suppression>> RestoreAsync(string suppressionId, CancellationToken cancellationToken = default) =>
        CallSingle<Suppression>(new ApiRequest(Operations.RestoreSuppression, suppressionId), cancellationToken);

    /// <summary>Reports whether an address is suppressed.</summary>
    /// <exception cref="ArgumentException">The email address is not valid.</exception>
    public async Task<Response<SuppressionCheck>> CheckAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (!EmailPattern().IsMatch(normalized))
        {
            throw new ArgumentException("A valid email address is required.", nameof(email));
        }
        var matches = await ListAsync(new ListSuppressionsParams { Search = normalized, PerPage = 100 }, cancellationToken).ConfigureAwait(false);
        var match = matches.FirstOrDefault(s => string.Equals(s.Email, normalized, StringComparison.OrdinalIgnoreCase));
        return new Response<SuppressionCheck>(new SuppressionCheck { Email = normalized, Suppressed = match is not null, Suppression = match }, "OK", true, matches.RateLimit, matches.Raw);
    }
}
