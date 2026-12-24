using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using MailerMine.Internal;

namespace MailerMine.Resources;

/// <summary>Manages contacts.</summary>
public sealed class ContactsResource : ResourceBase
{
    internal ContactsResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Creates a contact. The API rejects a duplicate email with a 422; use <see cref="UpsertAsync"/> to update or create.</summary>
    public Task<Response<ContactResource>> CreateAsync(CreateContactRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<ContactResource>(new ApiRequest(Operations.CreateContact) { Body = request }, cancellationToken);

    /// <summary>Updates the contact with <c>request.Email</c> if one exists (matched case-insensitively), otherwise creates it.</summary>
    /// <exception cref="ArgumentException">The email is missing.</exception>
    public async Task<Response<ContactResource>> UpsertAsync(CreateContactRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request?.Email))
        {
            throw new ArgumentException("The email field is required for UpsertAsync.", nameof(request));
        }
        var existing = await FindByEmail(request.Email, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            return await CallSingle<ContactResource>(new ApiRequest(Operations.UpdateContact, existing.Id) { Body = request }, cancellationToken).ConfigureAwait(false);
        }
        return await CreateAsync(request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Lists contacts.</summary>
    public Task<Collection<ContactResource>> ListAsync(ListContactsParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<ContactResource>(new ApiRequest(Operations.ListContacts) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves a contact.</summary>
    public Task<Response<ContactResource>> GetAsync(string contactId, CancellationToken cancellationToken = default) =>
        CallSingle<ContactResource>(new ApiRequest(Operations.GetContact, contactId), cancellationToken);

    /// <summary>Updates a contact.</summary>
    public Task<Response<ContactResource>> UpdateAsync(string contactId, UpdateContactRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<ContactResource>(new ApiRequest(Operations.UpdateContact, contactId) { Body = request }, cancellationToken);

    /// <summary>Deletes a contact.</summary>
    public Task<Response<DeleteResult>> DeleteAsync(string contactId, CancellationToken cancellationToken = default) =>
        CallDelete(new ApiRequest(Operations.DeleteContact, contactId), cancellationToken);

    /// <summary>Lists contacts matching <paramref name="search"/>.</summary>
    public Task<Collection<ContactResource>> SearchAsync(string search, ListContactsParams? query = null, CancellationToken cancellationToken = default)
    {
        var p = query?.Clone() ?? new ListContactsParams();
        p.Search = search;
        return ListAsync(p, cancellationToken);
    }

    /// <summary>Returns the contact with this email (matched case-insensitively).</summary>
    /// <exception cref="NotFoundException">No contact has this email.</exception>
    public async Task<Response<ContactResource>> IdentifyAsync(string email, CancellationToken cancellationToken = default)
    {
        var contact = await FindByEmail(email, cancellationToken).ConfigureAwait(false);
        if (contact is null)
        {
            throw new NotFoundException($"No contact found for email [{email}].", 404, null, null);
        }
        return new Response<ContactResource>(contact, "Contact identified.", true, null, string.Empty);
    }

    /// <summary>Marks a contact subscribed and active.</summary>
    public Task<Response<ContactResource>> SubscribeAsync(string contactId, CancellationToken cancellationToken = default) =>
        UpdateAsync(contactId, new UpdateContactRequest { Subscribed = true, Status = "active" }, cancellationToken);

    /// <summary>Marks a contact unsubscribed.</summary>
    public Task<Response<ContactResource>> UnsubscribeAsync(string contactId, CancellationToken cancellationToken = default) =>
        UpdateAsync(contactId, new UpdateContactRequest { Subscribed = false, Status = "unsubscribed" }, cancellationToken);

    private async Task<ContactResource?> FindByEmail(string email, CancellationToken cancellationToken)
    {
        var matches = await ListAsync(new ListContactsParams { Search = email, PerPage = 25 }, cancellationToken).ConfigureAwait(false);
        return matches.FirstOrDefault(c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>Manages static contact lists.</summary>
public sealed class ListsResource : ResourceBase
{
    internal ListsResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Creates a list.</summary>
    public Task<Response<ListResource>> CreateAsync(CreateListRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<ListResource>(new ApiRequest(Operations.CreateList) { Body = request }, cancellationToken);

    /// <summary>Lists lists.</summary>
    public Task<Collection<ListResource>> ListAsync(ListListsParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<ListResource>(new ApiRequest(Operations.ListLists) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves a list.</summary>
    public Task<Response<ListResource>> GetAsync(string listId, CancellationToken cancellationToken = default) =>
        CallSingle<ListResource>(new ApiRequest(Operations.GetList, listId), cancellationToken);

    /// <summary>Updates a list.</summary>
    public Task<Response<ListResource>> UpdateAsync(string listId, UpdateListRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<ListResource>(new ApiRequest(Operations.UpdateList, listId) { Body = request }, cancellationToken);

    /// <summary>Deletes a list.</summary>
    public Task<Response<DeleteResult>> DeleteAsync(string listId, CancellationToken cancellationToken = default) =>
        CallDelete(new ApiRequest(Operations.DeleteList, listId), cancellationToken);

    /// <summary>Adds one contact to a list.</summary>
    public Task<Response<JsonObject>> AddContactAsync(string listId, string contactId, CancellationToken cancellationToken = default) =>
        AddContactAsync(listId, new[] { contactId }, cancellationToken);

    /// <summary>Adds contacts to a list.</summary>
    public Task<Response<JsonObject>> AddContactAsync(string listId, IEnumerable<string> contactIds, CancellationToken cancellationToken = default)
    {
        var ids = RequireIds(contactIds, "At least one contact id is required.");
        return CallSingle<JsonObject>(new ApiRequest(Operations.AddContactsToList, listId) { Body = new ListContactsMembershipRequest { Ids = ids } }, cancellationToken);
    }

    /// <summary>Removes one contact from a list.</summary>
    public Task<Response<JsonObject>> RemoveContactAsync(string listId, string contactId, CancellationToken cancellationToken = default) =>
        RemoveContactAsync(listId, new[] { contactId }, cancellationToken);

    /// <summary>Removes contacts from a list.</summary>
    public Task<Response<JsonObject>> RemoveContactAsync(string listId, IEnumerable<string> contactIds, CancellationToken cancellationToken = default)
    {
        var ids = RequireIds(contactIds, "At least one contact id is required.");
        return CallSingle<JsonObject>(new ApiRequest(Operations.BulkRemoveContactsFromList, listId) { Body = new ListContactsMembershipRequest { Ids = ids } }, cancellationToken);
    }
}

/// <summary>Manages dynamic segments.</summary>
public sealed class SegmentsResource : ResourceBase
{
    internal SegmentsResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Creates a segment.</summary>
    public Task<Response<SegmentResource>> CreateAsync(CreateSegmentRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<SegmentResource>(new ApiRequest(Operations.CreateSegment) { Body = request }, cancellationToken);

    /// <summary>Lists segments.</summary>
    public Task<Collection<SegmentResource>> ListAsync(ListSegmentsParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<SegmentResource>(new ApiRequest(Operations.ListSegments) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves a segment.</summary>
    public Task<Response<SegmentResource>> GetAsync(string segmentId, CancellationToken cancellationToken = default) =>
        CallSingle<SegmentResource>(new ApiRequest(Operations.GetSegment, segmentId), cancellationToken);

    /// <summary>Updates a segment. Rules are optional.</summary>
    public Task<Response<SegmentResource>> UpdateAsync(string segmentId, UpdateSegmentRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<SegmentResource>(new ApiRequest(Operations.UpdateSegment, segmentId) { Body = request }, cancellationToken);

    /// <summary>Deletes a segment.</summary>
    public Task<Response<DeleteResult>> DeleteAsync(string segmentId, CancellationToken cancellationToken = default) =>
        CallDelete(new ApiRequest(Operations.DeleteSegment, segmentId), cancellationToken);

    /// <summary>Previews a saved segment: its matching count and sample contacts.</summary>
    public Task<Response<SegmentPreview>> PreviewAsync(string segmentId, CancellationToken cancellationToken = default) =>
        CallSingle<SegmentPreview>(new ApiRequest(Operations.PreviewSegment, segmentId), cancellationToken);

    /// <summary>Previews ad-hoc rules without saving a segment.</summary>
    public Task<Response<SegmentPreview>> PreviewAsync(PreviewSegmentRequestRules rules, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return CallSingle<SegmentPreview>(new ApiRequest(Operations.PreviewSegmentRules) { Body = new PreviewSegmentRequest { Rules = rules } }, cancellationToken);
    }
}

/// <summary>Manages contact tags.</summary>
public sealed class TagsResource : ResourceBase
{
    internal TagsResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Creates a tag.</summary>
    public Task<Response<TagResource>> CreateAsync(CreateTagRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<TagResource>(new ApiRequest(Operations.CreateTag) { Body = request }, cancellationToken);

    /// <summary>Lists tags.</summary>
    public Task<Collection<TagResource>> ListAsync(ListTagsParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<TagResource>(new ApiRequest(Operations.ListTags) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves a tag.</summary>
    public Task<Response<TagResource>> GetAsync(string tagId, CancellationToken cancellationToken = default) =>
        CallSingle<TagResource>(new ApiRequest(Operations.GetTag, tagId), cancellationToken);

    /// <summary>Updates a tag.</summary>
    public Task<Response<TagResource>> UpdateAsync(string tagId, UpdateTagRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<TagResource>(new ApiRequest(Operations.UpdateTag, tagId) { Body = request }, cancellationToken);

    /// <summary>Deletes a tag.</summary>
    public Task<Response<DeleteResult>> DeleteAsync(string tagId, CancellationToken cancellationToken = default) =>
        CallDelete(new ApiRequest(Operations.DeleteTag, tagId), cancellationToken);

    /// <summary>Adds tags to contacts.</summary>
    public Task<Response<JsonObject>> AssignAsync(BulkTagContactsRequest request, CancellationToken cancellationToken = default)
    {
        CheckAssignment(request);
        return CallSingle<JsonObject>(new ApiRequest(Operations.BulkAssignTags) { Body = request }, cancellationToken);
    }

    /// <summary>Removes tags from contacts.</summary>
    public Task<Response<JsonObject>> RemoveAsync(BulkTagContactsRequest request, CancellationToken cancellationToken = default)
    {
        CheckAssignment(request);
        return CallSingle<JsonObject>(new ApiRequest(Operations.BulkRemoveTags) { Body = request }, cancellationToken);
    }

    private static void CheckAssignment(BulkTagContactsRequest? request)
    {
        if (request is null || request.ContactIds.Count == 0)
        {
            throw new ArgumentException("The contact_ids field must contain at least one id.", nameof(request));
        }
        if (request.TagIds.Count == 0)
        {
            throw new ArgumentException("The tag_ids field must contain at least one id.", nameof(request));
        }
    }
}

/// <summary>Creates or updates an audience. <see cref="Color"/> applies to lists, <see cref="Rules"/> to segments.</summary>
public sealed class AudienceParams
{
    /// <summary><c>"list"</c> (default) or <c>"segment"</c>. Used by <see cref="AudiencesResource.CreateAsync"/> only.</summary>
    public string? Source { get; set; }

    public string? Name { get; set; }

    public string? Description { get; set; }

    public string? Color { get; set; }

    public PreviewSegmentRequestRules? Rules { get; set; }
}

/// <summary>The unified catalog of lists and segments.</summary>
public sealed class AudiencesResource : ResourceBase
{
    /// <summary>The list audience source.</summary>
    public const string SourceList = "list";

    /// <summary>The segment audience source.</summary>
    public const string SourceSegment = "segment";

    internal AudiencesResource(Transport transport) : base(transport)
    {
    }

    private static void CheckSource(string? source)
    {
        if (source != SourceList && source != SourceSegment)
        {
            throw new ArgumentException("The audience source must be \"list\" or \"segment\".", nameof(source));
        }
    }

    /// <summary>Creates a list (default) or a segment. A segment without rules gets an empty "and" group.</summary>
    public Task<Response<JsonObject>> CreateAsync(AudienceParams request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var source = string.IsNullOrEmpty(request.Source) ? SourceList : request.Source;
        CheckSource(source);
        var body = new JsonObject { ["name"] = request.Name ?? string.Empty };
        if (request.Description is not null)
        {
            body["description"] = request.Description;
        }
        if (source == SourceSegment)
        {
            body["rules"] = Json.ToObject(request.Rules ?? new PreviewSegmentRequestRules { Logic = "and" });
            return CallSingle<JsonObject>(new ApiRequest(Operations.CreateSegment) { Body = body }, cancellationToken);
        }
        if (request.Color is not null)
        {
            body["color"] = request.Color;
        }
        return CallSingle<JsonObject>(new ApiRequest(Operations.CreateList) { Body = body }, cancellationToken);
    }

    /// <summary>Lists all audiences.</summary>
    public Task<Collection<AudienceResource>> ListAsync(ListAudiencesParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<AudienceResource>(new ApiRequest(Operations.ListAudiences) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves an audience.</summary>
    public Task<Response<AudienceResource>> GetAsync(string source, string audienceId, CancellationToken cancellationToken = default)
    {
        CheckSource(source);
        return CallSingle<AudienceResource>(new ApiRequest(Operations.GetAudience, source, audienceId), cancellationToken);
    }

    /// <summary>Updates a list or segment. Color is ignored for segments and Rules for lists.</summary>
    public Task<Response<JsonObject>> UpdateAsync(string source, string audienceId, AudienceParams? request = null, CancellationToken cancellationToken = default)
    {
        CheckSource(source);
        var body = new JsonObject();
        if (request is not null)
        {
            if (!string.IsNullOrEmpty(request.Name))
            {
                body["name"] = request.Name;
            }
            if (request.Description is not null)
            {
                body["description"] = request.Description;
            }
            if (source == SourceSegment && request.Rules is not null)
            {
                body["rules"] = Json.ToObject(request.Rules);
            }
            if (source == SourceList && request.Color is not null)
            {
                body["color"] = request.Color;
            }
        }
        var operation = source == SourceSegment ? Operations.UpdateSegment : Operations.UpdateList;
        return CallSingle<JsonObject>(new ApiRequest(operation, audienceId) { Body = body }, cancellationToken);
    }

    /// <summary>Deletes a list or segment.</summary>
    public Task<Response<DeleteResult>> DeleteAsync(string source, string audienceId, CancellationToken cancellationToken = default)
    {
        CheckSource(source);
        var operation = source == SourceSegment ? Operations.DeleteSegment : Operations.DeleteList;
        return CallDelete(new ApiRequest(operation, audienceId), cancellationToken);
    }

    /// <summary>Lists an audience's contacts.</summary>
    public Task<Collection<ContactResource>> ContactsAsync(string source, string audienceId, ListContactsParams? query = null, CancellationToken cancellationToken = default)
    {
        CheckSource(source);
        var p = query?.Clone() ?? new ListContactsParams();
        if (source == SourceSegment)
        {
            p.Segment = audienceId;
        }
        else
        {
            p.List = audienceId;
        }
        return CallList<ContactResource>(new ApiRequest(Operations.ListContacts) { Query = p.ToQuery() }, cancellationToken);
    }

    /// <summary>Adds one contact to a list audience.</summary>
    public Task<Response<JsonObject>> AddContactsAsync(string audienceId, string contactId, CancellationToken cancellationToken = default) =>
        AddContactsAsync(audienceId, new[] { contactId }, cancellationToken);

    /// <summary>Adds contacts to a list audience.</summary>
    public Task<Response<JsonObject>> AddContactsAsync(string audienceId, IEnumerable<string> contactIds, CancellationToken cancellationToken = default)
    {
        var ids = RequireIds(contactIds, "At least one contact id is required.");
        return CallSingle<JsonObject>(new ApiRequest(Operations.AddAudienceMembers, SourceList, audienceId) { Body = new ListContactsMembershipRequest { Ids = ids } }, cancellationToken);
    }

    /// <summary>Removes one contact from a list audience.</summary>
    public Task<Response<JsonObject>> RemoveContactsAsync(string audienceId, string contactId, CancellationToken cancellationToken = default) =>
        RemoveContactsAsync(audienceId, new[] { contactId }, cancellationToken);

    /// <summary>Removes contacts from a list audience.</summary>
    public Task<Response<JsonObject>> RemoveContactsAsync(string audienceId, IEnumerable<string> contactIds, CancellationToken cancellationToken = default)
    {
        var ids = RequireIds(contactIds, "At least one contact id is required.");
        var query = ids.Select(id => new KeyValuePair<string, string>("ids[]", id)).ToList();
        return CallSingle<JsonObject>(new ApiRequest(Operations.RemoveAudienceMembers, SourceList, audienceId) { Query = query }, cancellationToken);
    }
}

/// <summary>A CSV file of contacts to upload with <see cref="ImportsResource.CreateAsync"/>.</summary>
public sealed class CreateImportParams
{
    /// <summary>Creates upload parameters from a stream, which is read fully before the request is sent.</summary>
    public CreateImportParams(Stream file, string fileName = "contacts.csv")
    {
        File = file ?? throw new ArgumentNullException(nameof(file));
        FileName = string.IsNullOrWhiteSpace(fileName) ? "contacts.csv" : fileName;
    }

    /// <summary>Opens a CSV file on disk. The stream is disposed after the upload.</summary>
    public static CreateImportParams FromPath(string path) =>
        new(System.IO.File.OpenRead(path), Path.GetFileName(path)) { DisposeAfterUpload = true };

    /// <summary>The CSV content.</summary>
    public Stream File { get; }

    /// <summary>The multipart file name. Defaults to <c>contacts.csv</c>.</summary>
    public string FileName { get; }

    internal bool DisposeAfterUpload { get; init; }
}

/// <summary>Manages contact import jobs: upload a CSV, configure the column mapping, start, then poll the status.</summary>
public sealed class ImportsResource : ResourceBase
{
    internal ImportsResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Lists import jobs.</summary>
    public Task<Collection<ImportJob>> ListAsync(CancellationToken cancellationToken = default) =>
        CallList<ImportJob>(new ApiRequest(Operations.ListContactImports), cancellationToken);

    /// <summary>Uploads a CSV file and creates an import job.</summary>
    public async Task<Response<ImportJob>> CreateAsync(CreateImportParams request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        byte[] content;
        try
        {
            using var buffer = new MemoryStream();
            await request.File.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            content = buffer.ToArray();
        }
        finally
        {
            if (request.DisposeAfterUpload)
            {
                await request.File.DisposeAsync().ConfigureAwait(false);
            }
        }
        return await CallSingle<ImportJob>(new ApiRequest(Operations.ImportContacts) { File = new FilePart("file", request.FileName, content) }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Retrieves an import job and its progress.</summary>
    public Task<Response<ImportJobDetail>> StatusAsync(string importId, CancellationToken cancellationToken = default) =>
        CallSingle<ImportJobDetail>(new ApiRequest(Operations.GetContactImport, importId), cancellationToken);

    /// <summary>
    /// Sets an import's column mapping and options. <c>FieldMappings</c> maps each CSV column
    /// header to a contact field, e.g. <c>{ ["Email"] = "email", ["Notes"] = "ignore" }</c>.
    /// </summary>
    public Task<Response<ImportJob>> ConfigureAsync(string importId, ConfigureContactImportRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<ImportJob>(new ApiRequest(Operations.ConfigureContactImport, importId) { Body = request }, cancellationToken);

    /// <summary>Starts a configured import.</summary>
    public Task<Response<ImportJob>> StartAsync(string importId, CancellationToken cancellationToken = default) =>
        CallSingle<ImportJob>(new ApiRequest(Operations.StartContactImport, importId), cancellationToken);

    /// <summary>Always throws a <see cref="MailerMineException"/> with status 405: the API cannot cancel imports. Poll <see cref="StatusAsync"/> instead.</summary>
    public Task<Response<ImportJob>> CancelAsync(string importId, CancellationToken cancellationToken = default) =>
        Task.FromException<Response<ImportJob>>(new MailerMineException(
            $"MailerMine does not support cancelling import [{importId}]. Poll StatusAsync() instead.", 405));
}

/// <summary>Manages contact export jobs.</summary>
public sealed class ExportsResource : ResourceBase
{
    internal ExportsResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Starts a contact export. Pass null to export everything.</summary>
    public Task<Response<ExportJob>> CreateAsync(ExportContactsRequest? request = null, CancellationToken cancellationToken = default) =>
        CallSingle<ExportJob>(new ApiRequest(Operations.ExportContacts) { Body = request }, cancellationToken);

    /// <summary>Retrieves an export job.</summary>
    public Task<Response<ExportJob>> StatusAsync(string exportId, CancellationToken cancellationToken = default) =>
        CallSingle<ExportJob>(new ApiRequest(Operations.GetContactExport, exportId), cancellationToken);

    /// <summary>Returns a finished export as CSV text.</summary>
    public Task<Response<string>> DownloadAsync(string exportId, CancellationToken cancellationToken = default) =>
        CallText(new ApiRequest(Operations.DownloadContactExport, exportId), cancellationToken);
}
