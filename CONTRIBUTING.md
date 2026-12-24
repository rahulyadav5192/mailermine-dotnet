# Contributing

Thanks for helping improve the MailerMine .NET SDK.

## Generated code

`src/MailerMine/Generated/*.g.cs` is generated from `openapi.json` by
`scripts/generate.py`, and `docs/reference.md` by `scripts/reference.py`. Don't edit them
by hand: change the generator (or, for a spec error, the API's OpenAPI exporter) and
regenerate. CI fails if they are out of date.

## Setup

```bash
git clone https://github.com/rahulyadav5192/mailermine-dotnet.git
cd mailermine-dotnet
dotnet test
```

You need the .NET 10 SDK with the .NET 8 runtime (tests run on both), and Python 3.9+
(only to regenerate).

## Checks

Run these before opening a pull request; CI runs the same:

```bash
python3 scripts/generate.py && python3 scripts/reference.py
git status --porcelain              # prints nothing
dotnet build -c Release             # TreatWarningsAsErrors
dotnet test -c Release              # net8.0 and net10.0
dotnet pack src/MailerMine -c Release -o artifacts
```

## Guidelines

- **Same behaviour in every SDK.** This SDK mirrors the Node, Python, PHP, Go, Ruby and
  Java SDKs. A new method, option or error type needs the same change in all of them;
  `ParityTests` enforces the method list.
- **New spec operations** fail `EveryOperationIsWrappedOrListedAsUnwrapped` until they are
  wrapped or added to `UnwrappedOperations`.
- **Async:** every network method ends in `Async` and takes a final
  `CancellationToken cancellationToken = default` (`ParityTests` checks this).
- **Tests:** every method change needs a test against the fake API (`FakeApi.cs`); every
  new endpoint needs a row in `RoutesTests`.
- **Docs:** update `README.md`, the relevant guide in `docs/`, `CHANGELOG.md` (under
  *Unreleased*), and regenerate `docs/reference.md`. If you change a public signature,
  update `examples/` too (the tests run them).
- **No dependencies** beyond the base class library.
- **Compatibility:** don't remove or change public signatures in a minor release.

## Releasing (maintainers)

1. Update `<Version>` in `src/MailerMine/MailerMine.csproj`, `MailerMineClient.Version`,
   and `CHANGELOG.md`.
2. Merge to `main` and tag `v1.4.0`.
3. `dotnet pack src/MailerMine -c Release -o artifacts` and push with the maintainer's
   NuGet API key: `dotnet nuget push artifacts/MailerMine.1.4.0.nupkg --source nuget.org`.
