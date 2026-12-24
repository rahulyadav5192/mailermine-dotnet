using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace MailerMine;

/// <summary>A successful single-object response.</summary>
/// <typeparam name="T">The type of <see cref="Data"/>.</typeparam>
public sealed class Response<T>
{
    internal Response(T data, string message, bool success, RateLimitInfo? rateLimit, string raw)
    {
        Data = data;
        Message = message;
        Success = success;
        RateLimit = rateLimit;
        Raw = raw;
    }

    /// <summary>The decoded <c>data</c> member of the response.</summary>
    public T Data { get; }

    /// <summary>The API's human-readable message.</summary>
    public string Message { get; }

    /// <summary>The API's success flag (true unless the API says otherwise).</summary>
    public bool Success { get; }

    /// <summary>The rate-limit state reported with this response, if any.</summary>
    public RateLimitInfo? RateLimit { get; }

    /// <summary>The undecoded response body, for fields this SDK version does not model.</summary>
    public string Raw { get; }

    internal Response<TOut> With<TOut>(TOut data, string? message = null) => new(data, message ?? Message, Success, RateLimit, Raw);
}

/// <summary>A successful list response with pagination metadata. Enumerate it to read the items.</summary>
/// <typeparam name="T">The item type.</typeparam>
public sealed class Collection<T> : IReadOnlyList<T>
{
    internal Collection(IReadOnlyList<T> data, Pagination pagination, string message, bool success, RateLimitInfo? rateLimit, string raw)
    {
        Data = data;
        Pagination = pagination;
        Message = message;
        Success = success;
        RateLimit = rateLimit;
        Raw = raw;
    }

    /// <summary>The items on this page.</summary>
    public IReadOnlyList<T> Data { get; }

    /// <summary>Describes the page.</summary>
    public Pagination Pagination { get; }

    /// <summary>The API's human-readable message.</summary>
    public string Message { get; }

    /// <summary>The API's success flag.</summary>
    public bool Success { get; }

    /// <summary>The rate-limit state reported with this response, if any.</summary>
    public RateLimitInfo? RateLimit { get; }

    /// <summary>The undecoded response body.</summary>
    public string Raw { get; }

    /// <inheritdoc />
    public int Count => Data.Count;

    /// <inheritdoc />
    public T this[int index] => Data[index];

    /// <inheritdoc />
    public IEnumerator<T> GetEnumerator() => Data.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>The <c>meta</c> block of list responses.</summary>
public sealed class Pagination
{
    /// <summary>Creates pagination metadata.</summary>
    public Pagination(int currentPage, int perPage, int total, int lastPage)
    {
        CurrentPage = currentPage;
        PerPage = perPage;
        Total = total;
        LastPage = lastPage;
    }

    /// <summary>The current page, starting at 1.</summary>
    public int CurrentPage { get; }

    /// <summary>Items per page.</summary>
    public int PerPage { get; }

    /// <summary>Total items across all pages.</summary>
    public int Total { get; }

    /// <summary>The last page number.</summary>
    public int LastPage { get; }

    /// <summary>Whether another page is available.</summary>
    public bool HasNextPage => CurrentPage < LastPage;

    /// <summary>Whether a previous page is available.</summary>
    public bool HasPreviousPage => CurrentPage > 1;

    internal static Pagination From(JsonNode? meta, int count)
    {
        int Read(string key, int fallback)
        {
            if (meta is JsonObject obj && obj[key] is JsonValue value)
            {
                if (value.TryGetValue(out double d) && !double.IsNaN(d) && !double.IsInfinity(d))
                {
                    return (int)d;
                }
                if (value.TryGetValue(out string? s) && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                {
                    return (int)d;
                }
            }
            return fallback;
        }

        return new Pagination(Read("current_page", 1), Read("per_page", count), Read("total", count), Read("last_page", 1));
    }
}

/// <summary>Returned by delete operations.</summary>
public sealed class DeleteResult
{
    /// <summary>Always true for a successful delete.</summary>
    [JsonPropertyName("deleted")]
    public bool Deleted { get; set; }
}

/// <summary>The rate-limit state from <c>X-RateLimit-*</c> headers.</summary>
public sealed class RateLimitInfo
{
    /// <summary>Creates rate-limit state.</summary>
    public RateLimitInfo(int limit, int remaining, DateTimeOffset? resetsAt)
    {
        Limit = limit;
        Remaining = remaining;
        ResetsAt = resetsAt;
    }

    /// <summary>Requests allowed per window.</summary>
    public int Limit { get; }

    /// <summary>Requests left in the current window.</summary>
    public int Remaining { get; }

    /// <summary>When the window resets, or null if unknown.</summary>
    public DateTimeOffset? ResetsAt { get; }

    /// <summary>Seconds until the window resets (0 when unknown or past).</summary>
    public int SecondsUntilReset
    {
        get
        {
            if (ResetsAt is not { } at)
            {
                return 0;
            }
            var seconds = Math.Ceiling((at - DateTimeOffset.UtcNow).TotalSeconds);
            return seconds < 0 ? 0 : (int)seconds;
        }
    }

    internal static RateLimitInfo? FromHeaders(HttpResponseHeaders headers)
    {
        static string? Get(HttpResponseHeaders h, string name) =>
            h.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;

        if (!double.TryParse(Get(headers, "X-RateLimit-Limit"), NumberStyles.Float, CultureInfo.InvariantCulture, out var limit) ||
            !double.TryParse(Get(headers, "X-RateLimit-Remaining"), NumberStyles.Float, CultureInfo.InvariantCulture, out var remaining))
        {
            return null;
        }
        DateTimeOffset? resetsAt = null;
        if (double.TryParse(Get(headers, "X-RateLimit-Reset"), NumberStyles.Float, CultureInfo.InvariantCulture, out var reset))
        {
            resetsAt = DateTimeOffset.FromUnixTimeSeconds((long)reset);
        }
        return new RateLimitInfo((int)limit, (int)remaining, resetsAt);
    }
}
