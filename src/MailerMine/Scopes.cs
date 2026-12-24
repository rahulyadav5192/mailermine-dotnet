using System.Collections.Generic;

namespace MailerMine;

/// <summary>
/// API key scopes. A <c>.write</c> scope also grants the matching <c>.read</c>;
/// <see cref="Admin"/> grants everything; a key created without scopes has full access.
/// </summary>
public static class Scopes
{
    public const string EmailsSend = "emails.send";
    public const string EmailsRead = "emails.read";
    public const string TemplatesRead = "templates.read";
    public const string TemplatesWrite = "templates.write";
    public const string DomainsRead = "domains.read";
    public const string DomainsWrite = "domains.write";
    public const string ContactsRead = "contacts.read";
    public const string ContactsWrite = "contacts.write";
    public const string CampaignsRead = "campaigns.read";
    public const string CampaignsWrite = "campaigns.write";
    public const string AnalyticsRead = "analytics.read";
    public const string BillingRead = "billing.read";
    public const string ProjectsRead = "projects.read";
    public const string ProjectsWrite = "projects.write";
    public const string ApiKeysRead = "api_keys.read";
    public const string ApiKeysWrite = "api_keys.write";
    public const string WebhooksRead = "webhooks.read";
    public const string WebhooksWrite = "webhooks.write";
    public const string SuppressionsRead = "suppressions.read";
    public const string SuppressionsWrite = "suppressions.write";
    public const string EventsRead = "events.read";
    public const string Admin = "admin";

    /// <summary>Every scope, in the API's order.</summary>
    public static readonly IReadOnlyList<string> All = new[]
    {
        EmailsSend, EmailsRead, TemplatesRead, TemplatesWrite, DomainsRead, DomainsWrite,
        ContactsRead, ContactsWrite, CampaignsRead, CampaignsWrite, AnalyticsRead, BillingRead,
        ProjectsRead, ProjectsWrite, ApiKeysRead, ApiKeysWrite, WebhooksRead, WebhooksWrite,
        SuppressionsRead, SuppressionsWrite, EventsRead, Admin,
    };

    /// <summary>Can send email only.</summary>
    public static readonly IReadOnlyList<string> PresetSendingOnly = new[] { EmailsSend };

    /// <summary>Can send email and read delivery logs, events and analytics.</summary>
    public static readonly IReadOnlyList<string> PresetSendingAndLogs = new[] { EmailsSend, EmailsRead, EventsRead, AnalyticsRead };

    /// <summary>Manages contacts and campaigns and reads templates and analytics.</summary>
    public static readonly IReadOnlyList<string> PresetMarketing = new[]
    {
        ContactsRead, ContactsWrite, CampaignsRead, CampaignsWrite, TemplatesRead, AnalyticsRead,
    };
}
