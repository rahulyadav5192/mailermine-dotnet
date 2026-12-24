using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using MailerMine.Internal;

namespace MailerMine.Resources;

/// <summary>Options for <see cref="EmailsResource.SendAsync"/>.</summary>
public sealed class SendOptions
{
    /// <summary>
    /// The Idempotency-Key header (1 to 255 characters), so retries from your own code never
    /// send the same email twice. Without it the SDK adds a random key that is reused across
    /// its automatic retries.
    /// </summary>
    public string? IdempotencyKey { get; set; }
}

/// <summary>Sends transactional email and reads sent messages.</summary>
public sealed class EmailsResource : ResourceBase
{
    internal EmailsResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Queues a transactional email for delivery.</summary>
    /// <exception cref="ArgumentException">The request is null or the idempotency key is empty or too long.</exception>
    public Task<Response<Message>> SendAsync(SendEmailRequest request, SendOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var key = options?.IdempotencyKey;
        if (key is not null && (key.Length == 0 || key.Length > 255))
        {
            throw new ArgumentException("The idempotency key must be a non-empty string of at most 255 characters.", nameof(options));
        }
        return CallSingle<Message>(new ApiRequest(Operations.SendEmail) { Body = request, IdempotencyKey = key }, cancellationToken);
    }

    /// <summary>Lists recently sent and queued messages.</summary>
    public Task<Collection<DeliveryLog>> ListAsync(ListMessagesParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<DeliveryLog>(new ApiRequest(Operations.ListMessages) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves one message by UUID.</summary>
    public Task<Response<DeliveryLog>> GetAsync(string messageId, CancellationToken cancellationToken = default) =>
        CallSingle<DeliveryLog>(new ApiRequest(Operations.GetMessage, messageId), cancellationToken);

    /// <summary>Lists the lifecycle events of one message.</summary>
    public Task<Collection<TimelineEvent>> EventsAsync(string messageId, CancellationToken cancellationToken = default) =>
        CallList<TimelineEvent>(new ApiRequest(Operations.MessageEvents, messageId), cancellationToken);
}

/// <summary>Manages workspace projects.</summary>
public sealed class ProjectsResource : ResourceBase
{
    internal ProjectsResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Creates a project.</summary>
    public Task<Response<ProjectResource>> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<ProjectResource>(new ApiRequest(Operations.CreateProject) { Body = request }, cancellationToken);

    /// <summary>Lists projects.</summary>
    public Task<Collection<ProjectResource>> ListAsync(ListProjectsParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<ProjectResource>(new ApiRequest(Operations.ListProjects) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves a project.</summary>
    public Task<Response<ProjectResource>> GetAsync(string projectId, CancellationToken cancellationToken = default) =>
        CallSingle<ProjectResource>(new ApiRequest(Operations.GetProject, projectId), cancellationToken);

    /// <summary>Updates a project.</summary>
    public Task<Response<ProjectResource>> UpdateAsync(string projectId, UpdateProjectRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<ProjectResource>(new ApiRequest(Operations.UpdateProject, projectId) { Body = request }, cancellationToken);

    /// <summary>Deletes a project.</summary>
    public Task<Response<DeleteResult>> DeleteAsync(string projectId, CancellationToken cancellationToken = default) =>
        CallDelete(new ApiRequest(Operations.DeleteProject, projectId), cancellationToken);
}

/// <summary>Manages a project's API keys.</summary>
public sealed class ApiKeysResource : ResourceBase
{
    internal ApiKeysResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Creates an API key. The plain-text key is returned only once.</summary>
    public Task<Response<ApiKeyResource>> CreateAsync(string projectId, CreateApiKeyRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<ApiKeyResource>(new ApiRequest(Operations.CreateApiKey, projectId) { Body = request }, cancellationToken);

    /// <summary>Lists a project's API keys.</summary>
    public Task<Collection<ApiKeyResource>> ListAsync(string projectId, ListApiKeysParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<ApiKeyResource>(new ApiRequest(Operations.ListApiKeys, projectId) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves an API key.</summary>
    public Task<Response<ApiKeyResource>> GetAsync(string projectId, string apiKeyId, CancellationToken cancellationToken = default) =>
        CallSingle<ApiKeyResource>(new ApiRequest(Operations.GetApiKey, projectId, apiKeyId), cancellationToken);

    /// <summary>Updates an API key.</summary>
    public Task<Response<ApiKeyResource>> UpdateAsync(string projectId, string apiKeyId, UpdateApiKeyRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<ApiKeyResource>(new ApiRequest(Operations.UpdateApiKey, projectId, apiKeyId) { Body = request }, cancellationToken);

    /// <summary>Revokes and deletes an API key.</summary>
    public Task<Response<DeleteResult>> DeleteAsync(string projectId, string apiKeyId, CancellationToken cancellationToken = default) =>
        CallDelete(new ApiRequest(Operations.DeleteApiKey, projectId, apiKeyId), cancellationToken);

    /// <summary>Issues a new secret for an API key. The new key is returned only once.</summary>
    public Task<Response<ApiKeyResource>> RotateAsync(string projectId, string apiKeyId, CancellationToken cancellationToken = default) =>
        CallSingle<ApiKeyResource>(new ApiRequest(Operations.RotateApiKey, projectId, apiKeyId), cancellationToken);

    /// <summary>Returns an API key's plain-text value, where the plan allows it.</summary>
    public Task<Response<ApiKeyResource>> RevealAsync(string projectId, string apiKeyId, CancellationToken cancellationToken = default) =>
        CallSingle<ApiKeyResource>(new ApiRequest(Operations.RevealApiKey, projectId, apiKeyId), cancellationToken);
}

/// <summary>A domain's verification summary, returned by <see cref="DomainsResource.StatusAsync"/>.</summary>
public sealed class DomainStatus
{
    public string Status { get; init; } = "";
    public bool Verified { get; init; }
    public string VerificationStatus { get; init; } = "";
    public string DnsStatus { get; init; } = "";
    public string DkimStatus { get; init; } = "";
    public string SpfStatus { get; init; } = "";
    public string TrackingStatus { get; init; } = "";
    public string? LastCheckedAt { get; init; }
    public string? VerificationError { get; init; }
}

/// <summary>Manages sending domains.</summary>
public sealed class DomainsResource : ResourceBase
{
    internal DomainsResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Adds a sending domain.</summary>
    public Task<Response<DomainResource>> CreateAsync(CreateDomainRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<DomainResource>(new ApiRequest(Operations.CreateDomain) { Body = request }, cancellationToken);

    /// <summary>Lists sending domains.</summary>
    public Task<Collection<DomainResource>> ListAsync(ListDomainsParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<DomainResource>(new ApiRequest(Operations.ListDomains) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves a domain, including its DNS records.</summary>
    public Task<Response<DomainResource>> GetAsync(string domainId, CancellationToken cancellationToken = default) =>
        CallSingle<DomainResource>(new ApiRequest(Operations.GetDomain, domainId), cancellationToken);

    /// <summary>Re-checks a domain's DNS records.</summary>
    public Task<Response<DomainResource>> VerifyAsync(string domainId, CancellationToken cancellationToken = default) =>
        CallSingle<DomainResource>(new ApiRequest(Operations.VerifyDomain, domainId), cancellationToken);

    /// <summary>Returns the DNS records to publish for a domain (read from the domain).</summary>
    public async Task<Response<IReadOnlyList<DnsRecord>>> DnsRecordsAsync(string domainId, CancellationToken cancellationToken = default)
    {
        var domain = await GetAsync(domainId, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<DnsRecord> records = domain.Data?.DnsRecords ?? new List<DnsRecord>();
        return domain.With(records);
    }

    /// <summary>Returns a domain's verification summary.</summary>
    public async Task<Response<DomainStatus>> StatusAsync(string domainId, CancellationToken cancellationToken = default)
    {
        var domain = await GetAsync(domainId, cancellationToken).ConfigureAwait(false);
        var d = domain.Data ?? new DomainResource();
        return domain.With(new DomainStatus
        {
            Status = d.Status,
            Verified = d.Verified,
            VerificationStatus = d.VerificationStatus,
            DnsStatus = d.DnsStatus,
            DkimStatus = d.DkimStatus,
            SpfStatus = d.SpfStatus,
            TrackingStatus = d.TrackingStatus,
            LastCheckedAt = d.LastCheckedAt,
            VerificationError = d.VerificationError,
        });
    }

    /// <summary>Removes a domain.</summary>
    public Task<Response<DeleteResult>> DeleteAsync(string domainId, CancellationToken cancellationToken = default) =>
        CallDelete(new ApiRequest(Operations.DeleteDomain, domainId), cancellationToken);
}

/// <summary>Manages email templates.</summary>
public sealed class TemplatesResource : ResourceBase
{
    internal TemplatesResource(Transport transport) : base(transport)
    {
    }

    /// <summary>Creates a template.</summary>
    public Task<Response<TemplateResource>> CreateAsync(CreateTemplateRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<TemplateResource>(new ApiRequest(Operations.CreateTemplate) { Body = request }, cancellationToken);

    /// <summary>Lists templates.</summary>
    public Task<Collection<TemplateResource>> ListAsync(ListTemplatesParams? query = null, CancellationToken cancellationToken = default) =>
        CallList<TemplateResource>(new ApiRequest(Operations.ListTemplates) { Query = query?.ToQuery() }, cancellationToken);

    /// <summary>Retrieves a template.</summary>
    public Task<Response<TemplateResource>> GetAsync(string templateId, CancellationToken cancellationToken = default) =>
        CallSingle<TemplateResource>(new ApiRequest(Operations.GetTemplate, templateId), cancellationToken);

    /// <summary>Updates a template.</summary>
    public Task<Response<TemplateResource>> UpdateAsync(string templateId, UpdateTemplateRequest request, CancellationToken cancellationToken = default) =>
        CallSingle<TemplateResource>(new ApiRequest(Operations.UpdateTemplate, templateId) { Body = request }, cancellationToken);

    /// <summary>Renders a template with sample variables.</summary>
    public Task<Response<TemplatePreview>> PreviewAsync(string templateId, PreviewTemplateRequest? request = null, CancellationToken cancellationToken = default) =>
        CallSingle<TemplatePreview>(new ApiRequest(Operations.PreviewTemplate, templateId) { Body = request ?? new PreviewTemplateRequest() }, cancellationToken);

    /// <summary>Copies a template.</summary>
    public Task<Response<TemplateResource>> DuplicateAsync(string templateId, DuplicateTemplateRequest? request = null, CancellationToken cancellationToken = default) =>
        CallSingle<TemplateResource>(new ApiRequest(Operations.DuplicateTemplate, templateId) { Body = request ?? new DuplicateTemplateRequest() }, cancellationToken);

    /// <summary>Sends a test render of a template. <c>To</c> (or <c>Email</c>) is required.</summary>
    /// <exception cref="ArgumentException">Neither <c>To</c> nor <c>Email</c> is set.</exception>
    public Task<Response<TemplateTest>> TestAsync(string templateId, TestTemplateRequest request, CancellationToken cancellationToken = default)
    {
        var body = Json.ToObject(request);
        var to = string.IsNullOrWhiteSpace(request?.To) ? request?.Email : request.To;
        if (string.IsNullOrWhiteSpace(to))
        {
            throw new ArgumentException("The to field is required.", nameof(request));
        }
        body["to"] = to;
        return CallSingle<TemplateTest>(new ApiRequest(Operations.TestTemplate, templateId) { Body = body }, cancellationToken);
    }

    /// <summary>Deletes a template.</summary>
    public Task<Response<DeleteResult>> DeleteAsync(string templateId, CancellationToken cancellationToken = default) =>
        CallDelete(new ApiRequest(Operations.DeleteTemplate, templateId), cancellationToken);
}
