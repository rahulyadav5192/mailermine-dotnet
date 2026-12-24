using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using MailerMine.Internal;

namespace MailerMine.Resources;

/// <summary>Shared plumbing for the resource classes.</summary>
public abstract class ResourceBase
{
    private protected ResourceBase(Transport transport)
    {
        Transport = transport;
    }

    private protected Transport Transport { get; }

    private protected async Task<Response<T>> CallSingle<T>(ApiRequest request, CancellationToken cancellationToken) =>
        Envelope.Single<T>(await Transport.SendAsync(request, cancellationToken).ConfigureAwait(false));

    private protected async Task<Collection<T>> CallList<T>(ApiRequest request, CancellationToken cancellationToken) =>
        Envelope.List<T>(await Transport.SendAsync(request, cancellationToken).ConfigureAwait(false));

    private protected async Task<Response<DeleteResult>> CallDelete(ApiRequest request, CancellationToken cancellationToken)
    {
        var response = await CallSingle<JsonNode>(request, cancellationToken).ConfigureAwait(false);
        return response.With(new DeleteResult { Deleted = true });
    }

    private protected async Task<Response<string>> CallText(ApiRequest request, CancellationToken cancellationToken)
    {
        var raw = await Transport.SendAsync(request, cancellationToken).ConfigureAwait(false);
        return new Response<string>(raw.Body, string.Empty, true, raw.RateLimit, raw.Body);
    }

    /// <summary>Copies the named keys from <paramref name="source"/>, also finding each under its camelCase spelling.</summary>
    private protected static JsonObject PickKeys(JsonObject? source, params string[] keys)
    {
        var result = new JsonObject();
        if (source is null)
        {
            return result;
        }
        foreach (var key in keys)
        {
            if (source.TryGetPropertyValue(key, out var value) || source.TryGetPropertyValue(CamelCase(key), out value))
            {
                result[key] = value?.DeepClone();
            }
        }
        return result;
    }

    private static string CamelCase(string key)
    {
        var parts = key.Split('_');
        return parts[0] + string.Concat(parts.Skip(1).Where(p => p.Length > 0).Select(p => char.ToUpperInvariant(p[0]) + p.Substring(1)));
    }

    /// <summary>Drops a body whose JSON form is <c>{}</c>, so optional bodies are omitted.</summary>
    private protected static object? EmptyToNull(object? body) =>
        body is null || Json.ToObject(body).Count == 0 ? null : body;

    private protected static List<string> RequireIds(IEnumerable<string>? ids, string message)
    {
        var list = ids?.ToList() ?? new List<string>();
        if (list.Count == 0)
        {
            throw new ArgumentException(message);
        }
        return list;
    }
}
