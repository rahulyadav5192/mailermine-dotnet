using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MailerMine;

/// <summary>
/// Verifies MailerMine webhook signatures. Needs no client, so it also works in
/// a process that only receives webhooks.
/// </summary>
/// <remarks>
/// MailerMine signs <c>"{timestamp}.{rawBody}"</c> with HMAC-SHA256 and sends the timestamp in
/// <c>X-MailerMine-Timestamp</c> and the signature in <c>X-MailerMine-Signature</c>
/// (<c>sha256=&lt;hex&gt;</c>). Always pass the raw request body, byte for byte, not re-encoded JSON.
/// </remarks>
public static class WebhookSignature
{
    /// <summary>The default maximum age of a signed timestamp (5 minutes).</summary>
    public static readonly TimeSpan DefaultTolerance = TimeSpan.FromMinutes(5);

    /// <summary>The signature header.</summary>
    public const string SignatureHeader = "X-MailerMine-Signature";

    /// <summary>The timestamp header.</summary>
    public const string TimestampHeader = "X-MailerMine-Timestamp";

    /// <summary>
    /// Checks a webhook signature. Pass the timestamp so the signature matches and stale
    /// deliveries are rejected (replay protection); with a null or empty timestamp only a
    /// body-only signature is checked (legacy). Prefer <see cref="VerifyHeaders(string, Func{string, string?}, string, TimeSpan?)"/>.
    /// </summary>
    /// <param name="payload">The raw request body.</param>
    /// <param name="signature">The <c>X-MailerMine-Signature</c> header value.</param>
    /// <param name="secret">The webhook's signing secret.</param>
    /// <param name="timestamp">The <c>X-MailerMine-Timestamp</c> header value.</param>
    /// <param name="tolerance">Maximum timestamp age. <see cref="TimeSpan.Zero"/> or negative disables the age check. Defaults to 5 minutes.</param>
    /// <returns>True when the signature is valid.</returns>
    public static bool Verify(string payload, string? signature, string? secret, string? timestamp, TimeSpan? tolerance = null) =>
        Verify(payload, signature, secret, timestamp, tolerance, DateTimeOffset.UtcNow);

    internal static bool Verify(string payload, string? signature, string? secret, string? timestamp, TimeSpan? tolerance, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(secret) || string.IsNullOrWhiteSpace(signature))
        {
            return false;
        }
        var sig = signature.Trim();
        if (sig.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
        {
            sig = sig.Substring("sha256=".Length);
        }
        byte[] given;
        try
        {
            given = Convert.FromHexString(sig);
        }
        catch (FormatException)
        {
            return false;
        }
        if (given.Length != 32)
        {
            return false;
        }

        var signed = payload ?? string.Empty;
        if (!string.IsNullOrEmpty(timestamp))
        {
            if (!long.TryParse(timestamp.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seconds))
            {
                return false;
            }
            var maxAge = tolerance ?? DefaultTolerance;
            if (maxAge > TimeSpan.Zero && Math.Abs(now.ToUnixTimeSeconds() - seconds) > maxAge.TotalSeconds)
            {
                return false;
            }
            signed = seconds.ToString(CultureInfo.InvariantCulture) + "." + signed;
        }

        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(signed));
        return CryptographicOperations.FixedTimeEquals(expected, given);
    }

    /// <summary>
    /// Checks a webhook from its request headers (<c>X-MailerMine-Signature</c> and
    /// <c>X-MailerMine-Timestamp</c>, falling back to the legacy <c>X-Relay-*</c> names).
    /// Both headers are required.
    /// </summary>
    /// <example>
    /// ASP.NET Core:
    /// <code>
    /// var ok = WebhookSignature.VerifyHeaders(body, name => Request.Headers[name], secret);
    /// </code>
    /// </example>
    /// <param name="payload">The raw request body.</param>
    /// <param name="header">Looks up a header by name (case-insensitively); returns null or empty when absent.</param>
    /// <param name="secret">The webhook's signing secret.</param>
    /// <param name="tolerance">Maximum timestamp age; see <see cref="Verify(string, string?, string?, string?, TimeSpan?)"/>.</param>
    public static bool VerifyHeaders(string payload, Func<string, string?> header, string? secret, TimeSpan? tolerance = null)
    {
        ArgumentNullException.ThrowIfNull(header);
        string? First(params string[] names)
        {
            foreach (var name in names)
            {
                var value = header(name);
                if (!string.IsNullOrEmpty(value))
                {
                    return value;
                }
            }
            return null;
        }

        var signature = First(SignatureHeader, "X-Relay-Signature");
        var timestamp = First(TimestampHeader, "X-Relay-Timestamp");
        if (signature is null || timestamp is null)
        {
            return false;
        }
        return Verify(payload, signature, secret, timestamp, tolerance);
    }

    /// <summary>Checks a webhook from a header dictionary (keys matched case-insensitively).</summary>
    public static bool VerifyHeaders(string payload, IEnumerable<KeyValuePair<string, string>> headers, string? secret, TimeSpan? tolerance = null)
    {
        ArgumentNullException.ThrowIfNull(headers);
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in headers)
        {
            if (!map.ContainsKey(key) && !string.IsNullOrEmpty(value))
            {
                map[key] = value;
            }
        }
        return VerifyHeaders(payload, name => map.TryGetValue(name, out var v) ? v : null, secret, tolerance);
    }
}
