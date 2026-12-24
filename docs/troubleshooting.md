# Troubleshooting

**`ArgumentException: An API key is required`.** The key is empty, usually because
`MAILERMINE_API_KEY` isn't set in the process that runs your code (launch profiles,
containers and IIS app pools have their own environment).

**`AuthenticationException` (401).** The key is wrong, revoked, disabled or expired. Keys
start with `mailermine_`. Check it in the dashboard under API Keys.

**`MissingScopeException` (403).** The key works but lacks a scope; `MissingScopes` says
which. Create a key with that scope, or use `Scopes.Admin` for administration scripts.

**`PlanException` (403).** The feature isn't on your plan (for example custom headers or
marketing), or you've reached a plan limit.

**`ValidationException` (422) when sending.** Print `Errors`. Common causes: the `From`
domain isn't verified, no `Subject`/`Html`/`Text` and no `TemplateId`, an invalid address,
an attachment over the size limit or with a blocked extension, or an idempotency key
reused with a different body.

**The email was accepted but never arrived.** `SendAsync` returning means *queued*, not
delivered. Check `client.Emails.EventsAsync(uuid)`: a `bounced`, `failed` or `suppressed`
event explains it. Check the recipient with `client.Suppressions.CheckAsync`. Check the
spam folder, and that your domain's DKIM and SPF records are still in place
(`client.Domains.VerifyAsync`).

**Domain verification fails.** DNS can take hours to propagate. Compare what's published
(`dig TXT <record name>` or `nslookup -type=TXT <record name>`) with
`client.Domains.DnsRecordsAsync`. Some DNS providers append your domain to the record name
automatically; enter only the part before your domain in that case.

**Webhook signatures never verify.** Verify the raw request body, before model binding
(read `Request.Body` as a string). Use the signing secret of *that* endpoint (each
endpoint has its own; `RotateSecretAsync` changes it). If your server's clock is off by
more than five minutes, timestamps are rejected: fix the clock rather than raising the
tolerance.

**The same webhook event arrives twice.** Expected: deliveries are retried until your
endpoint returns 2xx in time. Deduplicate on the event `Id`.

**An import finished but no contacts were added.** `FieldMappings` keys must be the exact
CSV column headers, and one column must map to `email`.

**`The request timed out after 30 seconds.`** Each attempt hit `Timeout` and retries ran
out. A timeout on `Emails.SendAsync` almost always means a network problem between you and
MailerMine (a proxy, a firewall, DNS). If you passed your own `HttpClient`, check that its
`Timeout` is not shorter than the SDK's.

**`TaskCanceledException` / `OperationCanceledException`.** Your `CancellationToken` was
cancelled (for example the HTTP request that triggered the call was aborted). Timeouts are
reported as `MailerMineException`, not as cancellations.

**Seeing new API fields.** Model classes ignore fields this SDK version doesn't know. Read
them from `Raw` (the full JSON body) or upgrade the SDK.

**Debugging requests.** Pass an `HttpClient` with a logging `DelegatingHandler`, or use
`IHttpClientFactory` logging. Never log the `Authorization` header.

Still stuck? Email [support@mailermine.com](mailto:support@mailermine.com) with the message
UUID or request time. For security issues, see [SECURITY.md](../SECURITY.md).
