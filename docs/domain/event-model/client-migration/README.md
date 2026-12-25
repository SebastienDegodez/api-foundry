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
    Portal, « Changements » page : the command to copy, what it does, what it needs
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
| Outcome | View model | `TouchedCallsViewModel` | the calls and their changes, the changes to check, the unexplained lines, how many already failed, what was not read |

Rules:

- **The portal classifies, never the command line.** Only the changes it says breaking, on an operation the lock names, are looked for. A field the response gains, or a change of an operation the client does not hold, appears nowhere.
- **A touched call is a line that compiles today and will not.** The code is compiled twice, against the two clients; a line that already failed the same way is counted apart. A line counts once, whatever the number of its changes.
- **The compiler tells where, the change tells why.** Each refusal is blamed on the change whose member the generator named so; a line no change explains is told apart, with the words of the compiler, never counted.
- **A field that becomes required is a compile error.** Kiota writes every field as optional. In the copy it compiles, and there only, Foundry marks the field `required`: each construction of the object without it is listed, also one that gives the field on a later line.
- **A breaking change that no line shows is « à vérifier à la main »**: a header, a nullable that no longer is, a call the compiler accepts. It is not counted.
- **Only a merged version is a target.** One a pull request proposes may still change: `MigrationOnlyProposed`. The portal keeps the last comparison of an API, with the version before it: another pair is `MigrationNotCompared`.
- **The repository is looked at first.** Without .NET code Foundry generated for the API (no lock of its client, or that of a client in another language), the command refuses (`ClientNotGenerated`) before Kiota, dotnet or the portal is asked anything, and writes nothing.
- **A failure is never « aucun appel touché ».** A project that does not restore (`ConsumerBuildFailed`), one the compiler stops reading without a touched call to show (`ConsumerNotRead`), no project at all (`ConsumerProjectMissing`), an answer that is not the portal's (`MigrationSourceUnreadable`): each is a refusal. When some calls are found but a project was not read to the end, the project is named under the list.
- **The client is the pinned Kiota's.** A lock another version wrote is refused (`ClientLockOfOtherGenerator`), as the difference between the two generators would be blamed on the API.

Refusals of the repository: `ClientNotGenerated`, `ClientLockNotFromFoundry`, `ClientLockUnreadable`, `ClientLockOfOtherGenerator`, `ClientAlreadyAtVersion`. Of the machine: `ClientGeneratorMissing`, `ClientGeneratorOtherVersion`, `DotnetMissing`. Of the portal: `MigrationOnlyProposed`, `MigrationNotCompared`, `MigrationUnclassified`, `MigrationNotServed`, `MigrationSourceUnreadable`.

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
| `64` | `usage-error` | an empty API or version, or no address of an instance that can be called |

## Explain what to do without generated .NET code

A repository that calls the API by hand, or that generated the client of another API only, holds nothing to migrate. The refusal names the API and the command that generates its code, then the folder looked in, as the command may have been run out of the root of the repository; last, what that command can no longer do. Exit code `1`, `outcome` `unavailable`, reason `ClientNotGenerated`.

```text
aucun code .NET généré par foundry pour acme-orders dans ce dépôt : générez d'abord le code avec foundry client generate acme-orders --lang csharp
Cherché dans src/Generated/AcmeOrders/, depuis le dossier où vous lancez la commande : lancez-la à la racine du dépôt.
La migration compare du code déjà généré à une version antérieure. Sans verrou (kiota-lock.json), foundry client generate part de la version en vigueur : du code généré maintenant n'a rien à migrer vers elle.
```

- **Code generated now is of the version in force.** Without a lock, `foundry client generate` asks for no version. Once the breaking version is in force, a repository that calls the API by hand gets a client already at it, and `foundry migrate` answers `ClientAlreadyAtVersion`: its calls written by hand are never analysed. No option generates an older version.
- **The lock decides.** The client of an API is in `src/Generated/<Name>/`, its `kiota-lock.json` beside it. A client written elsewhere, by Kiota alone, is not seen.
- **A client in another language** (the `language` of its lock: Python, Java) gets the same refusal, whose second line names its folder and says that only the .NET migration exists. The Python client Foundry generates has a folder of its own, `src/generated/<name>/`, which the command given leaves as it is. One found in the folder of the .NET client is not replaced by that command, which refuses it (`ClientOfAnotherLanguage`): it is moved away first. A lock found in the Python folder that is not that of this API, or cannot be read, is not named: the repository holds no code of this API.

## Give the command on the « Changements » page

Trigger: a person reads the comparison of two versions of an API that holds a breaking change. The panel « Migrer depuis votre poste » is under the table of the changes, one per comparison; the page alone writes it, from the answer it already reads.

| The comparison | The panel |
| --- | --- |
| merged, with a breaking change | `foundry migrate acme-orders --to 3.0.0` and its copy button, what the command does and what it needs |
| only proposed, with a breaking change | no command, and why: `foundry migrate` refuses it (`MigrationOnlyProposed`) |
| without a breaking change, or that could not be classified | no panel |

The version is the one the comparison leads to. The panel names the version the client must have been generated at, as the portal compares no other pair, and says that without a lock `foundry client generate` starts from the version in force: the command serves code already generated.

## The repository is only read

- **A copy is compiled**, in the person's own data folder, readable by them alone, removed when the command ends, on Ctrl+C and SIGTERM too. What a run killed outright left is removed by the next one, once the system says no run holds it. `bin` and `obj` are written in the copy. A link is copied as what it leads to, also out of the repository.
- **A build that would leave the copy is refused before it starts** (`ConsumerBuildLeavesCopy`): a project that gives an absolute place for what it writes, or for a project it references.
- **The repository is compared before and after.** A command that a build runs can write anywhere, and Foundry cannot prevent it: a file created, changed or removed meanwhile refuses the list and is named (`RepositoryChanged`), whoever wrote it. The folders of the editors (`.vs`, `.idea`) and the inside of `.git`, but its hooks and its settings, are not compared.
- **What runs.** MSBuild evaluates every .NET project of the copy, which runs its property functions and its initial targets. The projects that use the client then run what their own build runs up to the compiler: pre-build events, targets hooked before the compiler, source generators. The projects they reference are built whole, their post-build events included, also when they are analysed themselves. Last, MSBuild evaluates the projects that use the client where they are, which runs no target. What is compiled is never run.
- **The person's token** goes to the Foundry instance alone: it is not passed to Kiota nor to dotnet.
- **Each tool has a time limit**, and is stopped with everything it started at the end of it, or when the command is interrupted.

## What is not read

`unread`, in the lines and in the document, names each project, framework, file or folder that may hold a call and was not read; when it leaves nothing to list, the command refuses (`ConsumerNotRead`). It names:

- a project MSBuild cannot evaluate, or that references a project the copy does not hold;
- a project the compiler did not read to the end, or its framework alone when the others were read. A project that references a broken one is among them;
- a file a project compiles and that the copy does not hold, as one a pattern finds out of the repository;
- a project in F# or Visual Basic that uses the client;
- a folder the person cannot list.

What it does not name, the limits of this analysis:

- Only the project references are followed: neither a `Reference` to a built file nor a package made of the client. A project that adds the client to what it compiles from one of its targets is not seen as using it.
- `node_modules`, `.git` and `.vs` are not looked in, nor `bin` and `obj` beside a project.
- Each project is compiled in its default configuration: the code under `#if RELEASE` is not read. It is compiled with the last version of C#, or `preview` when it asks for it.
- The settings above the repository (`Directory.Build.props`, `nuget.config`) are not in the copy. `$(SolutionDir)` is known when one folder alone holds the solutions.
- A generic `new()` on a type that has a field now required is told among the lines no change explains.
- A lock that does not say which Kiota wrote it is read as written by the pinned one.

## The JSON document

`--json` writes one document on one line of ASCII, alone, for a list as for a refusal. Only a command line Foundry cannot read (no `--to`, an option without its value) prints its usage on the error output, with exit code `64` and no document; an interruption writes none either. Its schema is published: [`schemas/migration-calls.v1.json`](../../../../schemas/migration-calls.v1.json). It follows the rules of the [document of a call](../operation-call/README.md#the-json-document).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| List the calls a version touches | #590 AC-01 (the three calls and their count), AC-03 (neither an optional field nor an operation the client does not hold) |
| The repository is only read | #590 AC-02 (same bytes, no file added) |
| Explain what to do without generated .NET code | #591 AC-01 (no generated code), AC-02 (another API alone) |
| Give the command on the « Changements » page | #591 AC-03 (the command to copy), AC-04 (what it does and needs) |
