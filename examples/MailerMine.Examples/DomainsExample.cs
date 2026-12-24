namespace MailerMine.Examples;

/// <summary>Adds a sending domain, prints the DNS records to publish and checks verification.</summary>
public static class DomainsExample
{
    public static async Task RunAsync(MailerMineClient client, TextWriter output)
    {
        var domain = await client.Domains.CreateAsync(new CreateDomainRequest { Domain = "mail.acme.com" });
        output.WriteLine($"Added {domain.Data.Domain} ({domain.Data.Id})");

        var records = await client.Domains.DnsRecordsAsync(domain.Data.Id);
        foreach (var record in records.Data)
        {
            output.WriteLine($"{record.RecordType,-6} {record.Name} {record.Value}");
        }

        // After publishing the records:
        await client.Domains.VerifyAsync(domain.Data.Id);
        var status = await client.Domains.StatusAsync(domain.Data.Id);
        output.WriteLine($"Verified: {status.Data.Verified} (DKIM {status.Data.DkimStatus}, SPF {status.Data.SpfStatus})");
    }
}
