# {{Project}}

The .NET client of {{Api|line}}, written by [Kiota](https://learn.microsoft.com/openapi/kiota/) {{KiotaVersion}} from the
contract {{Api|line}} {{Version|line}} (`contract/{{ContractFile}}`), compatible with Native AOT.

API Foundry initialised this repository. Who owns what is written in `.foundry/manifest.json`:

| Path | Owner |
| --- | --- |
| `{{Generated}}/` | generated: only a regeneration by API Foundry rewrites it, never edit it |
| every other file | created once: the team's, API Foundry never touches it again |

## Use the client

```csharp
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;

var client = new {{Project}}.{{ClassName}}(new HttpClientRequestAdapter(new AnonymousAuthenticationProvider()));
```

With no address given, the client calls the mock of {{Api|line}} named in the contract; set `BaseUrl` on the request adapter
to call another server.

## Build and test

```shell
dotnet publish tests/{{Project}}.AotCheck -c Release -r linux-x64   # Native AOT, every trimming and AOT warning an error
dotnet test --project tests/{{Project}}.Tests -c Release            # against a Microcks started by Testcontainers (Docker)
```

The CI (`.github/workflows/ci.yml`) runs both on every pull request. Publishing the package is left to the team.

Its check « Code généré intact » has Kiota generate the client again from `contract/{{ContractFile}}`, without API Foundry, and
fails when `{{Generated}}/` or its `kiota-lock.json` differs, naming each file: put your own code in
`{{Custom}}/`. The contract and the version of Kiota change with a regeneration by API Foundry: what Kiota
reads of the contract, or its version, changed alone makes the check fail and name `kiota-lock.json`.

.NET (`global.json`) and Kiota (`.config/dotnet-tools.json`) are pinned to the versions API Foundry used. Only a
regeneration by API Foundry changes the version of Kiota: Dependabot never proposes it. Dependabot proposes the next versions
of the packages and of the actions, the packages `Microsoft.Kiota.*` together and never to a new major version, which goes with
a regeneration.
