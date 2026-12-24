# Installation

```bash
dotnet add package MailerMine
```

or in your project file:

```xml
<PackageReference Include="MailerMine" Version="1.3.0" />
```

## Requirements

- .NET 8 or later (tested on .NET 8 and .NET 10).
- No dependencies beyond the base class library (`System.Net.Http`, `System.Text.Json`).
- Nullable reference types are annotated throughout, and the package ships XML docs for
  IntelliSense.

## Building from source

```bash
git clone https://github.com/rahulyadav5192/mailermine-dotnet.git
cd mailermine-dotnet
dotnet test
dotnet pack src/MailerMine -c Release -o ./artifacts   # MailerMine.1.3.0.nupkg
```

## Your API key

Create a key in the MailerMine dashboard under **API Keys** and keep it out of source
control (use user secrets, environment variables or a vault).
`new MailerMineClient()` reads `MAILERMINE_API_KEY` from the environment:

```bash
export MAILERMINE_API_KEY="mailermine_..."
```

Next: [Quick start](quick-start.md).
