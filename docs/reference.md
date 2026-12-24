# Reference

Every public method, generated from the source by `scripts/reference.py`. Every `...Async`
method also takes an optional `CancellationToken` as its last argument (shown as `ct`).
Request and response classes are in the `MailerMine` namespace.

18 resources, 174 distinct methods (the same list as every MailerMine SDK).

## `client.Emails` (EmailsResource)

| Method | Returns | Description |
|---|---|---|
| `SendAsync(SendEmailRequest request, SendOptions? options = null, CancellationToken ct = default)` | `Task<Response<Message>>` | Queues a transactional email for delivery. |
| `ListAsync(ListMessagesParams? query = null, CancellationToken ct = default)` | `Task<Collection<DeliveryLog>>` | Lists recently sent and queued messages. |
| `GetAsync(string messageId, CancellationToken ct = default)` | `Task<Response<DeliveryLog>>` | Retrieves one message by UUID. |
| `EventsAsync(string messageId, CancellationToken ct = default)` | `Task<Collection<TimelineEvent>>` | Lists the lifecycle events of one message. |

## `client.Projects` (ProjectsResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(CreateProjectRequest request, CancellationToken ct = default)` | `Task<Response<ProjectResource>>` | Creates a project. |
| `ListAsync(ListProjectsParams? query = null, CancellationToken ct = default)` | `Task<Collection<ProjectResource>>` | Lists projects. |
| `GetAsync(string projectId, CancellationToken ct = default)` | `Task<Response<ProjectResource>>` | Retrieves a project. |
| `UpdateAsync(string projectId, UpdateProjectRequest request, CancellationToken ct = default)` | `Task<Response<ProjectResource>>` | Updates a project. |
| `DeleteAsync(string projectId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Deletes a project. |

## `client.ApiKeys` (ApiKeysResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(string projectId, CreateApiKeyRequest request, CancellationToken ct = default)` | `Task<Response<ApiKeyResource>>` | Creates an API key. The plain-text key is returned only once. |
| `ListAsync(string projectId, ListApiKeysParams? query = null, CancellationToken ct = default)` | `Task<Collection<ApiKeyResource>>` | Lists a project's API keys. |
| `GetAsync(string projectId, string apiKeyId, CancellationToken ct = default)` | `Task<Response<ApiKeyResource>>` | Retrieves an API key. |
| `UpdateAsync(string projectId, string apiKeyId, UpdateApiKeyRequest request, CancellationToken ct = default)` | `Task<Response<ApiKeyResource>>` | Updates an API key. |
| `DeleteAsync(string projectId, string apiKeyId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Revokes and deletes an API key. |
| `RotateAsync(string projectId, string apiKeyId, CancellationToken ct = default)` | `Task<Response<ApiKeyResource>>` | Issues a new secret for an API key. The new key is returned only once. |
| `RevealAsync(string projectId, string apiKeyId, CancellationToken ct = default)` | `Task<Response<ApiKeyResource>>` | Returns an API key's plain-text value, where the plan allows it. |

## `client.Domains` (DomainsResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(CreateDomainRequest request, CancellationToken ct = default)` | `Task<Response<DomainResource>>` | Adds a sending domain. |
| `ListAsync(ListDomainsParams? query = null, CancellationToken ct = default)` | `Task<Collection<DomainResource>>` | Lists sending domains. |
| `GetAsync(string domainId, CancellationToken ct = default)` | `Task<Response<DomainResource>>` | Retrieves a domain, including its DNS records. |
| `VerifyAsync(string domainId, CancellationToken ct = default)` | `Task<Response<DomainResource>>` | Re-checks a domain's DNS records. |
| `DnsRecordsAsync(string domainId, CancellationToken ct = default)` | `Task<Response<IReadOnlyList<DnsRecord>>>` | Returns the DNS records to publish for a domain (read from the domain). |
| `StatusAsync(string domainId, CancellationToken ct = default)` | `Task<Response<DomainStatus>>` | Returns a domain's verification summary. |
| `DeleteAsync(string domainId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Removes a domain. |

## `client.Templates` (TemplatesResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(CreateTemplateRequest request, CancellationToken ct = default)` | `Task<Response<TemplateResource>>` | Creates a template. |
| `ListAsync(ListTemplatesParams? query = null, CancellationToken ct = default)` | `Task<Collection<TemplateResource>>` | Lists templates. |
| `GetAsync(string templateId, CancellationToken ct = default)` | `Task<Response<TemplateResource>>` | Retrieves a template. |
| `UpdateAsync(string templateId, UpdateTemplateRequest request, CancellationToken ct = default)` | `Task<Response<TemplateResource>>` | Updates a template. |
| `PreviewAsync(string templateId, PreviewTemplateRequest? request = null, CancellationToken ct = default)` | `Task<Response<TemplatePreview>>` | Renders a template with sample variables. |
| `DuplicateAsync(string templateId, DuplicateTemplateRequest? request = null, CancellationToken ct = default)` | `Task<Response<TemplateResource>>` | Copies a template. |
| `TestAsync(string templateId, TestTemplateRequest request, CancellationToken ct = default)` | `Task<Response<TemplateTest>>` | Sends a test render of a template. `To` (or `Email`) is required. |
| `DeleteAsync(string templateId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Deletes a template. |

## `client.Contacts` (ContactsResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(CreateContactRequest request, CancellationToken ct = default)` | `Task<Response<ContactResource>>` | Creates a contact. The API rejects a duplicate email with a 422; use `UpsertAsync` to update or create. |
| `UpsertAsync(CreateContactRequest request, CancellationToken ct = default)` | `Task<Response<ContactResource>>` | Updates the contact with `request.Email` if one exists (matched case-insensitively), otherwise creates it. |
| `ListAsync(ListContactsParams? query = null, CancellationToken ct = default)` | `Task<Collection<ContactResource>>` | Lists contacts. |
| `GetAsync(string contactId, CancellationToken ct = default)` | `Task<Response<ContactResource>>` | Retrieves a contact. |
| `UpdateAsync(string contactId, UpdateContactRequest request, CancellationToken ct = default)` | `Task<Response<ContactResource>>` | Updates a contact. |
| `DeleteAsync(string contactId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Deletes a contact. |
| `SearchAsync(string search, ListContactsParams? query = null, CancellationToken ct = default)` | `Task<Collection<ContactResource>>` | Lists contacts matching `search` |
| `IdentifyAsync(string email, CancellationToken ct = default)` | `Task<Response<ContactResource>>` | Returns the contact with this email (matched case-insensitively). |
| `SubscribeAsync(string contactId, CancellationToken ct = default)` | `Task<Response<ContactResource>>` | Marks a contact subscribed and active. |
| `UnsubscribeAsync(string contactId, CancellationToken ct = default)` | `Task<Response<ContactResource>>` | Marks a contact unsubscribed. |

## `client.Lists` (ListsResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(CreateListRequest request, CancellationToken ct = default)` | `Task<Response<ListResource>>` | Creates a list. |
| `ListAsync(ListListsParams? query = null, CancellationToken ct = default)` | `Task<Collection<ListResource>>` | Lists lists. |
| `GetAsync(string listId, CancellationToken ct = default)` | `Task<Response<ListResource>>` | Retrieves a list. |
| `UpdateAsync(string listId, UpdateListRequest request, CancellationToken ct = default)` | `Task<Response<ListResource>>` | Updates a list. |
| `DeleteAsync(string listId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Deletes a list. |
| `AddContactAsync(string listId, string contactId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Adds one contact to a list. |
| `AddContactAsync(string listId, IEnumerable<string> contactIds, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Adds contacts to a list. |
| `RemoveContactAsync(string listId, string contactId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Removes one contact from a list. |
| `RemoveContactAsync(string listId, IEnumerable<string> contactIds, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Removes contacts from a list. |

## `client.Segments` (SegmentsResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(CreateSegmentRequest request, CancellationToken ct = default)` | `Task<Response<SegmentResource>>` | Creates a segment. |
| `ListAsync(ListSegmentsParams? query = null, CancellationToken ct = default)` | `Task<Collection<SegmentResource>>` | Lists segments. |
| `GetAsync(string segmentId, CancellationToken ct = default)` | `Task<Response<SegmentResource>>` | Retrieves a segment. |
| `UpdateAsync(string segmentId, UpdateSegmentRequest request, CancellationToken ct = default)` | `Task<Response<SegmentResource>>` | Updates a segment. Rules are optional. |
| `DeleteAsync(string segmentId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Deletes a segment. |
| `PreviewAsync(string segmentId, CancellationToken ct = default)` | `Task<Response<SegmentPreview>>` | Previews a saved segment: its matching count and sample contacts. |
| `PreviewAsync(PreviewSegmentRequestRules rules, CancellationToken ct = default)` | `Task<Response<SegmentPreview>>` | Previews ad-hoc rules without saving a segment. |

## `client.Tags` (TagsResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(CreateTagRequest request, CancellationToken ct = default)` | `Task<Response<TagResource>>` | Creates a tag. |
| `ListAsync(ListTagsParams? query = null, CancellationToken ct = default)` | `Task<Collection<TagResource>>` | Lists tags. |
| `GetAsync(string tagId, CancellationToken ct = default)` | `Task<Response<TagResource>>` | Retrieves a tag. |
| `UpdateAsync(string tagId, UpdateTagRequest request, CancellationToken ct = default)` | `Task<Response<TagResource>>` | Updates a tag. |
| `DeleteAsync(string tagId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Deletes a tag. |
| `AssignAsync(BulkTagContactsRequest request, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Adds tags to contacts. |
| `RemoveAsync(BulkTagContactsRequest request, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Removes tags from contacts. |

## `client.Audiences` (AudiencesResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(AudienceParams request, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Creates a list (default) or a segment. A segment without rules gets an empty "and" group. |
| `ListAsync(ListAudiencesParams? query = null, CancellationToken ct = default)` | `Task<Collection<AudienceResource>>` | Lists all audiences. |
| `GetAsync(string source, string audienceId, CancellationToken ct = default)` | `Task<Response<AudienceResource>>` | Retrieves an audience. |
| `UpdateAsync(string source, string audienceId, AudienceParams? request = null, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Updates a list or segment. Color is ignored for segments and Rules for lists. |
| `DeleteAsync(string source, string audienceId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Deletes a list or segment. |
| `ContactsAsync(string source, string audienceId, ListContactsParams? query = null, CancellationToken ct = default)` | `Task<Collection<ContactResource>>` | Lists an audience's contacts. |
| `AddContactsAsync(string audienceId, string contactId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Adds one contact to a list audience. |
| `AddContactsAsync(string audienceId, IEnumerable<string> contactIds, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Adds contacts to a list audience. |
| `RemoveContactsAsync(string audienceId, string contactId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Removes one contact from a list audience. |
| `RemoveContactsAsync(string audienceId, IEnumerable<string> contactIds, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Removes contacts from a list audience. |

## `client.Campaigns` (CampaignsResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(UpdateCampaignRequest request, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Creates a campaign. Only `Name` is sent on creation; any other field set in `request` |
| `ListAsync(ListCampaignsParams? query = null, CancellationToken ct = default)` | `Task<Collection<CampaignResource>>` | Lists campaigns. |
| `GetAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Retrieves a campaign. |
| `UpdateAsync(string campaignId, UpdateCampaignRequest request, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Updates a campaign's draft configuration. |
| `DeleteAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Deletes a campaign (soft delete; `RestoreAsync` undoes it). |
| `DuplicateAsync(string campaignId, DuplicateCampaignRequest? request = null, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Copies a campaign. |
| `ArchiveAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Archives a campaign. |
| `RestoreAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Restores a deleted or archived campaign. |
| `SetSubjectAsync(string campaignId, string subject, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Sets the subject line. |
| `SetSenderAsync(string campaignId, string fromEmail, string? fromName = null, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Sets the sender address and, when `fromName` |
| `SetReplyToAsync(string campaignId, string? replyTo, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Sets the reply-to address; null clears it. |
| `SetPreheaderAsync(string campaignId, string? preheader, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Sets the inbox preview text; null clears it. |
| `SetTemplateAsync(string campaignId, string templateId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Sets the published template. |
| `RecipientCountAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<RecipientCount>>` | Returns how many contacts the campaign would reach. |
| `PreviewRecipientsAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignRecipientPreview>>` | Estimates the audience and returns sample contacts. |
| `ValidateAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignValidation>>` | Checks whether a campaign is ready to send. |
| `MarkReadyAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Marks a draft campaign ready to send. |
| `SendAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Starts sending a campaign. |
| `ScheduleAsync(string campaignId, ScheduleCampaignParams? schedule = null, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Schedules a campaign. Without parameters: send_immediately false, timezone UTC. |
| `RescheduleAsync(string campaignId, ScheduleCampaignParams? schedule = null, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Alias of `ScheduleAsync`. |
| `UnscheduleAsync(string campaignId, string? timezone = null, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Clears the scheduled time. `timezone` |
| `SendNowAsync(string campaignId, string? timezone = null, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Schedules the campaign for immediate delivery. `timezone` |
| `CancelScheduleAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Alias of `CancelAsync`. |
| `PauseAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Pauses a sending campaign. |
| `ResumeAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Resumes a paused campaign. |
| `CancelAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Cancels a scheduled or sending campaign. |
| `PreviewAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignPreview>>` | Renders the campaign. |
| `RenderAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignPreview>>` | Alias of `PreviewAsync`. |
| `StatusAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns a compact status summary: uuid, status, status_label, send_immediately, scheduled_at, timezone, sent_at, started_at, completed_at, last_processed_at. |
| `ProgressAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignStatistics>>` | Returns live sending counters. |
| `AnalyticsAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignAnalytics>>` | Returns the campaign's delivery and engagement metrics. |
| `OpensAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns opened, unique_opens and open_rate. |
| `ClicksAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns clicked, unique_clicks and click_rate. |
| `BouncesAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns bounced and bounce_rate. |
| `ComplaintsAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns complained and complaint_rate. |
| `UnsubscribesAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns unsubscribed and unsubscribe_rate. |
| `DeliveriesAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns delivered, delivery_rate, sent and failed. |
| `DeliveryAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns delivery-focused metrics. |
| `LinksAsync(string campaignId, CancellationToken ct = default)` | `Task<Collection<CampaignLink>>` | Lists tracked links and their clicks. |
| `EventsAsync(string campaignId, CancellationToken ct = default)` | `Task<Collection<CampaignEvent>>` | Lists the campaign's events. |
| `ActivityAsync(string campaignId, CancellationToken ct = default)` | `Task<Collection<CampaignActivity>>` | Lists the campaign's activity log. |
| `TimelineAsync(string campaignId, CancellationToken ct = default)` | `Task<Collection<CampaignTimeline>>` | Lists the campaign's timeline. |
| `RecipientsAsync(string campaignId, CampaignRecipientsParams? query = null, CancellationToken ct = default)` | `Task<Collection<CampaignRecipient>>` | Lists the campaign's recipients. |
| `AddSegmentAsync(string campaignId, string segmentId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Targets a segment. |
| `AddAudienceAsync(string campaignId, string audienceId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Alias of `AddSegmentAsync`. |
| `RemoveAudienceAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Alias of `RemoveSegmentAsync`. |
| `RemoveSegmentAsync(string campaignId, CancellationToken ct = default)` | `Task<Response<CampaignResource>>` | Clears the targeted segment. |

## `client.Imports` (ImportsResource)

| Method | Returns | Description |
|---|---|---|
| `ListAsync(CancellationToken ct = default)` | `Task<Collection<ImportJob>>` | Lists import jobs. |
| `CreateAsync(CreateImportParams request, CancellationToken ct = default)` | `Task<Response<ImportJob>>` | Uploads a CSV file and creates an import job. |
| `StatusAsync(string importId, CancellationToken ct = default)` | `Task<Response<ImportJobDetail>>` | Retrieves an import job and its progress. |
| `ConfigureAsync(string importId, ConfigureContactImportRequest request, CancellationToken ct = default)` | `Task<Response<ImportJob>>` | Sets an import's column mapping and options. `FieldMappings` maps each CSV column header to a contact field, e.g. `{ ["Email"] = "email", ["Notes"] = "ignore" }`. |
| `StartAsync(string importId, CancellationToken ct = default)` | `Task<Response<ImportJob>>` | Starts a configured import. |
| `CancelAsync(string importId, CancellationToken ct = default)` | `Task<Response<ImportJob>>` | Always throws a `MailerMineException` with status 405: the API cannot cancel imports. Poll `StatusAsync` instead. |

## `client.Exports` (ExportsResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(ExportContactsRequest? request = null, CancellationToken ct = default)` | `Task<Response<ExportJob>>` | Starts a contact export. Pass null to export everything. |
| `StatusAsync(string exportId, CancellationToken ct = default)` | `Task<Response<ExportJob>>` | Retrieves an export job. |
| `DownloadAsync(string exportId, CancellationToken ct = default)` | `Task<Response<string>>` | Returns a finished export as CSV text. |

## `client.Analytics` (AnalyticsResource)

| Method | Returns | Description |
|---|---|---|
| `OverviewAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns headline metrics, or a campaign's analytics with a `Campaign` filter. |
| `DeliveriesAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns sent and delivered totals. |
| `OpensAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns open metrics. |
| `ClicksAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns click metrics. |
| `BouncesAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns bounce totals. |
| `ComplaintsAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns complaint totals. |
| `UnsubscribesAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns `{"count", "events"}` built from `email.unsubscribed` events. |
| `UsageAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<JsonObject>>` | Returns sending totals (sent, delivered, opened, clicked, bounced, complained), or a campaign's delivery metrics with a `Campaign` filter. |
| `ActivityAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Collection<JsonObject>>` | Lists recent activity from the overview. |
| `MessagesAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<AnalyticsMessages>>` | Returns message totals, a per-status breakdown and a daily series. |
| `EngagementAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<AnalyticsEngagement>>` | Returns open and click metrics, including per tracking domain. |
| `CampaignsAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<AnalyticsCampaigns>>` | Returns per-campaign metrics. |
| `DomainsAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<AnalyticsDomains>>` | Returns per-domain metrics. |
| `ProjectsAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<AnalyticsProjects>>` | Returns per-project metrics. |
| `ProvidersAsync(AnalyticsFilters? filters = null, CancellationToken ct = default)` | `Task<Response<AnalyticsProviders>>` | Returns per-provider metrics. |

## `client.Events` (EventsResource)

| Method | Returns | Description |
|---|---|---|
| `ListAsync(ListEventsParams? query = null, CancellationToken ct = default)` | `Task<Collection<TimelineEvent>>` | Lists events across messages and campaigns. |
| `GetAsync(string eventId, CancellationToken ct = default)` | `Task<Response<TimelineEvent>>` | Retrieves one event. |
| `TimelineAsync(string messageId, CancellationToken ct = default)` | `Task<Collection<TimelineEvent>>` | Lists the events of one message. |
| `HistoryAsync(string messageId, CancellationToken ct = default)` | `Task<Collection<TimelineEvent>>` | Alias of `TimelineAsync`. |
| `MessageAsync(string messageId, CancellationToken ct = default)` | `Task<Response<DeliveryLog>>` | Retrieves the message an event belongs to. |

## `client.Messages` (MessagesResource)

| Method | Returns | Description |
|---|---|---|
| `ListAsync(ListMessagesParams? query = null, CancellationToken ct = default)` | `Task<Collection<DeliveryLog>>` | Lists delivery logs. |
| `GetAsync(string messageId, CancellationToken ct = default)` | `Task<Response<DeliveryLog>>` | Retrieves one message. |
| `SearchAsync(string search, ListMessagesParams? query = null, CancellationToken ct = default)` | `Task<Collection<DeliveryLog>>` | Lists messages matching `search` |
| `FilterAsync(ListMessagesParams? query = null, CancellationToken ct = default)` | `Task<Collection<DeliveryLog>>` | Alias of `ListAsync`. |
| `EventsAsync(string messageId, CancellationToken ct = default)` | `Task<Collection<TimelineEvent>>` | Lists the events of one message. |
| `TimelineAsync(string messageId, CancellationToken ct = default)` | `Task<Collection<TimelineEvent>>` | Alias of `EventsAsync`. |

## `client.Webhooks` (WebhooksResource)

| Method | Returns | Description |
|---|---|---|
| `CreateAsync(CreateWebhookRequest request, CancellationToken ct = default)` | `Task<Response<WebhookWithSecret>>` | Creates a webhook. Its signing secret is returned only once. |
| `ListAsync(ListWebhooksParams? query = null, CancellationToken ct = default)` | `Task<Collection<Webhook>>` | Lists webhooks. |
| `GetAsync(string webhookId, CancellationToken ct = default)` | `Task<Response<Webhook>>` | Retrieves a webhook. |
| `UpdateAsync(string webhookId, UpdateWebhookRequest? request = null, CancellationToken ct = default)` | `Task<Response<Webhook>>` | Updates a webhook. |
| `DeleteAsync(string webhookId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Deletes a webhook. |
| `TestAsync(string webhookId, TestWebhookRequest? request = null, CancellationToken ct = default)` | `Task<Response<WebhookDelivery>>` | Queues a test delivery. |
| `RotateSecretAsync(string webhookId, CancellationToken ct = default)` | `Task<Response<WebhookWithSecret>>` | Rotates the signing secret. The new secret is returned only once. |
| `EnableAsync(string webhookId, CancellationToken ct = default)` | `Task<Response<Webhook>>` | Enables a webhook. |
| `DisableAsync(string webhookId, CancellationToken ct = default)` | `Task<Response<Webhook>>` | Disables a webhook. |
| `DeliveriesAsync(string webhookId, ListWebhookDeliveriesParams? query = null, CancellationToken ct = default)` | `Task<Collection<WebhookDelivery>>` | Lists a webhook's deliveries. |
| `DeliveryAsync(string deliveryId, CancellationToken ct = default)` | `Task<Response<WebhookDelivery>>` | Retrieves one delivery. |
| `LogsAsync(string webhookId, ListWebhookDeliveriesParams? query = null, CancellationToken ct = default)` | `Task<Collection<WebhookDelivery>>` | Alias of `DeliveriesAsync`. |
| `FailuresAsync(string webhookId, ListWebhookDeliveriesParams? query = null, CancellationToken ct = default)` | `Task<Collection<WebhookDelivery>>` | Lists a webhook's failed deliveries. |
| `ReplayAsync(string webhookId, ReplayWebhookRequest? request = null, CancellationToken ct = default)` | `Task<Response<WebhookReplay>>` | Replays deliveries in bulk. |
| `RetryAsync(string deliveryId, CancellationToken ct = default)` | `Task<Response<WebhookDelivery>>` | Retries one delivery. |
| `Verify(string payload, string? signature, string? secret, string? timestamp, TimeSpan? tolerance = null)` | `bool` | Same as `WebhookSignature.Verify`. |
| `VerifyHeaders(string payload, Func<string, string?> header, string? secret, TimeSpan? tolerance = null)` | `bool` | Same as `WebhookSignature.VerifyHeaders`. |
| `VerifyHeaders(string payload, IEnumerable<KeyValuePair<string, string>> headers, string? secret, TimeSpan? tolerance = null)` | `bool` | Same as `WebhookSignature.VerifyHeaders`. |

## `client.Suppressions` (SuppressionsResource)

| Method | Returns | Description |
|---|---|---|
| `ListAsync(ListSuppressionsParams? query = null, CancellationToken ct = default)` | `Task<Collection<Suppression>>` | Lists suppressed addresses. |
| `GetAsync(string suppressionId, CancellationToken ct = default)` | `Task<Response<Suppression>>` | Retrieves a suppression. |
| `AddAsync(CreateSuppressionRequest request, CancellationToken ct = default)` | `Task<Response<Suppression>>` | Suppresses an address. |
| `RemoveAsync(string suppressionId, CancellationToken ct = default)` | `Task<Response<DeleteResult>>` | Deletes a suppression. |
| `RestoreAsync(string suppressionId, CancellationToken ct = default)` | `Task<Response<Suppression>>` | Lifts a suppression. |
| `CheckAsync(string email, CancellationToken ct = default)` | `Task<Response<SuppressionCheck>>` | Reports whether an address is suppressed. |
