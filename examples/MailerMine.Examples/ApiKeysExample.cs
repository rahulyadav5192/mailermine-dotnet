namespace MailerMine.Examples;

/// <summary>Creates a send-only API key for a project and rotates it.</summary>
public static class ApiKeysExample
{
    public static async Task RunAsync(MailerMineClient client, TextWriter output)
    {
        var projects = await client.Projects.ListAsync();
        var projectId = projects.Count > 0 ? projects[0].Id : (await client.Projects.CreateAsync(new CreateProjectRequest { Name = "Production" })).Data.Id;

        var key = await client.ApiKeys.CreateAsync(projectId, new CreateApiKeyRequest
        {
            Name = "Checkout service",
            Scopes = [.. Scopes.PresetSendingOnly],
        });
        // The secret is returned only on create and rotate: store it now.
        output.WriteLine($"Created key {key.Data.Id}; secret starts {key.Data.Key?[..Math.Min(8, key.Data.Key.Length)]}");

        var rotated = await client.ApiKeys.RotateAsync(projectId, key.Data.Id);
        output.WriteLine($"Rotated; new secret returned: {rotated.Data.Key is not null}");
    }
}
