using System;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using MailerMine.Internal;

namespace MailerMine.Resources;

/// <summary>Schedules a campaign with <see cref="CampaignsResource.ScheduleAsync"/>.</summary>
public sealed class ScheduleCampaignParams
{
    /// <summary>Send as soon as possible instead of at <see cref="ScheduledAt"/>.</summary>
    public bool SendImmediately { get; set; }

    /// <summary>The delivery time. Sent in UTC.</summary>
    public DateTimeOffset? ScheduledAt { get; set; }

    /// <summary>An IANA timezone name. Defaults to <c>UTC</c>.</summary>
    public string? Timezone { get; set; }
}

/// <summary>Returned by <see cref="CampaignsResource.RecipientCountAsync"/>.</summary>
public sealed class RecipientCount
{
    public long Count { get; init; }
    public long? EstimatedCount { get; init; }
    public long? SubscribedCount { get; init; }
    public long? UnsubscribedCount { get; init; }
    public long? SuppressedCount { get; init; }
}

/// <summary>Manages marketing campaigns.</summary>
public sealed class CampaignsResource : ResourceBase
{
    internal CampaignsResource(Transport transport) : base(transport)
    {
    }

    /// <summary>
    /// Creates a campaign. Only <c>Name</c> is sent on creation; any other field set in
    /// <paramref name="request"/> is applied with a follow-up update, as the API requires.
    /// </summary>
    /// <exception cref="ArgumentException">The name is missing.</exception>
    public async Task<Response<CampaignResource>> CreateAsync(UpdateCampaignRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request?.Name))
        {
            throw new ArgumentException("The name field is required.", nameof(request));
        }
        var created = await CallSingle<CampaignResource>(new ApiRequest(Operations.CreateCampaign) { Body = new CreateCampaignRequest { Name = request.Name } }, cancellationToken).ConfigureAwait(false);
        var config = Json.ToObject(request);
        config.Remove("name");
        if (config.Count == 0)
        {
            return created;
        }
        if (string.IsNullOrEmpty(created.Data?.Uuid))
        {
            throw new MailerMineException("Campaign was created but the response did not include a UUID.", 500, JsonValue.Create(created.Raw));
        }
        return await Update(created.Data.Uuid, config, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Lists campaigns.</summary>
    public Task<Collection<CampaignResource>> ListAsync(ListCampaignsParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<CampaignResource>(new ApiRequest(Operations.ListCampaigns) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves a campaign.</summary>
    public Task<Response<CampaignResource>> GetAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CallSingle<CampaignResource>(new ApiRequest(Operations.GetCampaign, campaignId), cancellationToken);

    /// <summary>Updates a campaign's draft configuration.</summary>
    public Task<Response<CampaignResource>> UpdateAsync(string campaignId, UpdateCampaignRequest request, CancellationToken cancellationToken = default) =>
        Update(campaignId, request, cancellationToken);

    private Task<Response<CampaignResource>> Update(string campaignId, object body, CancellationToken cancellationToken) =>
        CallSingle<CampaignResource>(new ApiRequest(Operations.UpdateCampaign, campaignId) { Body = body }, cancellationToken);

    /// <summary>Deletes a campaign (soft delete; <see cref="RestoreAsync"/> undoes it).</summary>
    public Task<Response<DeleteResult>> DeleteAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CallDelete(new ApiRequest(Operations.DeleteCampaign, campaignId), cancellationToken);

    /// <summary>Copies a campaign.</summary>
    public Task<Response<CampaignResource>> DuplicateAsync(string campaignId, DuplicateCampaignRequest? request = null, CancellationToken cancellationToken = default) =>
        CallSingle<CampaignResource>(new ApiRequest(Operations.DuplicateCampaign, campaignId) { Body = request }, cancellationToken);

    /// <summary>Archives a campaign.</summary>
    public Task<Response<CampaignResource>> ArchiveAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Lifecycle(Operations.ArchiveCampaign, campaignId, cancellationToken);

    /// <summary>Restores a deleted or archived campaign.</summary>
    public Task<Response<CampaignResource>> RestoreAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Lifecycle(Operations.RestoreCampaign, campaignId, cancellationToken);

    /// <summary>Sets the subject line.</summary>
    public Task<Response<CampaignResource>> SetSubjectAsync(string campaignId, string subject, CancellationToken cancellationToken = default) =>
        Update(campaignId, new JsonObject { ["subject"] = subject }, cancellationToken);

    /// <summary>Sets the sender address and, when <paramref name="fromName"/> is not empty, the display name.</summary>
    public Task<Response<CampaignResource>> SetSenderAsync(string campaignId, string fromEmail, string? fromName = null, CancellationToken cancellationToken = default)
    {
        var body = new JsonObject { ["from_email"] = fromEmail };
        if (!string.IsNullOrEmpty(fromName))
        {
            body["from_name"] = fromName;
        }
        return Update(campaignId, body, cancellationToken);
    }

    /// <summary>Sets the reply-to address; null clears it.</summary>
    public Task<Response<CampaignResource>> SetReplyToAsync(string campaignId, string? replyTo, CancellationToken cancellationToken = default) =>
        Update(campaignId, new JsonObject { ["reply_to"] = replyTo }, cancellationToken);

    /// <summary>Sets the inbox preview text; null clears it.</summary>
    public Task<Response<CampaignResource>> SetPreheaderAsync(string campaignId, string? preheader, CancellationToken cancellationToken = default) =>
        Update(campaignId, new JsonObject { ["preview_text"] = preheader }, cancellationToken);

    /// <summary>Sets the published template.</summary>
    public Task<Response<CampaignResource>> SetTemplateAsync(string campaignId, string templateId, CancellationToken cancellationToken = default) =>
        Update(campaignId, new JsonObject { ["template_uuid"] = templateId }, cancellationToken);

    /// <summary>Returns how many contacts the campaign would reach.</summary>
    public async Task<Response<RecipientCount>> RecipientCountAsync(string campaignId, CancellationToken cancellationToken = default)
    {
        var preview = await PreviewRecipientsAsync(campaignId, cancellationToken).ConfigureAwait(false);
        var d = preview.Data ?? new CampaignRecipientPreview();
        return preview.With(new RecipientCount
        {
            Count = d.EstimatedCount,
            EstimatedCount = d.EstimatedCount,
            SubscribedCount = d.SubscribedCount,
            UnsubscribedCount = d.UnsubscribedCount,
            SuppressedCount = d.SuppressedCount,
        });
    }

    /// <summary>Estimates the audience and returns sample contacts.</summary>
    public Task<Response<CampaignRecipientPreview>> PreviewRecipientsAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CallSingle<CampaignRecipientPreview>(new ApiRequest(Operations.PreviewCampaignRecipients, campaignId), cancellationToken);

    /// <summary>Checks whether a campaign is ready to send.</summary>
    public Task<Response<CampaignValidation>> ValidateAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CallSingle<CampaignValidation>(new ApiRequest(Operations.ValidateCampaign, campaignId), cancellationToken);

    /// <summary>Marks a draft campaign ready to send.</summary>
    public Task<Response<CampaignResource>> MarkReadyAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Lifecycle(Operations.ReadyCampaign, campaignId, cancellationToken);

    /// <summary>Starts sending a campaign.</summary>
    public Task<Response<CampaignResource>> SendAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Lifecycle(Operations.SendCampaign, campaignId, cancellationToken);

    /// <summary>Schedules a campaign. Without parameters: send_immediately false, timezone UTC.</summary>
    public Task<Response<CampaignResource>> ScheduleAsync(string campaignId, ScheduleCampaignParams? schedule = null, CancellationToken cancellationToken = default)
    {
        var p = schedule ?? new ScheduleCampaignParams();
        var body = new JsonObject
        {
            ["send_immediately"] = p.SendImmediately,
            ["timezone"] = string.IsNullOrEmpty(p.Timezone) ? "UTC" : p.Timezone,
        };
        if (p.ScheduledAt is { } at)
        {
            body["scheduled_at"] = at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
        }
        return CallSingle<CampaignResource>(new ApiRequest(Operations.ScheduleCampaign, campaignId) { Body = body }, cancellationToken);
    }

    /// <summary>Alias of <see cref="ScheduleAsync"/>.</summary>
    public Task<Response<CampaignResource>> RescheduleAsync(string campaignId, ScheduleCampaignParams? schedule = null, CancellationToken cancellationToken = default) =>
        ScheduleAsync(campaignId, schedule, cancellationToken);

    /// <summary>Clears the scheduled time. <paramref name="timezone"/> is optional.</summary>
    public Task<Response<CampaignResource>> UnscheduleAsync(string campaignId, string? timezone = null, CancellationToken cancellationToken = default)
    {
        var body = new JsonObject { ["send_immediately"] = false, ["scheduled_at"] = null };
        if (!string.IsNullOrEmpty(timezone))
        {
            body["timezone"] = timezone;
        }
        return Update(campaignId, body, cancellationToken);
    }

    /// <summary>Schedules the campaign for immediate delivery. <paramref name="timezone"/> defaults to UTC.</summary>
    public Task<Response<CampaignResource>> SendNowAsync(string campaignId, string? timezone = null, CancellationToken cancellationToken = default) =>
        ScheduleAsync(campaignId, new ScheduleCampaignParams { SendImmediately = true, Timezone = timezone }, cancellationToken);

    /// <summary>Alias of <see cref="CancelAsync"/>.</summary>
    public Task<Response<CampaignResource>> CancelScheduleAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CancelAsync(campaignId, cancellationToken);

    /// <summary>Pauses a sending campaign.</summary>
    public Task<Response<CampaignResource>> PauseAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Lifecycle(Operations.PauseCampaign, campaignId, cancellationToken);

    /// <summary>Resumes a paused campaign.</summary>
    public Task<Response<CampaignResource>> ResumeAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Lifecycle(Operations.ResumeCampaign, campaignId, cancellationToken);

    /// <summary>Cancels a scheduled or sending campaign.</summary>
    public Task<Response<CampaignResource>> CancelAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Lifecycle(Operations.CancelCampaign, campaignId, cancellationToken);

    /// <summary>Renders the campaign.</summary>
    public Task<Response<CampaignPreview>> PreviewAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CallSingle<CampaignPreview>(new ApiRequest(Operations.PreviewCampaign, campaignId), cancellationToken);

    /// <summary>Alias of <see cref="PreviewAsync"/>.</summary>
    public Task<Response<CampaignPreview>> RenderAsync(string campaignId, CancellationToken cancellationToken = default) =>
        PreviewAsync(campaignId, cancellationToken);

    /// <summary>
    /// Returns a compact status summary: uuid, status, status_label, send_immediately,
    /// scheduled_at, timezone, sent_at, started_at, completed_at, last_processed_at.
    /// </summary>
    public async Task<Response<JsonObject>> StatusAsync(string campaignId, CancellationToken cancellationToken = default)
    {
        var res = await CallSingle<JsonObject>(new ApiRequest(Operations.GetCampaign, campaignId), cancellationToken).ConfigureAwait(false);
        return res.With(PickKeys(res.Data, "uuid", "status", "status_label", "send_immediately", "scheduled_at",
            "timezone", "sent_at", "started_at", "completed_at", "last_processed_at"));
    }

    /// <summary>Returns live sending counters.</summary>
    public Task<Response<CampaignStatistics>> ProgressAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CallSingle<CampaignStatistics>(new ApiRequest(Operations.GetCampaignProgress, campaignId), cancellationToken);

    /// <summary>Returns the campaign's delivery and engagement metrics.</summary>
    public Task<Response<CampaignAnalytics>> AnalyticsAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CallSingle<CampaignAnalytics>(new ApiRequest(Operations.CampaignAnalytics, campaignId), cancellationToken);

    /// <summary>Returns opened, unique_opens and open_rate.</summary>
    public Task<Response<JsonObject>> OpensAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Slice(campaignId, cancellationToken, "opened", "unique_opens", "open_rate");

    /// <summary>Returns clicked, unique_clicks and click_rate.</summary>
    public Task<Response<JsonObject>> ClicksAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Slice(campaignId, cancellationToken, "clicked", "unique_clicks", "click_rate");

    /// <summary>Returns bounced and bounce_rate.</summary>
    public Task<Response<JsonObject>> BouncesAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Slice(campaignId, cancellationToken, "bounced", "bounce_rate");

    /// <summary>Returns complained and complaint_rate.</summary>
    public Task<Response<JsonObject>> ComplaintsAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Slice(campaignId, cancellationToken, "complained", "complaint_rate");

    /// <summary>Returns unsubscribed and unsubscribe_rate.</summary>
    public Task<Response<JsonObject>> UnsubscribesAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Slice(campaignId, cancellationToken, "unsubscribed", "unsubscribe_rate");

    /// <summary>Returns delivered, delivery_rate, sent and failed.</summary>
    public Task<Response<JsonObject>> DeliveriesAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Slice(campaignId, cancellationToken, "delivered", "delivery_rate", "sent", "failed");

    /// <summary>Returns delivery-focused metrics.</summary>
    public Task<Response<JsonObject>> DeliveryAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Slice(campaignId, cancellationToken, "recipients", "queued", "sent", "delivered", "failed",
            "delivery_rate", "failure_rate", "average_delivery_time_seconds");

    /// <summary>Lists tracked links and their clicks.</summary>
    public Task<Collection<CampaignLink>> LinksAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CallList<CampaignLink>(new ApiRequest(Operations.CampaignLinks, campaignId), cancellationToken);

    /// <summary>Lists the campaign's events.</summary>
    public Task<Collection<CampaignEvent>> EventsAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CallList<CampaignEvent>(new ApiRequest(Operations.CampaignEvents, campaignId), cancellationToken);

    /// <summary>Lists the campaign's activity log.</summary>
    public Task<Collection<CampaignActivity>> ActivityAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CallList<CampaignActivity>(new ApiRequest(Operations.CampaignActivities, campaignId), cancellationToken);

    /// <summary>Lists the campaign's timeline.</summary>
    public Task<Collection<CampaignTimeline>> TimelineAsync(string campaignId, CancellationToken cancellationToken = default) =>
        CallList<CampaignTimeline>(new ApiRequest(Operations.CampaignTimeline, campaignId), cancellationToken);

    /// <summary>Lists the campaign's recipients.</summary>
    public Task<Collection<CampaignRecipient>> RecipientsAsync(string campaignId, CampaignRecipientsParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<CampaignRecipient>(new ApiRequest(Operations.CampaignRecipients, campaignId) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Targets a segment.</summary>
    public Task<Response<CampaignResource>> AddSegmentAsync(string campaignId, string segmentId, CancellationToken cancellationToken = default) =>
        Update(campaignId, new JsonObject { ["segment_uuid"] = segmentId }, cancellationToken);

    /// <summary>Alias of <see cref="AddSegmentAsync"/>.</summary>
    public Task<Response<CampaignResource>> AddAudienceAsync(string campaignId, string audienceId, CancellationToken cancellationToken = default) =>
        AddSegmentAsync(campaignId, audienceId, cancellationToken);

    /// <summary>Alias of <see cref="RemoveSegmentAsync"/>.</summary>
    public Task<Response<CampaignResource>> RemoveAudienceAsync(string campaignId, CancellationToken cancellationToken = default) =>
        RemoveSegmentAsync(campaignId, cancellationToken);

    /// <summary>Clears the targeted segment.</summary>
    public Task<Response<CampaignResource>> RemoveSegmentAsync(string campaignId, CancellationToken cancellationToken = default) =>
        Update(campaignId, new JsonObject { ["segment_uuid"] = null }, cancellationToken);

    private Task<Response<CampaignResource>> Lifecycle(Operation operation, string campaignId, CancellationToken cancellationToken) =>
        CallSingle<CampaignResource>(new ApiRequest(operation, campaignId), cancellationToken);

    private async Task<Response<JsonObject>> Slice(string campaignId, CancellationToken cancellationToken, params string[] keys)
    {
        var res = await CallSingle<JsonObject>(new ApiRequest(Operations.CampaignAnalytics, campaignId), cancellationToken).ConfigureAwait(false);
        return res.With(PickKeys(res.Data, keys));
    }
}
