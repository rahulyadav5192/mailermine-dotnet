using MailerMine.Resources;

namespace MailerMine.Tests;

/// <summary>Calls every method that maps to one endpoint and checks the HTTP method and path (same table as the Go SDK).</summary>
public class RoutesTests
{
    public static IEnumerable<object[]> Cases()
    {
        var cases = new (string Want, Func<MailerMineClient, Task> Call)[]
        {
            ("POST /emails", c => c.Emails.SendAsync(new SendEmailRequest { From = "a@b.co", To = ["c@d.co"] })),
            ("GET /delivery-logs", c => c.Emails.ListAsync()),
            ("GET /delivery-logs/m1", c => c.Emails.GetAsync("m1")),
            ("GET /messages/m1/events", c => c.Emails.EventsAsync("m1")),

            ("POST /projects", c => c.Projects.CreateAsync(new CreateProjectRequest { Name = "P" })),
            ("GET /projects", c => c.Projects.ListAsync()),
            ("GET /projects/p1", c => c.Projects.GetAsync("p1")),
            ("PATCH /projects/p1", c => c.Projects.UpdateAsync("p1", new UpdateProjectRequest())),
            ("DELETE /projects/p1", c => c.Projects.DeleteAsync("p1")),

            ("POST /projects/p1/api-keys", c => c.ApiKeys.CreateAsync("p1", new CreateApiKeyRequest { Name = "k" })),
            ("GET /projects/p1/api-keys", c => c.ApiKeys.ListAsync("p1")),
            ("GET /projects/p1/api-keys/k1", c => c.ApiKeys.GetAsync("p1", "k1")),
            ("PATCH /projects/p1/api-keys/k1", c => c.ApiKeys.UpdateAsync("p1", "k1", new UpdateApiKeyRequest())),
            ("DELETE /projects/p1/api-keys/k1", c => c.ApiKeys.DeleteAsync("p1", "k1")),
            ("POST /projects/p1/api-keys/k1/rotate", c => c.ApiKeys.RotateAsync("p1", "k1")),
            ("POST /projects/p1/api-keys/k1/reveal", c => c.ApiKeys.RevealAsync("p1", "k1")),

            ("POST /domains", c => c.Domains.CreateAsync(new CreateDomainRequest { Domain = "a.com" })),
            ("GET /domains", c => c.Domains.ListAsync()),
            ("GET /domains/d1", c => c.Domains.GetAsync("d1")),
            ("POST /domains/d1/verify", c => c.Domains.VerifyAsync("d1")),
            ("GET /domains/d1", c => c.Domains.DnsRecordsAsync("d1")),
            ("GET /domains/d1", c => c.Domains.StatusAsync("d1")),
            ("DELETE /domains/d1", c => c.Domains.DeleteAsync("d1")),

            ("POST /templates", c => c.Templates.CreateAsync(new CreateTemplateRequest())),
            ("GET /templates", c => c.Templates.ListAsync()),
            ("GET /templates/t1", c => c.Templates.GetAsync("t1")),
            ("PATCH /templates/t1", c => c.Templates.UpdateAsync("t1", new UpdateTemplateRequest())),
            ("POST /templates/t1/preview", c => c.Templates.PreviewAsync("t1")),
            ("POST /templates/t1/duplicate", c => c.Templates.DuplicateAsync("t1")),
            ("POST /templates/t1/test", c => c.Templates.TestAsync("t1", new TestTemplateRequest { To = "a@b.co" })),
            ("DELETE /templates/t1", c => c.Templates.DeleteAsync("t1")),

            ("POST /contacts", c => c.Contacts.CreateAsync(new CreateContactRequest { Email = "a@b.co" })),
            ("POST /contacts", c => c.Contacts.UpsertAsync(new CreateContactRequest { Email = "a@b.co" })), // search finds nothing, so it creates
            ("GET /contacts", c => c.Contacts.ListAsync()),
            ("GET /contacts/c1", c => c.Contacts.GetAsync("c1")),
            ("PATCH /contacts/c1", c => c.Contacts.UpdateAsync("c1", new UpdateContactRequest())),
            ("DELETE /contacts/c1", c => c.Contacts.DeleteAsync("c1")),
            ("GET /contacts?search=ada", c => c.Contacts.SearchAsync("ada")),
            ("PATCH /contacts/c1", c => c.Contacts.SubscribeAsync("c1")),
            ("PATCH /contacts/c1", c => c.Contacts.UnsubscribeAsync("c1")),

            ("POST /lists", c => c.Lists.CreateAsync(new CreateListRequest { Name = "L" })),
            ("GET /lists", c => c.Lists.ListAsync()),
            ("GET /lists/l1", c => c.Lists.GetAsync("l1")),
            ("PUT /lists/l1", c => c.Lists.UpdateAsync("l1", new UpdateListRequest())),
            ("DELETE /lists/l1", c => c.Lists.DeleteAsync("l1")),
            ("POST /lists/l1/contacts", c => c.Lists.AddContactAsync("l1", "c1")),
            ("POST /lists/l1/contacts/bulk-remove", c => c.Lists.RemoveContactAsync("l1", "c1")),

            ("POST /segments", c => c.Segments.CreateAsync(new CreateSegmentRequest { Name = "S" })),
            ("GET /segments", c => c.Segments.ListAsync()),
            ("GET /segments/s1", c => c.Segments.GetAsync("s1")),
            ("PUT /segments/s1", c => c.Segments.UpdateAsync("s1", new UpdateSegmentRequest())),
            ("DELETE /segments/s1", c => c.Segments.DeleteAsync("s1")),
            ("POST /segments/s1/preview", c => c.Segments.PreviewAsync("s1")),
            ("POST /segments/preview", c => c.Segments.PreviewAsync(new PreviewSegmentRequestRules { Logic = "and" })),

            ("POST /tags", c => c.Tags.CreateAsync(new CreateTagRequest { Name = "T" })),
            ("GET /tags", c => c.Tags.ListAsync()),
            ("GET /tags/t1", c => c.Tags.GetAsync("t1")),
            ("PATCH /tags/t1", c => c.Tags.UpdateAsync("t1", new UpdateTagRequest())),
            ("DELETE /tags/t1", c => c.Tags.DeleteAsync("t1")),
            ("POST /tags/bulk-assign", c => c.Tags.AssignAsync(new BulkTagContactsRequest { ContactIds = ["c"], TagIds = ["t"] })),
            ("POST /tags/bulk-remove", c => c.Tags.RemoveAsync(new BulkTagContactsRequest { ContactIds = ["c"], TagIds = ["t"] })),

            ("GET /audiences", c => c.Audiences.ListAsync()),
            ("GET /audiences/list/a1", c => c.Audiences.GetAsync("list", "a1")),
            ("PUT /lists/a1", c => c.Audiences.UpdateAsync("list", "a1", new AudienceParams { Name = "N" })),
            ("PUT /segments/a1", c => c.Audiences.UpdateAsync("segment", "a1", new AudienceParams { Name = "N" })),
            ("DELETE /segments/a1", c => c.Audiences.DeleteAsync("segment", "a1")),
            ("DELETE /lists/a1", c => c.Audiences.DeleteAsync("list", "a1")),
            ("POST /lists", c => c.Audiences.CreateAsync(new AudienceParams { Name = "N" })),
            ("POST /segments", c => c.Audiences.CreateAsync(new AudienceParams { Name = "N", Source = "segment" })),
            ("GET /contacts?list=a1", c => c.Audiences.ContactsAsync("list", "a1")),
            ("GET /contacts?segment=a1", c => c.Audiences.ContactsAsync("segment", "a1")),
            ("POST /audiences/list/a1/contacts", c => c.Audiences.AddContactsAsync("a1", "c1")),
            ("DELETE /audiences/list/a1/contacts?ids[]=c1", c => c.Audiences.RemoveContactsAsync("a1", "c1")),

            ("POST /campaigns", c => c.Campaigns.CreateAsync(new UpdateCampaignRequest { Name = "C" })),
            ("GET /campaigns", c => c.Campaigns.ListAsync()),
            ("GET /campaigns/k1", c => c.Campaigns.GetAsync("k1")),
            ("PATCH /campaigns/k1", c => c.Campaigns.UpdateAsync("k1", new UpdateCampaignRequest())),
            ("DELETE /campaigns/k1", c => c.Campaigns.DeleteAsync("k1")),
            ("POST /campaigns/k1/duplicate", c => c.Campaigns.DuplicateAsync("k1")),
            ("POST /campaigns/k1/archive", c => c.Campaigns.ArchiveAsync("k1")),
            ("POST /campaigns/k1/restore", c => c.Campaigns.RestoreAsync("k1")),
            ("PATCH /campaigns/k1", c => c.Campaigns.SetSubjectAsync("k1", "S")),
            ("PATCH /campaigns/k1", c => c.Campaigns.SetSenderAsync("k1", "a@b.co", "A")),
            ("PATCH /campaigns/k1", c => c.Campaigns.SetReplyToAsync("k1", null)),
            ("PATCH /campaigns/k1", c => c.Campaigns.SetPreheaderAsync("k1", "p")),
            ("PATCH /campaigns/k1", c => c.Campaigns.SetTemplateAsync("k1", "t1")),
            ("GET /campaigns/k1/recipient-preview", c => c.Campaigns.RecipientCountAsync("k1")),
            ("GET /campaigns/k1/recipient-preview", c => c.Campaigns.PreviewRecipientsAsync("k1")),
            ("GET /campaigns/k1/validate", c => c.Campaigns.ValidateAsync("k1")),
            ("POST /campaigns/k1/mark-ready", c => c.Campaigns.MarkReadyAsync("k1")),
            ("POST /campaigns/k1/send", c => c.Campaigns.SendAsync("k1")),
            ("POST /campaigns/k1/schedule", c => c.Campaigns.ScheduleAsync("k1")),
            ("POST /campaigns/k1/schedule", c => c.Campaigns.RescheduleAsync("k1")),
            ("PATCH /campaigns/k1", c => c.Campaigns.UnscheduleAsync("k1")),
            ("POST /campaigns/k1/schedule", c => c.Campaigns.SendNowAsync("k1")),
            ("POST /campaigns/k1/cancel", c => c.Campaigns.CancelScheduleAsync("k1")),
            ("POST /campaigns/k1/pause", c => c.Campaigns.PauseAsync("k1")),
            ("POST /campaigns/k1/resume", c => c.Campaigns.ResumeAsync("k1")),
            ("POST /campaigns/k1/cancel", c => c.Campaigns.CancelAsync("k1")),
            ("GET /campaigns/k1/preview", c => c.Campaigns.PreviewAsync("k1")),
            ("GET /campaigns/k1/preview", c => c.Campaigns.RenderAsync("k1")),
            ("GET /campaigns/k1", c => c.Campaigns.StatusAsync("k1")),
            ("GET /campaigns/k1/progress", c => c.Campaigns.ProgressAsync("k1")),
            ("GET /campaigns/k1/analytics", c => c.Campaigns.AnalyticsAsync("k1")),
            ("GET /campaigns/k1/analytics", c => c.Campaigns.OpensAsync("k1")),
            ("GET /campaigns/k1/analytics", c => c.Campaigns.ClicksAsync("k1")),
            ("GET /campaigns/k1/analytics", c => c.Campaigns.BouncesAsync("k1")),
            ("GET /campaigns/k1/analytics", c => c.Campaigns.ComplaintsAsync("k1")),
            ("GET /campaigns/k1/analytics", c => c.Campaigns.UnsubscribesAsync("k1")),
            ("GET /campaigns/k1/analytics", c => c.Campaigns.DeliveriesAsync("k1")),
            ("GET /campaigns/k1/analytics", c => c.Campaigns.DeliveryAsync("k1")),
            ("GET /campaigns/k1/links", c => c.Campaigns.LinksAsync("k1")),
            ("GET /campaigns/k1/events", c => c.Campaigns.EventsAsync("k1")),
            ("GET /campaigns/k1/activities", c => c.Campaigns.ActivityAsync("k1")),
            ("GET /campaigns/k1/timeline", c => c.Campaigns.TimelineAsync("k1")),
            ("GET /campaigns/k1/recipients", c => c.Campaigns.RecipientsAsync("k1")),
            ("PATCH /campaigns/k1", c => c.Campaigns.AddSegmentAsync("k1", "s1")),
            ("PATCH /campaigns/k1", c => c.Campaigns.AddAudienceAsync("k1", "s1")),
            ("PATCH /campaigns/k1", c => c.Campaigns.RemoveAudienceAsync("k1")),
            ("PATCH /campaigns/k1", c => c.Campaigns.RemoveSegmentAsync("k1")),

            ("GET /analytics/overview", c => c.Analytics.OverviewAsync()),
            ("GET /analytics/messages", c => c.Analytics.DeliveriesAsync()),
            ("GET /analytics/engagement", c => c.Analytics.OpensAsync()),
            ("GET /analytics/engagement", c => c.Analytics.ClicksAsync()),
            ("GET /analytics/messages", c => c.Analytics.BouncesAsync()),
            ("GET /analytics/messages", c => c.Analytics.ComplaintsAsync()),
            ("GET /events?event_type=email.unsubscribed", c => c.Analytics.UnsubscribesAsync()),
            ("GET /analytics/messages", c => c.Analytics.UsageAsync()),
            ("GET /analytics/overview", c => c.Analytics.ActivityAsync()),
            ("GET /analytics/messages", c => c.Analytics.MessagesAsync()),
            ("GET /analytics/engagement", c => c.Analytics.EngagementAsync()),
            ("GET /analytics/campaigns", c => c.Analytics.CampaignsAsync()),
            ("GET /analytics/domains", c => c.Analytics.DomainsAsync()),
            ("GET /analytics/projects", c => c.Analytics.ProjectsAsync()),
            ("GET /analytics/providers", c => c.Analytics.ProvidersAsync()),
            ("GET /campaigns/k1/analytics", c => c.Analytics.UsageAsync(new AnalyticsFilters { Campaign = "k1" })),
            ("GET /campaigns/k1/analytics", c => c.Analytics.OpensAsync(new AnalyticsFilters { Campaign = "k1" })),
            ("GET /campaigns/k1/analytics", c => c.Analytics.OverviewAsync(new AnalyticsFilters { Campaign = "k1" })),

            ("GET /events", c => c.Events.ListAsync()),
            ("GET /events/e1", c => c.Events.GetAsync("e1")),
            ("GET /messages/m1/events", c => c.Events.TimelineAsync("m1")),
            ("GET /messages/m1/events", c => c.Events.HistoryAsync("m1")),
            ("GET /delivery-logs/m1", c => c.Events.MessageAsync("m1")),

            ("GET /delivery-logs", c => c.Messages.ListAsync()),
            ("GET /delivery-logs", c => c.Messages.FilterAsync()),
            ("GET /delivery-logs?search=x", c => c.Messages.SearchAsync("x")),
            ("GET /delivery-logs/m1", c => c.Messages.GetAsync("m1")),
            ("GET /messages/m1/events", c => c.Messages.EventsAsync("m1")),
            ("GET /messages/m1/events", c => c.Messages.TimelineAsync("m1")),

            ("POST /webhooks", c => c.Webhooks.CreateAsync(new CreateWebhookRequest { Name = "W" })),
            ("GET /webhooks", c => c.Webhooks.ListAsync()),
            ("GET /webhooks/w1", c => c.Webhooks.GetAsync("w1")),
            ("PATCH /webhooks/w1", c => c.Webhooks.UpdateAsync("w1")),
            ("DELETE /webhooks/w1", c => c.Webhooks.DeleteAsync("w1")),
            ("POST /webhooks/w1/test", c => c.Webhooks.TestAsync("w1")),
            ("POST /webhooks/w1/rotate-secret", c => c.Webhooks.RotateSecretAsync("w1")),
            ("POST /webhooks/w1/enable", c => c.Webhooks.EnableAsync("w1")),
            ("POST /webhooks/w1/disable", c => c.Webhooks.DisableAsync("w1")),
            ("GET /webhooks/w1/deliveries", c => c.Webhooks.DeliveriesAsync("w1")),
            ("GET /webhooks/w1/deliveries", c => c.Webhooks.LogsAsync("w1")),
            ("GET /webhooks/w1/deliveries?status=failed", c => c.Webhooks.FailuresAsync("w1")),
            ("GET /webhook-deliveries/d1", c => c.Webhooks.DeliveryAsync("d1")),
            ("POST /webhooks/w1/replay", c => c.Webhooks.ReplayAsync("w1")),
            ("POST /webhook-deliveries/d1/replay", c => c.Webhooks.RetryAsync("d1")),

            ("GET /suppressions", c => c.Suppressions.ListAsync()),
            ("GET /suppressions/s1", c => c.Suppressions.GetAsync("s1")),
            ("POST /suppressions", c => c.Suppressions.AddAsync(new CreateSuppressionRequest { Email = "a@b.co" })),
            ("DELETE /suppressions/s1", c => c.Suppressions.RemoveAsync("s1")),
            ("POST /suppressions/s1/restore", c => c.Suppressions.RestoreAsync("s1")),
            ("GET /suppressions?search=a@b.co", c => c.Suppressions.CheckAsync("A@b.co")),

            ("GET /contacts/imports", c => c.Imports.ListAsync()),
            ("POST /contacts/import", c => c.Imports.CreateAsync(new CreateImportParams(new MemoryStream("email\na@b.co\n"u8.ToArray())))),
            ("GET /contacts/imports/i1", c => c.Imports.StatusAsync("i1")),
            ("POST /contacts/imports/i1/config", c => c.Imports.ConfigureAsync("i1", new ConfigureContactImportRequest())),
            ("POST /contacts/imports/i1/start", c => c.Imports.StartAsync("i1")),

            ("POST /contacts/export", c => c.Exports.CreateAsync()),
            ("GET /contacts/exports/x1", c => c.Exports.StatusAsync("x1")),
            ("GET /contacts/exports/x1/download", c => c.Exports.DownloadAsync("x1")),
        };
        return cases.Select(c => new object[] { c.Want, c.Call });
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task SendsTheDocumentedRoute(string want, Func<MailerMineClient, Task> call)
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await call(client);

        var (route, query) = want.Contains('?') ? (want[..want.IndexOf('?')], want[(want.IndexOf('?') + 1)..]) : (want, null);
        var last = api.Last;
        Assert.Equal(route, $"{last.Method} {last.ApiPath()}");
        if (query is not null)
        {
            var kv = query.Split('=', 2);
            Assert.Equal(kv[1], last.QueryValue(kv[0]));
        }
    }

    [Fact]
    public void RouteTableCoversEveryPublicMethod()
    {
        // Every method of every resource appears above, except the verification helpers and
        // Imports.CancelAsync (no request) and Contacts.IdentifyAsync (throws without a match;
        // see ResourceTests).
        var source = File.ReadAllText(Path.Combine(RepoPaths.Root, "tests", "MailerMine.Tests", "RoutesTests.cs"));
        var missing = ParityTests.ClientMethods()
            .SelectMany(r => r.Value.Select(m => (Resource: r.Key, Method: m)))
            .Where(x => x.Method is not ("verify" or "verifyHeaders") && $"{x.Resource}.{x.Method}" is not ("imports.cancel" or "contacts.identify"))
            .Where(x => !source.Contains($"c.{char.ToUpperInvariant(x.Resource[0])}{x.Resource[1..]}.{char.ToUpperInvariant(x.Method[0])}{x.Method[1..]}Async("))
            .Select(x => $"{x.Resource}.{x.Method}")
            .ToList();
        Assert.True(missing.Count == 0, "Not in the route table: " + string.Join(", ", missing));
    }
}
