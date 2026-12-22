# Calls touched by a new version of an API

`foundry migrate <api> --to <version>` lists the lines of a .NET repository that the breaking changes of a version touch, before anyone migrates it. It changes nothing: the count tells the work, the list tells where.

Contexts: ClientGeneration (one query), entry points (`Foundry.Cli`); reads the « Changements » page and the contract the Catalogue serves. PRD: FR-505, FR-301.

```mermaid
timeline
  title Calls touched by a new version of an API
  section Query
    ListTouchedCalls : an API, the version aimed at : the touched calls, the changes to check by hand
  section Tools of the person's machine
    Kiota : the client at the version aimed at, with the operations of the lock
    .NET SDK : the code of the repository, compiled in a copy
  section Display
    Terminal : a line per call, or one JSON document, and an exit code
```

## List the calls a version touches

Context: ClientGeneration. Trigger: a person, or their agent, runs `foundry migrate acme-orders --to 3.0.0` in the repository `foundry client generate` wrote the client in.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListTouchedCalls` | `ApiName`, `ApiVersion` |
| Reads | Gateway | `IPinnedClientGenerator`, `IInstalledClientGeneratorGateway`, `IClientLocksGateway` | the version of Kiota pinned, installed, and of the lock; the version of the API and the operations the lock fixes |
| Reads | Gateway | `IClientMigrationSources`: asked of the Foundry instance with the person's identity (`GET /api/portal/apis/{name}/changes`, `GET /api/portal/apis/{name}/client-contract?version=…`) | the comparisons, each change with the verdict of the portal; the contract at the version aimed at |
| Decides | Value object | `ClassifiedChanges.Breaking` | the breaking changes of the operations of the lock |
| Reads | Gateway | `IConsumerCompilationsGateway` | what the compiler refuses against the client of the repository, then against the new one, and what each change touches of the client (`ChangeTraces`) |
| Decides | Value object | `MigrationCompilation` | the touched calls, the lines no change explains, the changes to check by hand |
| Outcome | View model | `TouchedCallsViewModel` | the calls and their changes, the changes to check, the unexplained lines, how many already failed, the projects not read |

Rules:

- **The portal classifies, never the command line.** Only the changes it says breaking, on an operation the lock names, are looked for. A field the response gains, or a change of an operation the client does not hold, appears nowhere.
- **A touched call is a line that compiles today and will not.** The code is compiled twice, against the two clients; a line that already failed the same way is counted apart. A line counts once, whatever the number of its changes.
- **The compiler tells where, the change tells why.** Each refusal is blamed on the change whose member the generator named so; a line no change explains is told apart, with the words of the compiler, never counted.
- **A field that becomes required is a compile error.** Kiota writes every field as optional. In the copy it compiles, and there only, Foundry marks the field `required`: each construction of the object without it is listed, also one that gives the field on a later line.
- **A breaking change that no line shows is « à vérifier à la main »**: a header, a nullable that no longer is, a call the compiler accepts. It is not counted.
- **Only a merged version is a target.** One a pull request proposes may still change: `MigrationOnlyProposed`. The portal keeps the last comparison of an API, with the version before it: another pair is `MigrationNotCompared`.
- **A failure is never « aucun appel touché ».** A project that does not restore (`ConsumerBuildFailed`), one the compiler stops reading without a touched call to show (`ConsumerNotRead`), no project at all (`ConsumerProjectMissing`), an answer that is not the portal's (`MigrationSourceUnreadable`): each is a refusal. When some calls are found but a project was not read to the end, the project is named under the list.
- **The client is the pinned Kiota's.** A lock another version wrote is refused (`ClientLockOfOtherGenerator`), as the difference between the two generators would be blamed on the API.

Refusals of the repository: `ClientNotGenerated`, `ClientLockNotFromFoundry`, `ClientLockOfOtherGenerator`, `ClientAlreadyAtVersion`. Of the machine: `ClientGeneratorMissing`, `ClientGeneratorOtherVersion`, `DotnetMissing`. Of the portal: `MigrationOnlyProposed`, `MigrationNotCompared`, `MigrationUnclassified`, `MigrationNotServed`, `MigrationSourceUnreadable`.

```text
acme-orders 2.4.1 → 3.0.0 · 3 appels touchés
src/Api.cs:118 customerId requis · orders.create, requête
src/Api.cs:131 customerId requis · orders.create, requête
src/OrderView.cs:42 status PENDING retiré · orders.get, réponse 200
```

| Exit code | `outcome` | When |
| --- | --- | --- |
| `0` | `listed` | the list, even with touched calls, even empty |
| `1` | `unavailable` | no list could be made |
| `64` | `usage-error` | no version, or no address of an instance that can be called |

## The repository is only read

- **A copy is compiled**, in the person's own data folder, readable by them alone, removed when the command ends however it ends. `bin` and `obj` are written there. A link that leads out of the repository is not followed for a folder.
- **What runs** is what a build of the consumer runs up to the compiler: the evaluation of their projects, their source generators, the targets hooked before the compiler, and the whole build of the projects they reference. What they compile is never run, nor what follows the compiler in the project analysed.
- **The person's token** goes to the Foundry instance alone: Kiota and dotnet are started without it.
- **Each tool has a time limit**, and is stopped with everything it started at the end of it, or when the person interrupts.

## The JSON document

`--json` writes one document on one line of ASCII, alone, for a list as for a refusal. Its schema is published: [`schemas/migration-calls.v1.json`](../../../../schemas/migration-calls.v1.json). It follows the rules of the [document of a call](../operation-call/README.md#the-json-document).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| List the calls a version touches | #590 AC-01 (the three calls and their count), AC-03 (neither an optional field nor an operation the client does not hold) |
| The repository is only read | #590 AC-02 (same bytes, no file added) |
