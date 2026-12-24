using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace MailerMine;

/// <summary>
/// Thrown for every failed API call. Specific failures throw a subclass:
/// <list type="bullet">
/// <item>401: <see cref="AuthenticationException"/></item>
/// <item>403: <see cref="MissingScopeException"/> (when <c>errors.scope</c> is present) or <see cref="PlanException"/></item>
/// <item>404: <see cref="NotFoundException"/></item>
/// <item>422: <see cref="ValidationException"/></item>
/// <item>429: <see cref="RateLimitException"/></item>
/// </list>
/// Network failures and timeouts throw this type with <see cref="StatusCode"/> 0 and the
/// cause in <see cref="Exception.InnerException"/>. Cancelling your own
/// <see cref="System.Threading.CancellationToken"/> throws <see cref="OperationCanceledException"/>.
/// </summary>
public class MailerMineException : Exception
{
    /// <summary>Creates an exception.</summary>
    public MailerMineException(string message, int statusCode = 0, JsonNode? body = null, RateLimitInfo? rateLimit = null, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        Body = body;
        RateLimit = rateLimit;
    }

    /// <summary>The HTTP status, or 0 for network and client-side errors.</summary>
    public int StatusCode { get; }

    /// <summary>The decoded JSON error body, or a JSON string holding the raw text if it was not JSON.</summary>
    public JsonNode? Body { get; }

    /// <summary>The rate-limit state from the error response, if sent.</summary>
    public RateLimitInfo? RateLimit { get; }

    /// <summary>Whether retrying the same request later may succeed (429 and 5xx).</summary>
    public bool IsRetryable => StatusCode == 429 || StatusCode >= 500;
}

/// <summary>401: the API key is missing, invalid, expired or revoked.</summary>
public class AuthenticationException : MailerMineException
{
    /// <summary>Creates an exception.</summary>
    public AuthenticationException(string message, int statusCode, JsonNode? body, RateLimitInfo? rateLimit)
        : base(message, statusCode, body, rateLimit)
    {
    }
}

/// <summary>403: the account plan or API key does not permit the operation.</summary>
public class PlanException : MailerMineException
{
    /// <summary>Creates an exception.</summary>
    public PlanException(string message, int statusCode, JsonNode? body, RateLimitInfo? rateLimit)
        : base(message, statusCode, body, rateLimit)
    {
    }
}

/// <summary>
/// 403 with <c>errors.scope</c>: the API key is valid but lacks a scope this endpoint
/// requires. Extends <see cref="PlanException"/>, so existing catch blocks keep matching.
/// </summary>
public class MissingScopeException : PlanException
{
    /// <summary>Creates an exception.</summary>
    public MissingScopeException(string message, int statusCode, JsonNode? body, RateLimitInfo? rateLimit, IReadOnlyList<string> missingScopes)
        : base(message, statusCode, body, rateLimit)
    {
        MissingScopes = missingScopes;
    }

    /// <summary>The scopes the key would need, e.g. <c>["domains.read"]</c>.</summary>
    public IReadOnlyList<string> MissingScopes { get; }
}

/// <summary>404: the requested object does not exist.</summary>
public class NotFoundException : MailerMineException
{
    /// <summary>Creates an exception.</summary>
    public NotFoundException(string message, int statusCode, JsonNode? body, RateLimitInfo? rateLimit)
        : base(message, statusCode, body, rateLimit)
    {
    }
}

/// <summary>422: the request failed validation.</summary>
public class ValidationException : MailerMineException
{
    /// <summary>Creates an exception.</summary>
    public ValidationException(string message, int statusCode, JsonNode? body, RateLimitInfo? rateLimit, IReadOnlyDictionary<string, IReadOnlyList<string>> errors)
        : base(message, statusCode, body, rateLimit)
    {
        Errors = errors;
    }

    /// <summary>Each invalid field mapped to its messages.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Errors { get; }

    internal static ValidationException RequiredField(string field)
    {
        var message = $"The {field} field is required.";
        return new ValidationException(message, 422, null, null, new Dictionary<string, IReadOnlyList<string>> { [field] = new[] { message } });
    }
}

/// <summary>429: the API rate limit was exceeded.</summary>
public class RateLimitException : MailerMineException
{
    /// <summary>Creates an exception.</summary>
    public RateLimitException(string message, int statusCode, JsonNode? body, RateLimitInfo? rateLimit, int? retryAfter)
        : base(message, statusCode, body, rateLimit)
    {
        RetryAfter = retryAfter;
    }

    /// <summary>The <c>Retry-After</c> header in seconds, or null if absent.</summary>
    public int? RetryAfter { get; }
}
