# Contacts and audiences

Contacts are the people you send marketing email to. You group them with **lists**
(membership you manage), **tags** (labels), and **segments** (rules evaluated live). An
**audience** is a list or a segment, whichever a campaign targets. Full example:
[`ContactsExample.cs`](../examples/MailerMine.Examples/ContactsExample.cs).

## Contacts

```csharp
// CreateAsync throws ValidationException if the email exists in the project; UpsertAsync updates it instead.
var contact = (await client.Contacts.UpsertAsync(new CreateContactRequest
{
    Email = "ada@example.com",
    FirstName = "Ada",
    LastName = "Lovelace",
    TagNames = ["beta"],             // created if missing
    ListIds = [newsletterId],
    Metadata = new() { ["plan"] = "pro" },
    CustomFields = new() { ["company"] = "Analytical Engines" },
})).Data;

await client.Contacts.GetAsync(contactId);
await client.Contacts.IdentifyAsync("ada@example.com");   // look up by email; NotFoundException if none
await client.Contacts.UpdateAsync(contactId, new UpdateContactRequest { LastName = "King" });
await client.Contacts.UnsubscribeAsync(contactId);
await client.Contacts.SubscribeAsync(contactId);
await client.Contacts.DeleteAsync(contactId);
```

`UpsertAsync` searches for the email first (case-insensitively), then updates or creates,
so it makes two requests.

### Listing and searching

```csharp
var res = await client.Contacts.ListAsync(new ListContactsParams
{
    Status = "active",
    Subscribed = true,
    TagName = "vip",
    Sort = "created_at",
    Direction = "desc",
    PerPage = 100,
    Page = 1,
});
foreach (var c in res)
{
    Console.WriteLine(c.Email);
}

await client.Contacts.SearchAsync("lovelace");
```

`SearchAsync(query, params)` copies `params`, so your object is not modified.

### Pagination

List methods return a `Collection<T>`, an `IReadOnlyList<T>` with `Pagination`
(`CurrentPage`, `PerPage`, `Total`, `LastPage`, `HasNextPage`, `HasPreviousPage`):

```csharp
for (var page = 1; ; page++)
{
    var res = await client.Contacts.ListAsync(new ListContactsParams { PerPage = 100, Page = page });
    Process(res);
    if (!res.Pagination.HasNextPage)
    {
        break;
    }
}
```

## Lists

```csharp
var list = (await client.Lists.CreateAsync(new CreateListRequest { Name = "Newsletter", Color = "#4f46e5" })).Data;
await client.Lists.AddContactAsync(list.Id, [contactId1, contactId2]);   // or one id
await client.Lists.RemoveContactAsync(list.Id, contactId2);
await client.Lists.ListAsync(new ListListsParams { Search = "news" });
```

## Tags

```csharp
var tag = (await client.Tags.CreateAsync(new CreateTagRequest { Name = "vip" })).Data;
await client.Tags.AssignAsync(new BulkTagContactsRequest { ContactIds = ids, TagIds = [tag.Id] });
await client.Tags.RemoveAsync(new BulkTagContactsRequest { ContactIds = ids, TagIds = [tag.Id] });
```

## Segments

A segment is a rule tree that is evaluated whenever it is used, so membership stays
current.

```csharp
var segment = (await client.Segments.CreateAsync(new CreateSegmentRequest
{
    Name = "Engaged VIPs",
    Rules = new CreateSegmentRequestRules
    {
        Logic = "and", // or "or"
        Rules =
        [
            new() { Field = "subscribed", Operator = "equals", Value = true },
            new() { Field = "tags", Operator = "in", Value = new[] { "vip", "beta" } },
            new() { Field = "created_at", Operator = "after", Value = "2026-01-01" },
        ],
    },
})).Data;

// How many contacts match right now (and a sample):
var preview = (await client.Segments.PreviewAsync(segment.Id)).Data;
Console.WriteLine(preview.Count);

// Preview rules before saving them:
await client.Segments.PreviewAsync(new PreviewSegmentRequestRules
{
    Logic = "and",
    Rules = [new() { Field = "status", Operator = "equals", Value = "active" }],
});
```

**Fields:** `email`, `first_name`, `last_name`, `status`, `subscribed`, `source`,
`created_at`, `updated_at`, `lists`, `tags`, `quality_score`, `quality_status`,
`disposable`, `role_account`, `verification_status`, and your custom field keys.

**Operators:** `equals`, `not_equals`, `contains`, `starts_with`, `ends_with`,
`greater_than`, `less_than`, `is_empty`, `is_not_empty`, `in`, `not_in`, `between`,
`before`, `after`.

## Audiences

Audiences give lists and segments one interface. The source is `"list"` or `"segment"`
(`AudiencesResource.SourceList`, `SourceSegment`).

```csharp
await client.Audiences.ListAsync();   // lists and segments together
await client.Audiences.CreateAsync(new AudienceParams { Source = "list", Name = "Webinar signups" });
await client.Audiences.ContactsAsync("segment", segmentId, new ListContactsParams { PerPage = 50 });
await client.Audiences.AddContactsAsync(listId, contactId);   // lists only
await client.Audiences.RemoveContactsAsync(listId, contactId);
```

A segment created through `Audiences` without rules gets an empty `and` group. On update,
`Color` applies only to lists and `Rules` only to segments.

## Importing a CSV

Full example: [`ImportExportExample.cs`](../examples/MailerMine.Examples/ImportExportExample.cs).

```csharp
var job = (await client.Imports.CreateAsync(CreateImportParams.FromPath("contacts.csv"))).Data;

// Map each CSV column header to a contact field.
await client.Imports.ConfigureAsync(job.Id, new ConfigureContactImportRequest
{
    FieldMappings = new()
    {
        ["Email"] = "email",
        ["First name"] = "first_name",
        ["Company"] = "company",
        ["Tags"] = "tags",
        ["Internal"] = "ignore",
    },
    DuplicateStrategy = "update", // skip, update, merge_empty, create_duplicate
    CreateMissingTags = true,
});
await client.Imports.StartAsync(job.Id);

var st = (await client.Imports.StatusAsync(job.Id)).Data; // poll until "completed" or "failed"
```

`new CreateImportParams(stream, "contacts.csv")` uploads from any `Stream` (the SDK does
not dispose it).

Mapping targets: `email` (required), `first_name`, `last_name`, `phone`, `company`,
`country`, `city`, `state`, `job_title`, `birthday`, `audience`, `tags`, `status` (also
sets the subscription), `custom:<field-uuid>`, or `ignore`.

`Imports.CancelAsync` always throws a 405 `MailerMineException`: the API has no endpoint
to cancel an import (the method exists for parity with the other SDKs). An import that has
not been started does nothing until you call `StartAsync`.

## Exporting

```csharp
var export = (await client.Exports.CreateAsync(new ExportContactsRequest { Subscribed = true })).Data;
// poll client.Exports.StatusAsync(id) until Status is "completed", then:
var csv = (await client.Exports.DownloadAsync(export.Id)).Data;
await File.WriteAllTextAsync("contacts.csv", csv);
```
