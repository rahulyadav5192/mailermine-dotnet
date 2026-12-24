using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using MailerMine.Internal;

namespace MailerMine;

/// <summary>Webhook event types.</summary>
public static class WebhookEvents
{
    public const string EmailSent = "email.sent";
    public const string EmailDelivered = "email.delivered";
    public const string EmailFailed = "email.failed";
    public const string EmailBounced = "email.bounced";
    public const string EmailComplained = "email.complained";
    public const string EmailOpened = "email.opened";
    public const string EmailClicked = "email.clicked";
    public const string EmailQueued = "email.queued";
    public const string EmailDeliveryDelayed = "email.delivery_delayed";
    public const string EmailSuppressed = "email.suppressed";
    public const string EmailUnsubscribed = "email.unsubscribed";
    public const string CampaignCreated = "campaign.created";
    public const string CampaignScheduled = "campaign.scheduled";
    public const string CampaignStarted = "campaign.started";
    public const string CampaignCompleted = "campaign.completed";
    public const string ContactCreated = "contact.created";
    public const string ContactUpdated = "contact.updated";
    public const string ContactDeleted = "contact.deleted";
    public const string DomainVerified = "domain.verified";
    public const string ProjectCreated = "project.created";
    public const string ApiKeyCreated = "api_key.created";
    public const string Test = "test.webhook";

    /// <summary>Every event type, in the API's order.</summary>
    public static readonly IReadOnlyList<string> All = new[]
    {
        EmailSent, EmailDelivered, EmailFailed, EmailBounced, EmailComplained, EmailOpened, EmailClicked,
        EmailQueued, EmailDeliveryDelayed, EmailSuppressed, EmailUnsubscribed, CampaignCreated,
        CampaignScheduled, CampaignStarted, CampaignCompleted, ContactCreated, ContactUpdated,
        ContactDeleted, DomainVerified, ProjectCreated, ApiKeyCreated, Test,
    };
}

/// <summary>
/// The body of a webhook delivery. Verify the signature with
/// <see cref="WebhookSignature.VerifyHeaders(string, System.Func{string, string?}, string?, System.TimeSpan?)"/>
/// before trusting it, then call <see cref="Parse"/>.
/// </summary>
public sealed class WebhookEventPayload
{
    /// <summary>The event id. Deliveries can repeat: deduplicate on it.</summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    /// <summary>The event type, one of <see cref="WebhookEvents"/>.</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("created_at")]
    public string CreatedAt { get; set; } = "";

    [JsonPropertyName("project")]
    public WebhookEventProject Project { get; set; } = new();

    [JsonPropertyName("email")]
    public WebhookEventEmail Email { get; set; } = new();

    /// <summary>Present on <c>email.clicked</c>.</summary>
    [JsonPropertyName("click")]
    public WebhookEventClick? Click { get; set; }

    /// <summary>Present on <c>email.opened</c>.</summary>
    [JsonPropertyName("open")]
    public WebhookEventOpen? Open { get; set; }

    /// <summary>Decodes a (verified) webhook body. Fields with unexpected types are skipped.</summary>
    /// <exception cref="JsonException">The body is not valid JSON.</exception>
    public static WebhookEventPayload Parse(string payload) =>
        Json.Decode<WebhookEventPayload>(System.Text.Json.Nodes.JsonNode.Parse(payload)) ?? new WebhookEventPayload();
}

public sealed class WebhookEventProject
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
}

public sealed class WebhookEventEmail
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("message_id")]
    public string? MessageId { get; set; }

    [JsonPropertyName("from")]
    public string From { get; set; } = "";

    [JsonPropertyName("to")]
    public string To { get; set; } = "";

    [JsonPropertyName("subject")]
    public string Subject { get; set; } = "";

    [JsonPropertyName("status")]
    public string Status { get; set; } = "";

    [JsonPropertyName("provider")]
    public string Provider { get; set; } = "";

    [JsonPropertyName("tags")]
    public List<string> Tags { get; set; } = new();

    [JsonPropertyName("metadata")]
    public Dictionary<string, object?>? Metadata { get; set; }
}

public sealed class WebhookEventClick
{
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    [JsonPropertyName("link_id")]
    public string? LinkId { get; set; }

    [JsonPropertyName("is_unique")]
    public bool? IsUnique { get; set; }

    [JsonPropertyName("clicked_at")]
    public string? ClickedAt { get; set; }
}

public sealed class WebhookEventOpen
{
    [JsonPropertyName("is_unique")]
    public bool? IsUnique { get; set; }

    [JsonPropertyName("opened_at")]
    public string? OpenedAt { get; set; }
}
