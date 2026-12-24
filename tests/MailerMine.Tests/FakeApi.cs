using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MailerMine.Tests;

/// <summary>A recorded request.</summary>
public sealed record RecordedRequest(string Method, string Path, IReadOnlyList<KeyValuePair<string, string>> Query, Dictionary<string, string> Headers, string Body, string? ContentType)
{
    public JsonNode? Json => string.IsNullOrEmpty(Body) ? null : JsonNode.Parse(Body);

    public string? QueryValue(string key) => Query.FirstOrDefault(p => p.Key == key).Value;

    public string? Header(string name) => Headers.TryGetValue(name, out var v) ? v : null;
}

/// <summary>An in-process stand-in for the MailerMine API.</summary>
public sealed class FakeApi : HttpMessageHandler
{
    private readonly Queue<Func<RecordedRequest, HttpResponseMessage>> _queue = new();

    public FakeApi(Func<RecordedRequest, HttpResponseMessage>? fallback = null)
    {
        Fallback = fallback ?? (_ => Respond(200, Ok(new JsonObject { ["uuid"] = "x", ["id"] = "x" })));
    }

    public Func<RecordedRequest, HttpResponseMessage> Fallback { get; set; }

    public List<RecordedRequest> Requests { get; } = new();

    public RecordedRequest Last => Requests[^1];

    public FakeApi Enqueue(Func<RecordedRequest, HttpResponseMessage> responder)
    {
        _queue.Enqueue(responder);
        return this;
    }

    public FakeApi Enqueue(int status, JsonNode? body, Action<HttpResponseMessage>? configure = null) =>
        Enqueue(_ =>
        {
            var response = Respond(status, body);
            configure?.Invoke(response);
            return response;
        });

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var header in request.Headers)
        {
            headers[header.Key] = string.Join(",", header.Value);
        }
        var uri = request.RequestUri!;
        var recorded = new RecordedRequest(request.Method.Method, Uri.UnescapeDataString(uri.AbsolutePath), ParseQuery(uri.Query), headers, body, request.Content?.Headers.ContentType?.ToString());
        Requests.Add(recorded);
        var responder = _queue.Count > 0 ? _queue.Dequeue() : Fallback;
        return responder(recorded);
    }

    private static List<KeyValuePair<string, string>> ParseQuery(string query) =>
        query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .Select(kv => new KeyValuePair<string, string>(Uri.UnescapeDataString(kv[0]), kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : string.Empty))
            .ToList();

    public static HttpResponseMessage Respond(int status, JsonNode? body) =>
        new((HttpStatusCode)status) { Content = new StringContent(body?.ToJsonString() ?? string.Empty, Encoding.UTF8, "application/json") };

    public static HttpResponseMessage Text(int status, string body, string contentType = "text/plain") =>
        new((HttpStatusCode)status) { Content = new StringContent(body, Encoding.UTF8, contentType) };

    public static JsonObject Ok(JsonNode? data, string message = "OK") =>
        new() { ["success"] = true, ["message"] = message, ["data"] = data };

    public static JsonObject Page(JsonArray items, int page = 1, int perPage = 25, int total = -1, int lastPage = 1) =>
        new()
        {
            ["success"] = true,
            ["message"] = "OK",
            ["data"] = items,
            ["meta"] = new JsonObject { ["current_page"] = page, ["per_page"] = perPage, ["total"] = total < 0 ? items.Count : total, ["last_page"] = lastPage },
        };

    public static JsonNode Node(object value) => JsonSerializer.SerializeToNode(value)!;
}

public static class TestClients
{
    public const string BaseUrl = "https://api.mailermine.test/api/v1";

    public static MailerMineClient Create(FakeApi api, int maxRetries = 0, TimeSpan? maxRetryDelay = null, TimeSpan? timeout = null) =>
        new("test-key", new MailerMineClientOptions
        {
            BaseUrl = BaseUrl,
            HttpClient = new HttpClient(api),
            MaxRetries = maxRetries,
            MaxRetryDelay = maxRetryDelay ?? TimeSpan.FromMilliseconds(20),
            Timeout = timeout ?? TimeSpan.FromSeconds(10),
        });

    /// <summary>The request path without the /api/v1 prefix.</summary>
    public static string ApiPath(this RecordedRequest request) =>
        request.Path.StartsWith("/api/v1", StringComparison.Ordinal) ? request.Path["/api/v1".Length..] : request.Path;
}
