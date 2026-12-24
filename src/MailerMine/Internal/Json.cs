using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace MailerMine.Internal;

/// <summary>JSON settings and lenient decoding shared by the SDK.</summary>
internal static class Json
{
    public static readonly JsonSerializerOptions Options = new()
    {
        // Unset optional fields are left out of request bodies. Dictionary
        // entries are not affected, so {"reply_to": null} still clears a value.
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        PropertyNameCaseInsensitive = false,
        // Set explicitly so the SDK also works in apps that turn off reflection-based
        // serialization by default (trimmed apps, `dotnet run app.cs`, and
        // JsonSerializerIsReflectionEnabledByDefault=false).
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
    };

    public static byte[] Serialize(object value) => JsonSerializer.SerializeToUtf8Bytes(value, value.GetType(), Options);

    public static JsonObject ToObject(object? value)
    {
        if (value is null)
        {
            return new JsonObject();
        }
        return JsonSerializer.SerializeToNode(value, value.GetType(), Options) as JsonObject ?? new JsonObject();
    }

    /// <summary>
    /// Decodes <paramref name="node"/> into <typeparamref name="T"/>. A field
    /// whose JSON type does not match the model (a string where a number was
    /// expected, null for a required number, ...) is dropped and decoding is
    /// retried, so one unexpected field never fails the whole call.
    /// </summary>
    public static T? Decode<T>(JsonNode? node)
    {
        if (node is null)
        {
            return default;
        }
        var working = node;
        var copied = false;
        for (var attempt = 0; attempt < 100; attempt++)
        {
            try
            {
                return working.Deserialize<T>(Options);
            }
            catch (JsonException ex) when (ex.Path is { Length: > 1 })
            {
                if (!copied)
                {
                    working = node.DeepClone();
                    copied = true;
                }
                if (!Remove(working, ex.Path))
                {
                    return default;
                }
            }
            catch (JsonException)
            {
                return default;
            }
        }
        return default;
    }

    /// <summary>Removes the value at a JSON path such as <c>$.a.b[2]['c d']</c>.</summary>
    private static bool Remove(JsonNode root, string path)
    {
        var segments = ParsePath(path);
        if (segments.Count == 0)
        {
            return false;
        }
        JsonNode? parent = root;
        for (var i = 0; i < segments.Count - 1 && parent is not null; i++)
        {
            parent = segments[i] is int index
                ? (parent is JsonArray array && index < array.Count ? array[index] : null)
                : (parent is JsonObject obj ? obj[(string)segments[i]] : null);
        }
        var last = segments[^1];
        switch (parent)
        {
            case JsonObject obj when last is string key && obj.ContainsKey(key):
                obj.Remove(key);
                return true;
            case JsonArray array when last is int index && index < array.Count:
                array.RemoveAt(index);
                return true;
            case JsonObject obj when last is int:
                // STJ reports the property for errors inside a collection; drop the property.
                return false;
            default:
                return false;
        }
    }

    private static List<object> ParsePath(string path)
    {
        var segments = new List<object>();
        var i = path.StartsWith("$", StringComparison.Ordinal) ? 1 : 0;
        while (i < path.Length)
        {
            if (path[i] == '.')
            {
                var end = i + 1;
                while (end < path.Length && path[end] != '.' && path[end] != '[')
                {
                    end++;
                }
                segments.Add(path.Substring(i + 1, end - i - 1));
                i = end;
            }
            else if (path[i] == '[')
            {
                if (i + 1 < path.Length && path[i + 1] == '\'')
                {
                    var close = path.IndexOf("']", i + 2, StringComparison.Ordinal);
                    if (close < 0)
                    {
                        break;
                    }
                    segments.Add(path.Substring(i + 2, close - i - 2));
                    i = close + 2;
                }
                else
                {
                    var close = path.IndexOf(']', i);
                    if (close < 0)
                    {
                        break;
                    }
                    if (int.TryParse(path.AsSpan(i + 1, close - i - 1), NumberStyles.None, CultureInfo.InvariantCulture, out var index))
                    {
                        segments.Add(index);
                    }
                    i = close + 1;
                }
            }
            else
            {
                break;
            }
        }
        return segments;
    }
}
