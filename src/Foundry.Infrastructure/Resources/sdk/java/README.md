# {{ArtifactId}}

The Java client of {{Api|line}}, written by [Kiota](https://learn.microsoft.com/openapi/kiota/) {{KiotaVersion}} from the
contract {{Api|line}} {{Version|line}} (`contract/{{ContractFile}}`), for Java {{OldestJava}} and later.

API Foundry initialised this repository. Who owns what is written in `.foundry/manifest.json`:

| Path | Owner |
| --- | --- |
| `{{Generated}}/` and `contract/{{ContractFile}}` | generated: only a regeneration rewrites them, together, never edit them |
| the `version` of `{{ProjectFile}}` and the head entry of `CHANGELOG.md` | the team's files, in which a regeneration writes these alone |
| every other file | created once: the team's, API Foundry never touches it again |

The library has its own version, not the one of the contract. It starts at {{SdkVersion}}; a regeneration raises the major number for a
change that breaks a consumer, the minor one for any other change that adds or alters a call, the patch otherwise: its
documentation changed, or a schema was renamed, which renames a class; the changelog then asks to read the generated code again.

## Use the client

Publish the library to the repository of your company (its `groupId` in `pom.xml` first), or install it on your machine with
`mvn install -DskipTests`, then declare it:

```xml
<dependency>
  <groupId>{{GroupId}}</groupId>
  <artifactId>{{ArtifactId}}</artifactId>
  <version>{{SdkVersion}}</version>
</dependency>
```

```java
import {{Namespace}}.{{ClassName}};
import com.microsoft.kiota.authentication.AnonymousAuthenticationProvider;
import com.microsoft.kiota.bundle.DefaultRequestAdapter;

{{ClassName}} client = new {{ClassName}}(new DefaultRequestAdapter(new AnonymousAuthenticationProvider()));
```

With no address given, the client calls the mock of {{Api|line}} named in the contract; call `setBaseUrl` on the request adapter
to call another server.

## Build and test

```shell
mvn verify        # against a Microcks started by Testcontainers (Docker)
```

The CI (`.github/workflows/ci.yml`) runs it on every pull request, on Java {{OldestJava}} and {{LatestJava}}. Publishing the library is left to the team.

Its check « Code généré intact » has Kiota generate the client again from `contract/{{ContractFile}}`, without API Foundry, and
fails when `{{Generated}}/` or its `kiota-lock.json` differs, naming each file: put your own code in
`{{Custom}}/`. The contract and the version of Kiota change with a regeneration by API Foundry: what Kiota
reads of the contract, or its version, changed alone makes the check fail and name `kiota-lock.json`.

Kiota is a .NET tool: the CI alone runs it, at the version of `.config/dotnet-tools.json`, on the .NET of `global.json`. You need neither to
use, build or test the client. Dependabot proposes the next versions of the libraries and of the actions, those
of `com.microsoft.kiota` together and never to a new major version, which goes with a regeneration; nor `jakarta.annotation-api`
or JUnit to one, which asks for a later Java.

## Regenerate

When a new contract of {{Api|line}} is in force, API Foundry starts `.github/workflows/regenerate.yml`, which also checks every
night that no start was lost. It opens one pull request, or updates the one still open, keeping the commits you put on it: the
generated code, the contract and `.foundry/manifest.json` change, then the `version` of the project and its entry in
`CHANGELOG.md`, nothing else, and the CI runs on it. A pull request you close
without merging is not opened again by the nightly check for the same version.

The version and the entry are deduced from every change between the contract of the default branch and the one in force: a pull
request updated for a newer contract is never raised twice. What you write on its branch stays: another version, unless a later
contract calls for a higher one or it is below the one of the default branch, and your own lines of the changelog, in the section
where you put them. Keep the line « Contrat … » as it is: the next run finds its entry by it. A section `## [Unreleased]` stays first.

If you would rather manage the version elsewhere, write it as a property, `${revision}`, or take it
from a parent project: the changelog then says which number to raise and the project is left as it is. So
it is for a version written another way than three numbers and a mark, as `1.0.RELEASE`. A `-SNAPSHOT` is a version not
released yet: a regeneration writes the version it leads to, without the mark; put it back on the pull request if you go on with it.

The workflow runs what the default branch holds, its versions of .NET and of Kiota included, never the branch of the pull
request. A run that failed or was stopped is made good by the next one: start it again by hand, or wait for the night.

The workflow proves who it is with the OIDC token GitHub signs for it: no secret to keep. It needs two things of the settings of
the repository:

- Actions > General: « Allow GitHub Actions to create and approve pull requests »;
- the variables `FOUNDRY_URL` (the public address of API Foundry) and `FOUNDRY_CLI_VERSION`, when they differ from the ones
  written in the workflow.

By hand, with the `foundry` command line and your own token (and the Kiota of `.config/dotnet-tools.json` in the PATH, when the command
line carries another version):
`foundry client generate <api> --project`, the API named in the manifest, on the default branch: on the branch of a pull request
still open, the version would be raised and the entry written a second time.
