using System;
using System.Net.Http;
using System.Threading;
using MailerMine.Internal;
using MailerMine.Resources;

namespace MailerMine;

/// <summary>Options for <see cref="MailerMineClient"/>. Every property is optional.</summary>
public sealed class MailerMineClientOptions
{
    /// <summary>The API base URL. Defaults to <c>MAILERMINE_BASE_URL</c>, then <see cref="MailerMineClient.DefaultBaseUrl"/>.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>The per-attempt request timeout. Defaults to 30 seconds.</summary>
    public TimeSpan Timeout { get; set; } = MailerMineClient.DefaultTimeout;

    /// <summary>
    /// How many times a rate-limited (429), temporarily unavailable (502/503/504) or
    /// network-failed request is retried. 0 disables retries. Email sends always carry an
    /// Idempotency-Key, so a retry is never delivered twice. Defaults to 2.
    /// </summary>
    public int MaxRetries { get; set; } = MailerMineClient.DefaultMaxRetries;

    /// <summary>
    /// The longest single wait between retries. A 429 that asks to wait longer is thrown
    /// as <see cref="RateLimitException"/> instead. Defaults to 30 seconds.
    /// </summary>
    public TimeSpan MaxRetryDelay { get; set; } = MailerMineClient.DefaultMaxRetryDelay;

    /// <summary>The User-Agent header. Defaults to <c>mailermine-dotnet/{version}</c>.</summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// The <see cref="System.Net.Http.HttpClient"/> to send requests with (for proxies,
    /// <c>IHttpClientFactory</c> or tests). The client does not dispose it. Its own
    /// <c>Timeout</c> should be at least <see cref="Timeout"/>.
    /// </summary>
    public HttpClient? HttpClient { get; set; }
}

/// <summary>
/// The MailerMine API client. It is thread-safe: create one and reuse it (register it as a
/// singleton). Every call retries rate-limited (429) and temporarily unavailable
/// (502/503/504) requests with exponential backoff and throws a
/// <see cref="MailerMineException"/> subclass on failure.
/// </summary>
/// <example>
/// <code>
/// using var client = new MailerMineClient(Environment.GetEnvironmentVariable("MAILERMINE_API_KEY"));
/// var sent = await client.Emails.SendAsync(new SendEmailRequest
/// {
///     From = "Acme &lt;hello@acme.com&gt;",
///     To = ["user@example.com"],
///     Subject = "Welcome",
///     Html = "&lt;p&gt;Hello&lt;/p&gt;",
/// });
/// </code>
/// </example>
public sealed class MailerMineClient : IDisposable
{
    /// <summary>The SDK version.</summary>
    public const string Version = "1.3.0";

    /// <summary>The production API endpoint.</summary>
    public const string DefaultBaseUrl = "https://mailermine.com/api/v1";

    /// <summary>The default User-Agent header.</summary>
    public const string DefaultUserAgent = "mailermine-dotnet/" + Version;

    /// <summary>The default per-attempt timeout.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The default number of retries.</summary>
    public const int DefaultMaxRetries = 2;

    /// <summary>The default longest wait between retries.</summary>
    public static readonly TimeSpan DefaultMaxRetryDelay = TimeSpan.FromSeconds(30);

    private readonly HttpClient? _ownedHttpClient;
    private RateLimitInfo? _lastRateLimit;

    /// <summary>Creates a client.</summary>
    /// <param name="apiKey">Your API key. Defaults to the <c>MAILERMINE_API_KEY</c> environment variable.</param>
    /// <param name="options">Optional settings.</param>
    /// <exception cref="ArgumentException">No API key was given or found, or an option is invalid.</exception>
    public MailerMineClient(string? apiKey = null, MailerMineClientOptions? options = null)
    {
        options ??= new MailerMineClientOptions();
        apiKey = (string.IsNullOrWhiteSpace(apiKey) ? Environment.GetEnvironmentVariable("MAILERMINE_API_KEY") : apiKey)?.Trim();
        if (string.IsNullOrEmpty(apiKey))
        {
            throw new ArgumentException("An API key is required: pass one or set MAILERMINE_API_KEY.", nameof(apiKey));
        }

        var baseUrl = options.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            baseUrl = Environment.GetEnvironmentVariable("MAILERMINE_BASE_URL");
        }
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            baseUrl = DefaultBaseUrl;
        }
        baseUrl = baseUrl.Trim().TrimEnd('/');
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var parsed) || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException($"The base URL is not a valid absolute http(s) URL: \"{options.BaseUrl}\".", nameof(options));
        }
        if (options.Timeout <= TimeSpan.Zero)
        {
            throw new ArgumentException("Timeout must be positive.", nameof(options));
        }
        if (options.MaxRetries < 0)
        {
            throw new ArgumentException("MaxRetries must be zero or more.", nameof(options));
        }
        if (options.MaxRetryDelay < TimeSpan.Zero)
        {
            throw new ArgumentException("MaxRetryDelay must be zero or more.", nameof(options));
        }
        if (options.UserAgent is not null && string.IsNullOrWhiteSpace(options.UserAgent))
        {
            throw new ArgumentException("UserAgent must not be empty.", nameof(options));
        }

        ApiKey = apiKey;
        BaseUrl = baseUrl;
        Timeout = options.Timeout;
        MaxRetries = options.MaxRetries;
        MaxRetryDelay = options.MaxRetryDelay;
        UserAgent = options.UserAgent?.Trim() ?? DefaultUserAgent;

        HttpClient http;
        if (options.HttpClient is not null)
        {
            http = options.HttpClient;
        }
        else
        {
            // The SDK applies its own per-attempt timeout.
            _ownedHttpClient = new HttpClient { Timeout = System.Threading.Timeout.InfiniteTimeSpan };
            http = _ownedHttpClient;
        }
        var transport = new Transport(this, http);

        Emails = new EmailsResource(transport);
        Projects = new ProjectsResource(transport);
        ApiKeys = new ApiKeysResource(transport);
        Domains = new DomainsResource(transport);
        Templates = new TemplatesResource(transport);
        Contacts = new ContactsResource(transport);
        Lists = new ListsResource(transport);
        Segments = new SegmentsResource(transport);
        Tags = new TagsResource(transport);
        Audiences = new AudiencesResource(transport);
        Campaigns = new CampaignsResource(transport);
        Imports = new ImportsResource(transport);
        Exports = new ExportsResource(transport);
        Analytics = new AnalyticsResource(transport, Campaigns);
        Events = new EventsResource(transport);
        Messages = new MessagesResource(transport);
        Webhooks = new WebhooksResource(transport);
        Suppressions = new SuppressionsResource(transport);
    }

    /// <summary>The API base URL requests are sent to.</summary>
    public string BaseUrl { get; }

    internal string ApiKey { get; }

    internal TimeSpan Timeout { get; }

    internal int MaxRetries { get; }

    internal TimeSpan MaxRetryDelay { get; }

    internal string UserAgent { get; }

    /// <summary>
    /// The rate-limit state from the most recent response that carried
    /// <c>X-RateLimit-*</c> headers, or null if none has been seen yet.
    /// </summary>
    public RateLimitInfo? RateLimit => Volatile.Read(ref _lastRateLimit);

    internal void SetRateLimit(RateLimitInfo? info)
    {
        if (info is not null)
        {
            Volatile.Write(ref _lastRateLimit, info);
        }
    }

    /// <summary>Sends transactional email and reads sent messages.</summary>
    public EmailsResource Emails { get; }

    /// <summary>Manages workspace projects.</summary>
    public ProjectsResource Projects { get; }

    /// <summary>Manages a project's API keys.</summary>
    public ApiKeysResource ApiKeys { get; }

    /// <summary>Manages sending domains.</summary>
    public DomainsResource Domains { get; }

    /// <summary>Manages email templates.</summary>
    public TemplatesResource Templates { get; }

    /// <summary>Manages contacts.</summary>
    public ContactsResource Contacts { get; }

    /// <summary>Manages static contact lists.</summary>
    public ListsResource Lists { get; }

    /// <summary>Manages dynamic segments.</summary>
    public SegmentsResource Segments { get; }

    /// <summary>Manages contact tags.</summary>
    public TagsResource Tags { get; }

    /// <summary>The unified catalog of lists and segments.</summary>
    public AudiencesResource Audiences { get; }

    /// <summary>Manages marketing campaigns.</summary>
    public CampaignsResource Campaigns { get; }

    /// <summary>Manages contact import jobs.</summary>
    public ImportsResource Imports { get; }

    /// <summary>Manages contact export jobs.</summary>
    public ExportsResource Exports { get; }

    /// <summary>Reads account-wide delivery and engagement analytics.</summary>
    public AnalyticsResource Analytics { get; }

    /// <summary>Reads message and delivery lifecycle events.</summary>
    public EventsResource Events { get; }

    /// <summary>Reads delivery logs.</summary>
    public MessagesResource Messages { get; }

    /// <summary>Manages webhook endpoints and deliveries, and verifies signatures.</summary>
    public WebhooksResource Webhooks { get; }

    /// <summary>Manages the account suppression list.</summary>
    public SuppressionsResource Suppressions { get; }

    /// <summary>Disposes the HTTP client the SDK created (never one passed in options).</summary>
    public void Dispose() => _ownedHttpClient?.Dispose();
}
