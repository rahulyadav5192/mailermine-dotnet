# Suppressions

MailerMine never sends to a suppressed address. Hard bounces, spam complaints and
unsubscribes are added automatically; you can add addresses yourself too.

Reasons (`SuppressionReason`): `bounce`, `complaint`, `unsubscribe`, `manual`.

```csharp
// Before importing a list or sending something important:
var check = (await client.Suppressions.CheckAsync("ada@example.com")).Data;
if (check.Suppressed)
{
    Console.WriteLine($"suppressed: {check.Suppression!.Reason}");
}

await client.Suppressions.AddAsync(new CreateSuppressionRequest
{
    Email = "legal-hold@example.com",
    Reason = SuppressionReason.Manual,
    Notes = "Requested by legal",
});

await client.Suppressions.ListAsync(new ListSuppressionsParams { Reason = "bounce", PerPage = 100 });
await client.Suppressions.RestoreAsync(suppressionId); // allow sending again
await client.Suppressions.RemoveAsync(suppressionId);
```

`CheckAsync` trims and lower-cases the address, and throws `ArgumentException` for a
malformed one without making a request.

Only restore an address after a bounce or complaint if you're sure it's valid and the
person wants your email: sending to bad addresses hurts your domain's reputation.
