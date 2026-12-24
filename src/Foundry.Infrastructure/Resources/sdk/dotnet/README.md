# {{Project}}

The .NET client of {{Api|line}}, written by [Kiota](https://learn.microsoft.com/openapi/kiota/) {{KiotaVersion}} from the
contract {{Api|line}} {{Version|line}} (`contract/{{ContractFile}}`), compatible with Native AOT.

API Foundry initialised this repository. Who owns what is written in `.foundry/manifest.json`:

| Path | Owner |
| --- | --- |
| `{{Generated}}/` and `contract/{{ContractFile}}` | generated: only a regeneration rewrites them, together, never edit them |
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

## Regenerate

When a new contract of {{Api|line}} is in force, API Foundry starts `.github/workflows/regenerate.yml`, which also checks every
night that no start was lost. It opens one pull request, or updates the one still open, keeping the commits you put on it: the
generated code, the contract and `.foundry/manifest.json` change, nothing else, and the CI runs on it. A pull request you close
without merging is not opened again by the nightly check for the same version.

The workflow runs what the default branch holds, its versions of .NET and of Kiota included, never the branch of the pull
request. A run that failed or was stopped is made good by the next one: start it again by hand, or wait for the night.

The workflow proves who it is with the OIDC token GitHub signs for it: no secret to keep. It needs two things of the settings of
the repository:

- Actions > General: « Allow GitHub Actions to create and approve pull requests »;
- the variables `FOUNDRY_URL` (the public address of API Foundry) and `FOUNDRY_CLI_VERSION`, when they differ from the ones
  written in the workflow.

By hand, with the `foundry` command line, the Kiota of `.config/dotnet-tools.json` in the PATH and your own token:
`foundry client generate <api> --project`, the API named in the manifest.
