# Changelog

All notable changes to the `MailerMine` NuGet package are documented here.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this
project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.3.0] - 2026-12-24

First release. The version matches the feature level of the Node, Python, PHP, Go and
Ruby SDKs (1.3.0), so the same version number means the same API coverage across SDKs.

### Added

- All 18 resources and 174 methods of `@mailermine/node`, checked by a parity test, as
  `...Async` methods that each take an optional `CancellationToken`.
- Model, enum-constant and query-parameter classes and the operation table generated from
  the API's `openapi.json` by `scripts/generate.py` (deterministic; stdlib only), with
  nullable annotations. Decoding is lenient: unknown fields are ignored and a field with
  an unexpected type is skipped instead of failing the call.
- `ConfigureContactImportRequest.FieldMappings` is a `Dictionary<string, string>` (CSV
  column header to contact field).
- `HttpClient` transport with retries (exponential backoff and jitter): 429 always (unless
  `Retry-After` exceeds `MaxRetryDelay`); 502/503/504 and network errors only for
  GET/HEAD/OPTIONS/PUT/DELETE or requests with an `Idempotency-Key`. Per-attempt timeout;
  cancellation stops retry waits.
- Automatic `Idempotency-Key` (UUID v4) on `POST /emails`, reused across retries;
  `SendOptions.IdempotencyKey` to set your own.
- Exceptions (`AuthenticationException`, `PlanException`, `MissingScopeException`,
  `NotFoundException`, `ValidationException`, `RateLimitException`) deriving from
  `MailerMineException`, with `IsRetryable` and rate-limit state.
- `MailerMineClient.RateLimit` with the latest `X-RateLimit-*` headers.
- `WebhookSignature.Verify` / `VerifyHeaders` (header lookup or key/value pairs) for the
  `"{timestamp}.{body}"` HMAC-SHA256 scheme, with replay protection and the legacy
  `X-Relay-*` headers; `WebhookEventPayload` and `WebhookEvents` constants.
- `Scopes` constants and presets.
- `MAILERMINE_API_KEY` and `MAILERMINE_BASE_URL` environment fallbacks.
- Guides in `docs/`, a generated method reference (`scripts/reference.py`), and ten
  runnable examples that the test suite runs against a fake API.
