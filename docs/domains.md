# Domains

You can send only from domains you have verified. Verification proves you own the domain
and sets up DKIM and SPF so mailbox providers trust your email. Full example:
[`DomainsExample.cs`](../examples/MailerMine.Examples/DomainsExample.cs).

## Add a domain

Use a subdomain such as `mail.acme.com` so your sending reputation is separate from your
main domain's.

```csharp
var domain = (await client.Domains.CreateAsync(new CreateDomainRequest { Domain = "mail.acme.com" })).Data;
```

## Publish the DNS records

```csharp
foreach (var r in (await client.Domains.DnsRecordsAsync(domain.Id)).Data)
{
    Console.WriteLine($"{r.RecordType} {r.RecordName} {r.RecordValue} {r.Purpose}");
}
```

Add each record at your DNS provider exactly as shown. `DnsRecordsAsync` reads the records
from the domain (`Domains.GetAsync`), so it costs one request.

## Verify

DNS changes take from a few minutes to a few hours to propagate. Then:

```csharp
var checkedDomain = (await client.Domains.VerifyAsync(domain.Id)).Data;
Console.WriteLine(checkedDomain.Verified
    ? "ready to send"
    : $"{checkedDomain.DkimStatus} {checkedDomain.SpfStatus} {checkedDomain.VerificationError}");
```

`StatusAsync` returns a compact `DomainStatus` (`Status`, `Verified`,
`VerificationStatus`, `DkimStatus`, `SpfStatus`, `TrackingStatus`, `VerificationError`)
without running a new DNS check:

```csharp
var status = (await client.Domains.StatusAsync(domain.Id)).Data;
```

## List and delete

```csharp
await client.Domains.ListAsync();
await client.Domains.DeleteAsync(domainId);
```

Deleting a domain stops all sending from it.
