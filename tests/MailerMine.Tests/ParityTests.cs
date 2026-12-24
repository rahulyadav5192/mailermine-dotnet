using System.Reflection;
using System.Text.RegularExpressions;

namespace MailerMine.Tests;

public static class RepoPaths
{
    public static string Root
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "openapi.json")))
            {
                dir = dir.Parent;
            }
            return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
        }
    }
}

public class ParityTests
{
    /// <summary>
    /// The Node SDK's public method list per resource: the cross-SDK parity reference, also
    /// held by the Python (tests/test_parity.py), Go and Ruby SDKs.
    /// </summary>
    public static readonly Dictionary<string, string[]> NodePublicApi = new()
    {
        ["emails"] = ["send", "list", "get", "events"],
        ["projects"] = ["create", "list", "get", "update", "delete"],
        ["apiKeys"] = ["create", "list", "get", "update", "delete", "rotate", "reveal"],
        ["domains"] = ["create", "list", "get", "verify", "dnsRecords", "status", "delete"],
        ["templates"] = ["create", "list", "get", "update", "preview", "duplicate", "test", "delete"],
        ["contacts"] = ["create", "upsert", "list", "get", "update", "delete", "search", "identify", "subscribe", "unsubscribe"],
        ["lists"] = ["create", "list", "get", "update", "delete", "addContact", "removeContact"],
        ["segments"] = ["create", "list", "get", "update", "delete", "preview"],
        ["tags"] = ["create", "list", "get", "update", "delete", "assign", "remove"],
        ["audiences"] = ["create", "list", "get", "update", "delete", "contacts", "addContacts", "removeContacts"],
        ["campaigns"] =
        [
            "create", "list", "get", "update", "delete", "duplicate", "archive", "restore", "setSubject",
            "setSender", "setReplyTo", "setPreheader", "setTemplate", "recipientCount", "previewRecipients", "validate",
            "markReady", "send", "schedule", "reschedule", "unschedule", "sendNow", "cancelSchedule", "pause", "resume",
            "cancel", "preview", "render", "status", "progress", "analytics", "opens", "clicks", "bounces", "complaints",
            "unsubscribes", "deliveries", "delivery", "links", "events", "activity", "timeline", "recipients",
            "addSegment", "addAudience", "removeAudience", "removeSegment",
        ],
        ["analytics"] =
        [
            "overview", "deliveries", "opens", "clicks", "bounces", "complaints", "unsubscribes", "usage",
            "activity", "messages", "engagement", "campaigns", "domains", "projects", "providers",
        ],
        ["events"] = ["list", "get", "timeline", "history", "message"],
        ["messages"] = ["list", "get", "search", "filter", "events", "timeline"],
        ["webhooks"] =
        [
            "create", "list", "get", "update", "delete", "test", "rotateSecret", "enable", "disable",
            "deliveries", "delivery", "logs", "failures", "replay", "retry", "verify", "verifyHeaders",
        ],
        ["suppressions"] = ["list", "get", "add", "remove", "restore", "check"],
        ["imports"] = ["list", "create", "status", "configure", "start", "cancel"],
        ["exports"] = ["create", "status", "download"],
    };

    /// <summary>The client's resources and their public methods, in Node spelling ("SendNowAsync" is "sendNow").</summary>
    public static Dictionary<string, HashSet<string>> ClientMethods()
    {
        var result = new Dictionary<string, HashSet<string>>();
        foreach (var property in typeof(MailerMineClient).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!property.PropertyType.IsSubclassOf(typeof(Resources.ResourceBase)))
            {
                continue;
            }
            var resource = char.ToLowerInvariant(property.Name[0]) + property.Name[1..];
            result[resource] = property.PropertyType
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Select(m => m.Name.EndsWith("Async", StringComparison.Ordinal) ? m.Name[..^5] : m.Name)
                .Select(n => char.ToLowerInvariant(n[0]) + n[1..])
                .ToHashSet();
        }
        return result;
    }

    [Fact]
    public void MatchesTheNodeSdkMethodForMethod()
    {
        var client = ClientMethods();
        Assert.Equal(NodePublicApi.Keys.OrderBy(k => k), client.Keys.OrderBy(k => k));
        foreach (var (resource, methods) in NodePublicApi)
        {
            Assert.Equal(methods.OrderBy(m => m, StringComparer.Ordinal), client[resource].OrderBy(m => m, StringComparer.Ordinal));
        }
        Assert.Equal(174, NodePublicApi.Values.Sum(m => m.Length));
    }

    [Fact]
    public void EveryAsyncMethodTakesACancellationToken()
    {
        var missing = typeof(MailerMineClient).GetProperties()
            .Where(p => p.PropertyType.IsSubclassOf(typeof(Resources.ResourceBase)))
            .SelectMany(p => p.PropertyType.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.Name.EndsWith("Async", StringComparison.Ordinal))
            .Where(m => m.GetParameters().LastOrDefault()?.ParameterType != typeof(CancellationToken))
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}")
            .ToList();
        Assert.Empty(missing);
    }

    /// <summary>Spec operations no SDK wraps yet (identical across SDKs). Wrapping one means adding it to every SDK.</summary>
    private static readonly string[] UnwrappedOperations =
    [
        "BulkAddContactsToList", "BulkDeleteContacts", "BulkRestoreContacts", "BulkUpdateContacts",
        "CountSegment", "CreateCustomField", "DeleteCustomField", "DownloadContactImportFailures",
        "GetCustomField", "ListCustomFields", "PreviewPublishedTemplate", "RemoveContactsFromList",
        "RemoveContactsFromListLegacy", "RestoreContact", "UpdateCustomField",
    ];

    [Fact]
    public void EveryOperationIsWrappedOrListedAsUnwrapped()
    {
        var all = typeof(MailerMineClient).Assembly.GetType("MailerMine.Internal.Operations")!
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType.Name == "Operation")
            .Select(f => f.Name)
            .ToHashSet();
        Assert.Equal(133, all.Count);

        var used = Directory.EnumerateFiles(Path.Combine(RepoPaths.Root, "src", "MailerMine"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.EndsWith(".g.cs", StringComparison.Ordinal))
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\bOperations\.([A-Z]\w*)").Select(m => m.Groups[1].Value))
            .ToHashSet();

        var unused = all.Where(name => !used.Contains(name)).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        Assert.Equal(UnwrappedOperations, unused);
    }
}
