// Runnable examples. Set MAILERMINE_API_KEY (and optionally MAILERMINE_BASE_URL), then:
//
//   dotnet run --project examples/MailerMine.Examples -- send-email
//
// Run without arguments to list the examples.
using MailerMine;
using MailerMine.Examples;

var examples = new Dictionary<string, Func<MailerMineClient, TextWriter, Task>>
{
    ["send-email"] = SendEmailExample.RunAsync,
    ["templates"] = TemplatesExample.RunAsync,
    ["domains"] = DomainsExample.RunAsync,
    ["contacts"] = ContactsExample.RunAsync,
    ["campaign"] = CampaignExample.RunAsync,
    ["analytics"] = AnalyticsExample.RunAsync,
    ["errors"] = ErrorsExample.RunAsync,
    ["import-export"] = ImportExportExample.RunAsync,
    ["api-keys"] = ApiKeysExample.RunAsync,
    ["webhook-server"] = (_, output) => WebhookServerExample.RunAsync(output, CancellationToken.None),
};

if (args.Length == 0 || !examples.TryGetValue(args[0], out var run))
{
    Console.WriteLine("Usage: dotnet run --project examples/MailerMine.Examples -- <example>");
    Console.WriteLine("Examples: " + string.Join(", ", examples.Keys));
    return 1;
}

using var client = new MailerMineClient(); // reads MAILERMINE_API_KEY
await run(client, Console.Out);
return 0;
