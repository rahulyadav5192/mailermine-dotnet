# Projects and API keys

A **project** is a workspace with its own domains, templates, logs and keys (for example
"production" and "staging"). Every **API key** belongs to one project. Full example:
[`ApiKeysExample.cs`](../examples/MailerMine.Examples/ApiKeysExample.cs).

## Scoped keys

Give each service the narrowest key it needs. If a key leaks, it can only do what its
scopes allow.

```csharp
var key = (await client.ApiKeys.CreateAsync(projectId, new CreateApiKeyRequest
{
    Name = "checkout-service",
    Scopes = [.. Scopes.PresetSendingOnly],
})).Data;
var plainText = key.Secret; // returned only on create and rotate: store it now
```

| Preset | Scopes |
|---|---|
| `Scopes.PresetSendingOnly` | `emails.send` |
| `Scopes.PresetSendingAndLogs` | `emails.send`, `emails.read`, `events.read`, `analytics.read` |
| `Scopes.PresetMarketing` | `contacts.read`, `contacts.write`, `campaigns.read`, `campaigns.write`, `templates.read`, `analytics.read` |

Individual constants: `EmailsSend`, `EmailsRead`, `TemplatesRead`, `TemplatesWrite`,
`DomainsRead`, `DomainsWrite`, `ContactsRead`, `ContactsWrite`, `CampaignsRead`,
`CampaignsWrite`, `AnalyticsRead`, `BillingRead`, `ProjectsRead`, `ProjectsWrite`,
`ApiKeysRead`, `ApiKeysWrite`, `WebhooksRead`, `WebhooksWrite`, `SuppressionsRead`,
`SuppressionsWrite`, `EventsRead`, `Admin` (everything). `Scopes.All` lists them. A
`.write` scope also grants the matching `.read`.

A key without the scope an endpoint needs gets a `MissingScopeException` whose
`MissingScopes` lists what is missing.

## Rotate and revoke

```csharp
await client.ApiKeys.RotateAsync(projectId, keyId);   // new secret, same id and scopes
await client.ApiKeys.UpdateAsync(projectId, keyId, new UpdateApiKeyRequest { Status = "disabled" });
await client.ApiKeys.DeleteAsync(projectId, keyId);
await client.ApiKeys.ListAsync(projectId);            // masked keys, last used time
```

Managing keys needs a key with `api_keys.write` (or `admin`).

## Projects

```csharp
var p = (await client.Projects.CreateAsync(new CreateProjectRequest
{
    Name = "Staging",
    Environment = "staging",
    DefaultSender = "Acme Staging <hello@staging.acme.com>",
})).Data;
await client.Projects.ListAsync();
await client.Projects.UpdateAsync(p.Id, new UpdateProjectRequest { Name = "Staging (EU)" });
await client.Projects.DeleteAsync(p.Id);
```
