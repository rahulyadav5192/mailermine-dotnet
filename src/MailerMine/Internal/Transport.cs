using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace MailerMine.Internal;

/// <summary>One API call before it is sent.</summary>
internal sealed class ApiRequest
{
    public ApiRequest(Operation operation, params string[] path)
    {
        Operation = operation;
        Path = path;
    }

    public Operation Operation { get; }

    public string[] Path { get; }

    public IEnumerable<KeyValuePair<string, string>>? Query { get; init; }

    public object? Body { get; init; }

    public FilePart? File { get; init; }

    public string? IdempotencyKey { get; init; }
}

internal sealed record FilePart(string Field, string FileName, byte[] Content);

/// <summary>A successful HTTP response.</summary>
internal sealed record RawResponse(int Status, string Body, RateLimitInfo? RateLimit);

/// <summary>Sends requests with the shared retry, idempotency and error rules (docs/SDK_SYNC.md §7).</summary>
internal sealed partial class Transport
{
    private const string IdempotencyHeader = "Idempotency-Key";

    private readonly MailerMineClient _client;
    private readonly HttpClient _http;

    public Transport(MailerMineClient client, HttpClient http)
    {
        _client = client;
        _http = http;
    }

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex PathParam();

    internal string BuildUrl(ApiRequest request)
    {
        var index = 0;
        string? missing = null;
        var path = PathParam().Replace(request.Operation.Path, match =>
        {
            var value = index < request.Path.Length ? request.Path[index] : null;
            index++;
            if (string.IsNullOrWhiteSpace(value))
            {
                missing ??= match.Value.Trim('{', '}');
                return string.Empty;
            }
            return Uri.EscapeDataString(value);
        });
        if (missing is not null)
        {
            throw ValidationException.RequiredField(missing);
        }

        var url = new StringBuilder(_client.BaseUrl).Append(path);
        var separator = '?';
        foreach (var pair in request.Query ?? Enumerable.Empty<KeyValuePair<string, string>>())
        {
            url.Append(separator).Append(Uri.EscapeDataString(pair.Key)).Append('=').Append(Uri.EscapeDataString(pair.Value));
            separator = '&';
        }
        return url.ToString();
    }

    public async Task<RawResponse> SendAsync(ApiRequest request, CancellationToken cancellationToken)
    {
        var url = BuildUrl(request);
        var method = request.Operation.Method;
        var key = request.IdempotencyKey;
        if (string.IsNullOrEmpty(key) && method == "POST" && request.Operation.Path.TrimEnd('/').EndsWith("/emails", StringComparison.Ordinal))
        {
            key = Guid.NewGuid().ToString();
        }
        var replayable = method is "GET" or "HEAD" or "OPTIONS" or "PUT" or "DELETE" || !string.IsNullOrEmpty(key);

        byte[]? payload = null;
        string? contentType = null;
        if (request.File is { } file)
        {
            var boundary = "mailermine-" + Guid.NewGuid().ToString("N");
            var head = Encoding.UTF8.GetBytes(
                $"--{boundary}\r\nContent-Disposition: form-data; name=\"{file.Field}\"; filename=\"{file.FileName.Replace("\"", "%22")}\"\r\nContent-Type: text/csv\r\n\r\n");
            var tail = Encoding.UTF8.GetBytes($"\r\n--{boundary}--\r\n");
            payload = new byte[head.Length + file.Content.Length + tail.Length];
            head.CopyTo(payload, 0);
            file.Content.CopyTo(payload, head.Length);
            tail.CopyTo(payload, head.Length + file.Content.Length);
            contentType = $"multipart/form-data; boundary={boundary}";
        }
        else if (request.Body is not null)
        {
            payload = Json.Serialize(request.Body);
            contentType = "application/json";
        }

        for (var attempt = 0; ; attempt++)
        {
            HttpResponseMessage response;
            string body;
            try
            {
                (response, body) = await AttemptAsync(method, url, payload, contentType, key, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TimeoutException && !cancellationToken.IsCancellationRequested)
            {
                if (!replayable || attempt >= _client.MaxRetries)
                {
                    var message = ex is TimeoutException
                        ? $"The request timed out after {_client.Timeout.TotalSeconds:0.###} seconds."
                        : string.IsNullOrWhiteSpace(ex.Message) ? "Unable to connect to the MailerMine API." : ex.Message;
                    throw new MailerMineException(message, innerException: ex);
                }
                await Task.Delay(Backoff(attempt), cancellationToken).ConfigureAwait(false);
                continue;
            }

            using (response)
            {
                var status = (int)response.StatusCode;
                var rateLimit = RateLimitInfo.FromHeaders(response.Headers);
                _client.SetRateLimit(rateLimit);

                if (attempt < _client.MaxRetries && RetryDelay(response, status, attempt, replayable) is { } delay)
                {
                    await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (status < 200 || status >= 300)
                {
                    throw ErrorMapper.Map(status, response.ReasonPhrase, response.Headers, body, rateLimit);
                }
                return new RawResponse(status, body, rateLimit);
            }
        }
    }

    private async Task<(HttpResponseMessage, string)> AttemptAsync(string method, string url, byte[]? payload, string? contentType, string? key, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_client.Timeout);

        using var message = new HttpRequestMessage(new HttpMethod(method), url);
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _client.ApiKey);
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        message.Headers.TryAddWithoutValidation("User-Agent", _client.UserAgent);
        if (!string.IsNullOrEmpty(key))
        {
            message.Headers.TryAddWithoutValidation(IdempotencyHeader, key);
        }
        if (payload is not null)
        {
            message.Content = new ByteArrayContent(payload);
            message.Content.Headers.TryAddWithoutValidation("Content-Type", contentType);
        }

        try
        {
            var response = await _http.SendAsync(message, HttpCompletionOption.ResponseContentRead, timeout.Token).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);
            return (response, body);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("The request timed out.", ex);
        }
    }

    /// <summary>
    /// 429 is always retried unless Retry-After exceeds the max delay; 502/503/504
    /// only when the request is safe to replay.
    /// </summary>
    private TimeSpan? RetryDelay(HttpResponseMessage response, int status, int attempt, bool replayable)
    {
        if (status == 429)
        {
            var retryAfter = ParseRetryAfter(response.Headers);
            if (retryAfter is null)
            {
                return Backoff(attempt);
            }
            return retryAfter <= _client.MaxRetryDelay ? retryAfter : null;
        }
        if (status is 502 or 503 or 504 && replayable)
        {
            var delay = ParseRetryAfter(response.Headers) ?? Backoff(attempt);
            return delay > _client.MaxRetryDelay ? _client.MaxRetryDelay : delay;
        }
        return null;
    }

    private TimeSpan Backoff(int attempt)
    {
        var ms = 500 * Math.Pow(2, attempt) + Random.Shared.Next(250);
        var delay = TimeSpan.FromMilliseconds(ms);
        return delay > _client.MaxRetryDelay ? _client.MaxRetryDelay : delay;
    }

    internal static TimeSpan? ParseRetryAfter(HttpResponseHeaders headers)
    {
        if (!headers.TryGetValues("Retry-After", out var values))
        {
            return null;
        }
        var value = values.FirstOrDefault()?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
        {
            return TimeSpan.FromSeconds(Math.Max(0, seconds));
        }
        if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at))
        {
            var delay = at - DateTimeOffset.UtcNow;
            return delay < TimeSpan.Zero ? TimeSpan.Zero : delay;
        }
        return null;
    }
}

/// <summary>Turns a non-2xx response into the matching exception type.</summary>
internal static class ErrorMapper
{
    public static MailerMineException Map(int status, string? reasonPhrase, HttpResponseHeaders headers, string body, RateLimitInfo? rateLimit)
    {
        JsonNode? decoded = null;
        if (!string.IsNullOrWhiteSpace(body))
        {
            try
            {
                decoded = JsonNode.Parse(body);
            }
            catch (JsonException)
            {
                decoded = JsonValue.Create(body.Trim());
            }
        }
        var record = decoded as JsonObject;

        var message = reasonPhrase;
        foreach (var key in new[] { "message", "error" })
        {
            if (record?[key] is JsonValue v && v.TryGetValue(out string? s) && !string.IsNullOrEmpty(s))
            {
                message = s;
                break;
            }
        }
        if (string.IsNullOrEmpty(message))
        {
            message = "MailerMine API request failed";
        }

        switch (status)
        {
            case 401:
                return new AuthenticationException(message, status, decoded, rateLimit);
            case 403:
                var scopes = MissingScopes(record?["errors"]);
                return scopes.Count > 0
                    ? new MissingScopeException(message, status, decoded, rateLimit, scopes)
                    : new PlanException(message, status, decoded, rateLimit);
            case 404:
                return new NotFoundException(message, status, decoded, rateLimit);
            case 422:
                return new ValidationException(message, status, decoded, rateLimit, ValidationErrors(record?["errors"]));
            case 429:
                int? retryAfter = null;
                if (headers.TryGetValues("Retry-After", out var values) &&
                    int.TryParse(values.FirstOrDefault()?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds))
                {
                    retryAfter = seconds;
                }
                return new RateLimitException(message, status, decoded, rateLimit, retryAfter);
            default:
                return new MailerMineException(message, status, decoded, rateLimit);
        }
    }

    private static IReadOnlyList<string> MissingScopes(JsonNode? errors)
    {
        var scopes = new List<string>();
        switch ((errors as JsonObject)?["scope"])
        {
            case JsonValue value when value.TryGetValue(out string? s) && !string.IsNullOrEmpty(s):
                scopes.Add(s);
                break;
            case JsonArray array:
                foreach (var item in array)
                {
                    if (item is JsonValue v && v.TryGetValue(out string? scope) && !string.IsNullOrEmpty(scope))
                    {
                        scopes.Add(scope);
                    }
                }
                break;
        }
        return scopes;
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> ValidationErrors(JsonNode? errors)
    {
        var result = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        if (errors is not JsonObject obj)
        {
            return result;
        }
        foreach (var (field, value) in obj)
        {
            if (value is JsonArray array)
            {
                result[field] = array.OfType<JsonValue>()
                    .Select(v => v.TryGetValue(out string? s) ? s : null)
                    .Where(s => s is not null)
                    .Select(s => s!)
                    .ToList();
            }
            else
            {
                result[field] = new[] { value is JsonValue v && v.TryGetValue(out string? s) ? s : value?.ToJsonString() ?? "null" };
            }
        }
        return result;
    }
}

/// <summary>Decodes the API's response envelope.</summary>
internal static class Envelope
{
    public static Response<T> Single<T>(RawResponse raw)
    {
        var (data, message, success, _) = Parse(raw.Body);
        var value = Json.Decode<T>(data);
        return new Response<T>(value!, message, success, raw.RateLimit, raw.Body);
    }

    public static Collection<T> List<T>(RawResponse raw)
    {
        var (data, message, success, meta) = Parse(raw.Body);
        var items = Json.Decode<List<T>>(data) ?? new List<T>();
        return new Collection<T>(items, Pagination.From(meta, items.Count), message, success, raw.RateLimit, raw.Body);
    }

    private static (JsonNode? Data, string Message, bool Success, JsonNode? Meta) Parse(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return (null, string.Empty, true, null);
        }
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(body);
        }
        catch (JsonException ex)
        {
            throw new MailerMineException("MailerMine returned a response that is not valid JSON.", innerException: ex);
        }
        if (root is not JsonObject obj)
        {
            return (null, string.Empty, true, null);
        }
        var message = obj["message"] is JsonValue m && m.TryGetValue(out string? s) ? s : string.Empty;
        var success = obj["success"] is not JsonValue f || !f.TryGetValue(out bool b) || b;
        return (obj["data"], message, success, obj["meta"]);
    }
}
