using System.Text.Json.Nodes;
using MailerMine.Resources;

namespace MailerMine.Tests;

public class ResourceTests
{
    private static JsonObject Contact(string id, string email) => new() { ["id"] = id, ["email"] = email };

    [Fact]
    public async Task SendDecodesTheMessage()
    {
        var api = new FakeApi().Enqueue(202, FakeApi.Ok(new JsonObject { ["uuid"] = "msg_1", ["status"] = "queued", ["to_emails"] = new JsonArray("a@b.co") }, "Email queued."));
        using var client = TestClients.Create(api);
        var sent = await client.Emails.SendAsync(new SendEmailRequest
        {
            From = "Acme <hello@acme.test>",
            To = ["a@b.co"],
            Subject = "Hi",
            Html = "<p>Hi</p>",
            Tags = ["welcome"],
            Metadata = new() { ["user_id"] = 42 },
            Tracking = new SendEmailRequestTracking { Opens = false },
            Attachments = [new SendEmailRequestAttachmentsItem { Filename = "a.txt", Content = "aGk=" }],
        });
        Assert.Equal("msg_1", sent.Data.Uuid);
        Assert.Equal("queued", sent.Data.Status);
        Assert.Equal("Email queued.", sent.Message);
        Assert.Equal("a@b.co", sent.Data.ToEmails.Single()?.ToString());

        var body = api.Last.Json!.AsObject();
        Assert.Equal(42, (int)body["metadata"]!["user_id"]!);
        Assert.False((bool)body["tracking"]!["opens"]!);
        Assert.Equal("a.txt", (string?)body["attachments"]![0]!["filename"]);
    }

    [Fact]
    public async Task UpsertUpdatesAMatchCaseInsensitivelyOrCreates()
    {
        var api = new FakeApi()
            .Enqueue(200, FakeApi.Page([Contact("c0", "other@x.co"), Contact("c1", "Ada@Example.com")]))
            .Enqueue(200, FakeApi.Ok(Contact("c1", "ada@example.com")));
        using var client = TestClients.Create(api);
        var updated = await client.Contacts.UpsertAsync(new CreateContactRequest { Email = "ada@example.com", FirstName = "Ada" });
        Assert.Equal("c1", updated.Data.Id);
        Assert.Equal("ada@example.com", api.Requests[0].QueryValue("search"));
        Assert.Equal("25", api.Requests[0].QueryValue("per_page"));
        Assert.Equal("PATCH /contacts/c1", $"{api.Last.Method} {api.Last.ApiPath()}");

        var create = new FakeApi().Enqueue(200, FakeApi.Page([])).Enqueue(201, FakeApi.Ok(Contact("c9", "new@x.co")));
        using var creator = TestClients.Create(create);
        await creator.Contacts.UpsertAsync(new CreateContactRequest { Email = "new@x.co" });
        Assert.Equal("POST /contacts", $"{create.Last.Method} {create.Last.ApiPath()}");

        await Assert.ThrowsAsync<ArgumentException>(() => creator.Contacts.UpsertAsync(new CreateContactRequest()));
    }

    [Fact]
    public async Task IdentifyThrowsNotFoundWithoutAMatch()
    {
        var api = new FakeApi().Enqueue(200, FakeApi.Page([Contact("c1", "x@y.co")])).Enqueue(200, FakeApi.Page([Contact("c2", "Ada@b.co")]));
        using var client = TestClients.Create(api);
        var ex = await Assert.ThrowsAsync<NotFoundException>(() => client.Contacts.IdentifyAsync("ada@b.co"));
        Assert.Equal(404, ex.StatusCode);
        var found = await client.Contacts.IdentifyAsync("ada@b.co");
        Assert.Equal("c2", found.Data.Id);
    }

    [Fact]
    public async Task SubscribeAndUnsubscribeSetStatusAndFlag()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await client.Contacts.SubscribeAsync("c1");
        Assert.Equal("""{"status":"active","subscribed":true}""", api.Last.Body);
        await client.Contacts.UnsubscribeAsync("c1");
        Assert.Equal("""{"status":"unsubscribed","subscribed":false}""", api.Last.Body);
    }

    [Fact]
    public async Task SearchDoesNotMutateTheCallersParams()
    {
        var api = new FakeApi(_ => FakeApi.Respond(200, FakeApi.Page([])));
        using var client = TestClients.Create(api);
        var query = new ListContactsParams { Status = "active", PerPage = 5 };
        await client.Contacts.SearchAsync("ada", query);
        Assert.Null(query.Search);
        Assert.Equal("active", api.Last.QueryValue("status"));
        Assert.Equal("5", api.Last.QueryValue("per_page"));
        Assert.Equal("ada", api.Last.QueryValue("search"));
    }

    [Fact]
    public async Task CampaignCreateSendsTheNameThenTheRest()
    {
        var api = new FakeApi()
            .Enqueue(201, FakeApi.Ok(new JsonObject { ["uuid"] = "k1", ["name"] = "Launch" }))
            .Enqueue(200, FakeApi.Ok(new JsonObject { ["uuid"] = "k1", ["name"] = "Launch", ["subject"] = "Hello" }));
        using var client = TestClients.Create(api);
        var res = await client.Campaigns.CreateAsync(new UpdateCampaignRequest { Name = "Launch", Subject = "Hello", SegmentUuid = "s1" });
        Assert.Equal("Hello", res.Data.Subject);
        Assert.Equal("""{"name":"Launch"}""", api.Requests[0].Body);
        Assert.Equal("PATCH /campaigns/k1", $"{api.Last.Method} {api.Last.ApiPath()}");
        Assert.Equal("""{"subject":"Hello","segment_uuid":"s1"}""", api.Last.Body);

        var single = new FakeApi().Enqueue(201, FakeApi.Ok(new JsonObject { ["uuid"] = "k2" }));
        using var c2 = TestClients.Create(single);
        await c2.Campaigns.CreateAsync(new UpdateCampaignRequest { Name = "Only name" });
        Assert.Single(single.Requests);

        await Assert.ThrowsAsync<ArgumentException>(() => c2.Campaigns.CreateAsync(new UpdateCampaignRequest()));
    }

    [Fact]
    public async Task CampaignSettersClearWithNull()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await client.Campaigns.SetReplyToAsync("k1", null);
        Assert.Equal("""{"reply_to":null}""", api.Last.Body);
        await client.Campaigns.SetPreheaderAsync("k1", null);
        Assert.Equal("""{"preview_text":null}""", api.Last.Body);
        await client.Campaigns.SetSenderAsync("k1", "a@b.co");
        Assert.Equal("""{"from_email":"a@b.co"}""", api.Last.Body);
        await client.Campaigns.SetSenderAsync("k1", "a@b.co", "Acme");
        Assert.Equal("""{"from_email":"a@b.co","from_name":"Acme"}""", api.Last.Body);
        await client.Campaigns.RemoveSegmentAsync("k1");
        Assert.Equal("""{"segment_uuid":null}""", api.Last.Body);
    }

    [Fact]
    public async Task SchedulingBodies()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await client.Campaigns.ScheduleAsync("k1");
        Assert.Equal("""{"send_immediately":false,"timezone":"UTC"}""", api.Last.Body);

        await client.Campaigns.ScheduleAsync("k1", new ScheduleCampaignParams { ScheduledAt = new DateTimeOffset(2027, 1, 2, 9, 30, 0, TimeSpan.FromHours(2)), Timezone = "Europe/Berlin" });
        Assert.Equal("""{"send_immediately":false,"timezone":"Europe/Berlin","scheduled_at":"2027-01-02T07:30:00Z"}""", api.Last.Body);

        await client.Campaigns.SendNowAsync("k1");
        Assert.Equal("""{"send_immediately":true,"timezone":"UTC"}""", api.Last.Body);

        await client.Campaigns.UnscheduleAsync("k1");
        Assert.Equal("""{"send_immediately":false,"scheduled_at":null}""", api.Last.Body);
        await client.Campaigns.UnscheduleAsync("k1", "Asia/Kolkata");
        Assert.Equal("""{"send_immediately":false,"scheduled_at":null,"timezone":"Asia/Kolkata"}""", api.Last.Body);
    }

    [Fact]
    public async Task CampaignSlicesAndStatusPickKeys()
    {
        var analytics = new JsonObject { ["opened"] = 10, ["uniqueOpens"] = 7, ["open_rate"] = 0.5, ["clicked"] = 3 };
        var api = new FakeApi(_ => FakeApi.Respond(200, FakeApi.Ok(analytics.DeepClone())));
        using var client = TestClients.Create(api);
        var opens = await client.Campaigns.OpensAsync("k1");
        Assert.Equal("""{"opened":10,"unique_opens":7,"open_rate":0.5}""", opens.Data.ToJsonString());

        api.Fallback = _ => FakeApi.Respond(200, FakeApi.Ok(new JsonObject { ["uuid"] = "k1", ["status"] = "draft", ["name"] = "N", ["timezone"] = "UTC" }));
        var status = await client.Campaigns.StatusAsync("k1");
        Assert.Equal("""{"uuid":"k1","status":"draft","timezone":"UTC"}""", status.Data.ToJsonString());
    }

    [Fact]
    public async Task RecipientCountReadsThePreview()
    {
        var api = new FakeApi().Enqueue(200, FakeApi.Ok(new JsonObject { ["estimated_count"] = 120, ["subscribed_count"] = 100, ["unsubscribed_count"] = 15, ["suppressed_count"] = 5 }));
        using var client = TestClients.Create(api);
        var count = await client.Campaigns.RecipientCountAsync("k1");
        Assert.Equal(120, count.Data.Count);
        Assert.Equal(5, count.Data.SuppressedCount);
    }

    [Fact]
    public async Task AnalyticsSlices()
    {
        var api = new FakeApi()
            .Enqueue(200, FakeApi.Ok(new JsonObject { ["totals"] = new JsonObject { ["sent"] = 9, ["delivered"] = 8, ["bounced"] = 1 } }))
            .Enqueue(200, FakeApi.Ok(new JsonObject { ["opens"] = 4, ["unique_opens"] = 3, ["ctr"] = 0.1 }))
            .Enqueue(200, FakeApi.Page([new JsonObject { ["id"] = "e1" }, new JsonObject { ["id"] = "e2" }]))
            .Enqueue(200, FakeApi.Ok(new JsonObject { ["recentActivity"] = new JsonArray(new JsonObject { ["type"] = "sent" }) }));
        using var client = TestClients.Create(api);

        var bounces = await client.Analytics.BouncesAsync(new AnalyticsFilters { From = "2026-12-01", To = "2026-12-24" });
        Assert.Equal("""{"bounced":1,"sent":9,"delivered":8}""", bounces.Data.ToJsonString());
        Assert.Equal("2026-12-01", api.Last.QueryValue("from"));

        var opens = await client.Analytics.OpensAsync();
        Assert.Equal("""{"opens":4,"unique_opens":3}""", opens.Data.ToJsonString());

        var unsubscribes = await client.Analytics.UnsubscribesAsync(new AnalyticsFilters { PerPage = 10 });
        Assert.Equal(2, (int)unsubscribes.Data["count"]!);
        Assert.Equal("email.unsubscribed", api.Last.QueryValue("event_type"));
        Assert.Equal("10", api.Last.QueryValue("per_page"));

        var activity = await client.Analytics.ActivityAsync();
        Assert.Single(activity);
        Assert.Equal("sent", (string?)activity[0]["type"]);
    }

    [Fact]
    public async Task SuppressionCheckNormalisesAndMatches()
    {
        var api = new FakeApi().Enqueue(200, FakeApi.Page([new JsonObject { ["id"] = "s1", ["email"] = "ada@b.co", ["reason"] = "bounce" }]));
        using var client = TestClients.Create(api);
        var check = await client.Suppressions.CheckAsync("  Ada@B.co ");
        Assert.True(check.Data.Suppressed);
        Assert.Equal("ada@b.co", check.Data.Email);
        Assert.Equal("bounce", check.Data.Suppression!.Reason);
        Assert.Equal("100", api.Last.QueryValue("per_page"));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Suppressions.CheckAsync("not-an-email"));
    }

    [Fact]
    public async Task ImportsConfigureSendsFieldMappingsAsAnObject()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await client.Imports.ConfigureAsync("i1", new ConfigureContactImportRequest
        {
            FieldMappings = new() { ["Email"] = "email", ["First name"] = "first_name", ["Notes"] = "ignore" },
            DuplicateStrategy = "update",
        });
        Assert.Equal("""{"field_mappings":{"Email":"email","First name":"first_name","Notes":"ignore"},"duplicate_strategy":"update"}""", api.Last.Body);
    }

    [Fact]
    public async Task ImportsUploadMultipartAndCancelIsUnsupported()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await client.Imports.CreateAsync(new CreateImportParams(new MemoryStream("email\nada@b.co\n"u8.ToArray()), "people.csv"));
        Assert.StartsWith("multipart/form-data; boundary=", api.Last.ContentType);
        Assert.Contains("filename=\"people.csv\"", api.Last.Body);
        Assert.Contains("ada@b.co", api.Last.Body);

        var path = Path.GetTempFileName();
        await File.WriteAllTextAsync(path, "email\nx@y.co\n");
        try
        {
            await client.Imports.CreateAsync(CreateImportParams.FromPath(path));
            Assert.Contains($"filename=\"{Path.GetFileName(path)}\"", api.Last.Body);
            File.Delete(path); // the SDK closed the file
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        var ex = await Assert.ThrowsAsync<MailerMineException>(() => client.Imports.CancelAsync("i1"));
        Assert.Equal(405, ex.StatusCode);
    }

    [Fact]
    public async Task ExportDownloadReturnsCsvText()
    {
        var api = new FakeApi().Enqueue(_ => FakeApi.Text(200, "email\nada@b.co\n", "text/csv"));
        using var client = TestClients.Create(api);
        var csv = await client.Exports.DownloadAsync("x1");
        Assert.Equal("email\nada@b.co\n", csv.Data);
    }

    [Fact]
    public async Task DomainHelpersReadTheDomain()
    {
        var domain = new JsonObject
        {
            ["id"] = "d1", ["status"] = "verified", ["verified"] = true, ["dkim_status"] = "verified",
            ["dns_records"] = new JsonArray(new JsonObject { ["record_type"] = "TXT", ["name"] = "@", ["value"] = "v=spf1" }),
        };
        var api = new FakeApi(_ => FakeApi.Respond(200, FakeApi.Ok(domain.DeepClone())));
        using var client = TestClients.Create(api);
        var records = await client.Domains.DnsRecordsAsync("d1");
        Assert.Equal("TXT", records.Data[0].RecordType);
        var status = await client.Domains.StatusAsync("d1");
        Assert.True(status.Data.Verified);
        Assert.Equal("verified", status.Data.DkimStatus);
    }

    [Fact]
    public async Task TemplateTestFallsBackToEmail()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await client.Templates.TestAsync("t1", new TestTemplateRequest { Email = "qa@b.co" });
        Assert.Equal("qa@b.co", (string?)api.Last.Json!["to"]);
        await Assert.ThrowsAsync<ArgumentException>(() => client.Templates.TestAsync("t1", new TestTemplateRequest()));
    }

    [Fact]
    public async Task ArgumentChecksHappenBeforeAnyRequest()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await Assert.ThrowsAsync<ArgumentException>(() => client.Tags.AssignAsync(new BulkTagContactsRequest { TagIds = ["t"] }));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Tags.RemoveAsync(new BulkTagContactsRequest { ContactIds = ["c"] }));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Lists.AddContactAsync("l1", Array.Empty<string>()));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Audiences.GetAsync("folder", "a1"));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Audiences.CreateAsync(new AudienceParams { Source = "folder" }));
        Assert.Empty(api.Requests);
    }

    [Fact]
    public async Task AudienceBodies()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await client.Audiences.CreateAsync(new AudienceParams { Source = "segment", Name = "VIP" });
        Assert.Equal("""{"name":"VIP","rules":{"logic":"and","rules":[]}}""", api.Last.Body);
        await client.Audiences.UpdateAsync("segment", "s1", new AudienceParams { Name = "VIP", Color = "#fff" });
        Assert.Equal("""{"name":"VIP"}""", api.Last.Body); // colour is for lists only
        await client.Audiences.RemoveContactsAsync("l1", ["c1", "c2"]);
        Assert.Equal(["c1", "c2"], api.Last.Query.Where(q => q.Key == "ids[]").Select(q => q.Value));
        await client.Lists.RemoveContactAsync("l1", ["c1", "c2"]);
        Assert.Equal("""{"ids":["c1","c2"]}""", api.Last.Body);
    }

    [Fact]
    public async Task EmptyOptionalBodiesAreOmitted()
    {
        var api = new FakeApi();
        using var client = TestClients.Create(api);
        await client.Webhooks.UpdateAsync("w1", new UpdateWebhookRequest());
        Assert.Equal(string.Empty, api.Last.Body);
        await client.Webhooks.UpdateAsync("w1", new UpdateWebhookRequest { IsActive = false });
        Assert.Equal("""{"is_active":false}""", api.Last.Body);
    }

    [Fact]
    public async Task ListsDecodePagination()
    {
        var api = new FakeApi().Enqueue(200, FakeApi.Page([Contact("c1", "a@b.co")], page: 2, perPage: 1, total: 3, lastPage: 3));
        using var client = TestClients.Create(api);
        var page = await client.Contacts.ListAsync(new ListContactsParams { Page = 2, PerPage = 1 });
        Assert.Equal(2, page.Pagination.CurrentPage);
        Assert.Equal(3, page.Pagination.Total);
        Assert.True(page.Pagination.HasNextPage);
        Assert.True(page.Pagination.HasPreviousPage);
        Assert.Equal("c1", page.Single().Id);
        Assert.Contains("\"current_page\":2", page.Raw);
    }

    [Fact]
    public async Task DecodingIsLenient()
    {
        // A string count, a null required number, an object where a string was expected and unknown fields.
        var api = new FakeApi().Enqueue(200, FakeApi.Ok(new JsonObject
        {
            ["uuid"] = "k1",
            ["name"] = new JsonObject { ["unexpected"] = true },
            ["subject"] = "Kept",
            ["estimated_recipients"] = "12",
            ["sent_count"] = null,
            ["brand_new_field"] = new JsonArray(1, 2),
        }));
        using var client = TestClients.Create(api);
        var res = await client.Campaigns.GetAsync("k1");
        Assert.Equal("k1", res.Data.Uuid);
        Assert.Equal("Kept", res.Data.Subject);
        Assert.Equal("", res.Data.Name);
        Assert.Equal(12, res.Data.EstimatedRecipients);
        Assert.Equal(0, res.Data.SentCount);
        Assert.Contains("brand_new_field", res.Raw);
    }

    [Fact]
    public async Task DeleteReportsDeleted()
    {
        var api = new FakeApi().Enqueue(200, new JsonObject { ["success"] = true, ["message"] = "Deleted." });
        using var client = TestClients.Create(api);
        var res = await client.Contacts.DeleteAsync("c1");
        Assert.True(res.Data.Deleted);
        Assert.Equal("Deleted.", res.Message);
    }
}
