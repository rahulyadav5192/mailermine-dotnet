using System.Text;
using MailerMine.Resources;

namespace MailerMine.Examples;

/// <summary>Imports contacts from CSV (upload, map columns, start, poll) and exports them back.</summary>
public static class ImportExportExample
{
    public static async Task RunAsync(MailerMineClient client, TextWriter output)
    {
        var csv = "Email,First name,Notes\nada@example.com,Ada,VIP\n";
        var upload = await client.Imports.CreateAsync(new CreateImportParams(new MemoryStream(Encoding.UTF8.GetBytes(csv)), "contacts.csv"));

        await client.Imports.ConfigureAsync(upload.Data.Id, new ConfigureContactImportRequest
        {
            // CSV column header => contact field. "ignore" skips a column.
            FieldMappings = new() { ["Email"] = "email", ["First name"] = "first_name", ["Notes"] = "ignore" },
            DuplicateStrategy = "update",
        });
        await client.Imports.StartAsync(upload.Data.Id);

        var import = await client.Imports.StatusAsync(upload.Data.Id);
        output.WriteLine($"Import {import.Data.Id}: {import.Data.Status} ({import.Data.Progress}%)");

        var export = await client.Exports.CreateAsync();
        var status = await client.Exports.StatusAsync(export.Data.Id);
        if (status.Data.Status == "completed")
        {
            var file = await client.Exports.DownloadAsync(export.Data.Id);
            output.WriteLine(file.Data);
        }
        else
        {
            output.WriteLine($"Export {export.Data.Id} is {status.Data.Status}; poll StatusAsync until completed.");
        }
    }
}
