# {{Project}}

The .NET client of {{Api|line}}, written by [Kiota](https://learn.microsoft.com/openapi/kiota/) {{KiotaVersion}} from the
contract {{Api|line}} {{Version|line}} (`contract/{{ContractFile}}`), compatible with Native AOT.

API Foundry initialised this repository. Who owns what is written in `.foundry/manifest.json`:

| Path | Owner |
| --- | --- |
| `{{Generated}}/` and `contract/{{ContractFile}}` | generated: only a regeneration rewrites them, together, never edit them |
| the `<Version>` of `{{ProjectFile}}` and the head entry of `CHANGELOG.md` | the team's files, in which a regeneration writes these alone |
| every other file | created once: the team's, API Foundry never touches it again |

The package has its own version, not the one of the contract. It starts at {{SdkVersion}}; a regeneration raises the major number for a
change that breaks a consumer, the minor one for any other change that adds or alters a call, the patch otherwise: its
documentation changed, or a schema was renamed, which renames a C# class; the changelog then asks to read the generated code again.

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

