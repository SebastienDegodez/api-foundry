# Calls touched by a new version of an API

`foundry migrate <api> --to <version>` lists the lines of a .NET repository that the breaking changes of a version touch, before anyone migrates it, each with the fix the published migration guide of its change gives. It changes nothing without `--apply`: the count tells the work, the list tells where, the fixes tell what to write.

Contexts: ClientGeneration (one query), entry points (`Foundry.Cli`); reads the « Changements » page and the contract the Catalogue serves. PRD: FR-505, FR-301, FR-304.

```mermaid
timeline
  title Calls touched by a new version of an API
  section Query
    ListTouchedCalls : an API, the version aimed at : the touched calls and their fixes, the changes to check by hand
  section Command line
    --apply : the fixes shown, written in the repository, all or none
  section Tools of the person's machine
    Kiota : the client at the version aimed at, with the operations of the lock
    .NET SDK : the code of the repository, compiled in a copy
  section Display
    Terminal : a line per call, or one JSON document, and an exit code
    Portal, « Changements » page : the command to copy, what it does, its variant with --apply, the shape of the result, what it needs
```

## List the calls a version touches

Context: ClientGeneration. Trigger: a person, or their agent, runs `foundry migrate acme-orders --to 3.0.0` in the repository `foundry client generate` wrote the client in.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListTouchedCalls` | `ApiName`, `ApiVersion` |
| Reads | Gateway | `IPinnedClientGenerator`, `IInstalledClientGeneratorGateway`, `IClientLocksGateway` | the version of Kiota pinned, installed, and of the lock; the version of the API and the operations the lock fixes |
| Reads | Gateway | `IClientMigrationSources`: asked of the Foundry instance with the person's identity (`GET /api/portal/apis/{name}/changes`, `GET /api/portal/apis/{name}/client-contract?version=…`) | the comparisons, each change with the verdict of the portal and its guide when it is published; the contract at the version aimed at |
| Decides | Value object | `ClassifiedChanges.Breaking` | the breaking changes of the operations of the lock |
| Reads | Gateway | `IConsumerCompilationsGateway` | what the compiler refuses against the client of the repository, then against the new one, and what each change touches of the client (`ChangeTraces`); what the guides make of the calls, compiled too (`MigrationAnalysis`) |
| Decides | Value object | `MigrationCompilation` | the touched calls, the lines no change explains, the changes to check by hand |
| Decides | Value object | `CallFixes` | the fix of each touched call, or why it has none (`MissingFix`) |
| Outcome | View model | `TouchedCallsViewModel` | the calls, their changes and their fixes, the files once fixed, the changes to check, the unexplained lines, how many already failed, what was not read |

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
acme-orders 2.4.1 → 3.0.0 · 2 appels touchés
src/Api.cs:118 customerId requis · orders.create, requête
  -        await orders.Orders.PostAsync(new OrderRequest { Amount = amount });
  +        await orders.Orders.PostAsync(new OrderRequest { Amount = amount, CustomerId = customerId });
src/OrderView.cs:42 status PENDING retiré · orders.get, réponse 200
  sans correctif : transformation du guide inapplicable
1 correctif proposé, rien n'est appliqué sans --apply
```

| Exit code | `outcome` | When |
| --- | --- | --- |
| `0` | `listed` | the list, even with touched calls, even empty |
| `1` | `unavailable` | no list could be made, or the fixes `--apply` asked for could not be written |
| `64` | `usage-error` | an empty API or version, or no address of an instance that can be called |

## Propose the fix of each call

The guide of a change shows an example call before and after it, in the names of Kiota. A fix is that change made to the person's own line; it is right, or it is absent.

| Of the guide | Of the person's code |
| --- | --- |
| the member of the object sent, or the parameter of the query, that its two calls differ by, and whether it is added or removed | everything else: the names, the other arguments, the order, the line ends, the blanks, the comments, and the value written |

Rules:

- **Deterministic, and drawn from a published guide alone.** No AI writes a fix. A change whose guide is not published gives « sans correctif : aucun guide de migration publié ».
- **Read on the syntax tree, by the person's compiler.** Roslyn is not linked in the command line: `Foundry.MigrationFixes`, a source generator that generates nothing, is embedded in it and loaded by the compiler of the .NET SDK, in the copy, and reports each edit in its SARIF document. A compiler too old to load it gives « le SDK .NET de ce poste n'a pas pu en chercher ».
- **No value is invented.** The value of the example is of the example. A field to add takes the one local, parameter, field or property in scope that has its name, whatever the case and a leading `_`, whose type the field takes as it is and that the compiler knows is not null there (`var` included). None, or several: no fix. When nothing there has that name, the line says so: « … (rien à cet endroit ne porte le nom du champ à ajouter) ». What the code sets once for every call is no value: a constant, a static field or property set once, a field or property only read that the code sets to a constant. It often holds the name of a header or of a claim. A property whose code computes the constant, or a variable set to one, is not told apart. Where nulls are not followed (`#nullable disable`), only a type without null, as a number, is given.
- **Nothing the person wrote is lost.** A field or a parameter to remove goes when its value is a name or a literal: a call in it would no longer be made. A comment beside it, a compiler directive in the object, a field given on a later line: no fix.
- **A field renamed in its object keeps its value.** The portal sees a field gone and another added, and nothing tells a rename from two changes. So a field stays, and its call has no fix, while the version adds to the same type a field, required or optional, that the object neither has nor is given by its fix. A parameter of the query goes by the same rule: the new one must be given to the same query by a line beside, whatever way the code takes. A field that is only gone waits too when an unrelated one is added. A field moved to another object, as `address.zip` become `postalCode` of the request, is out of this rule: its value is removed, and the diff is there to be read.
- **An object is fixed whole or not at all.** Its fix makes every change whose guide is published, or none; when it both gains and loses fields, each of its touched lines shows the whole. A line two changes touch has a fix when each gives one. When a change of the object has no published guide, the others are still made, but never on its line. Two fixes that change the same words differently are both refused.
- **A call told without fix is left as it is.** A fix that would change its line, as a comma added after the last field of an object on several lines, is refused with it.
- **The compiler has the last word.** The copy is compiled again with the fixes against the version aimed at. A fix that leaves its line refused, or has another refused, is dropped and the others are compiled again, three times at most; then none is proposed. That compilation follows the warnings of the project (`TreatWarningsAsErrors`, `NoWarn`, `.editorconfig`): a fix that causes one its build refuses, as a variable no longer used, is not proposed. The compiler tells less of code that still fails: a warning of a method another call breaks, or of an analyzer while any call is left without a fix, is only seen once the rest is mended.
- **The list never depends on the fixes.** When the compiler stops halfway with the generator, it is run again without: the calls are listed, « le SDK .NET de ce poste n'a pas pu en chercher ». A project MSBuild meets twice in a run, as a client in a project of its own, is compiled once: the second time is no stop.
- **The files Foundry adds to the copy are not judged.** They are marked as generated and silence the warnings, whatever the analyzers of the person refuse.
- **A guide that does not apply is no failure.** « sans correctif : transformation du guide inapplicable »: no diff, no part of the count, untouched by `--apply`, exit code `0`. It is the case of every guide whose two calls are the same, as that of a value a response no longer has: the guide shows how to call, not how to read the answer.
- **A guide is text written by others.** It is parsed, never run, read up to 20 000 characters a call and a bounded depth, and none of it is written in the code. What the terminal shows of the code is freed of its control characters, but for tabulations.
- **Some files are left alone**: generated ones (`Generated` folders, `.g.cs`, `.designer.cs`, `<auto-generated>`), those a link leads to, of another repository, or whose bytes are neither UTF-8 nor marked as another Unicode encoding.

The lines shown under a call are the whole lines its fix changes. When fixes of two calls change the same line, both show it with the two fixes, as it will be written.

## Write the fixes with `--apply`

Trigger: the person runs the same command with `--apply`. It analyses again, then writes exactly what it shows.

- **All or none.** Each file must still have the text that was analysed and be writable; each new content is written whole beside its file, then takes its place at once. One that cannot be written refuses them all (`FixesNotWritten`), and those already in place are put back; a file that cannot be is named.
- **Work not committed is no obstacle.** Git is not asked: the fixes are made on the files as they are, around what is not committed. A person who wants the fixes alone in a commit commits first.
- **A stop before the first file takes its place writes nothing.** After it, the files left are put in place too. A run killed outright may leave a file named `.<file>.<number>.foundry` beside the original, never a file half written; killed between two files, it leaves some fixed and others not, and says nothing: the same command, run again, fixes those left.
- **The encoding, its mark, the line ends and the Unix rights of a file are kept.** Its hard links, its owner and its Windows access list are not: another file takes its place.
- **The client is not generated again.** It is still the one of the version compared from, so a call given a new field does not compile yet. The command says what to do next: `foundry client generate <api> --lang csharp --update`, which takes the version in force. When that is not the version aimed at, the fixes are of another version than the client.

## Explain what to do without generated .NET code

A repository that calls the API by hand, or that generated the client of another API only, holds nothing to migrate. The refusal names the API and the command that generates its code, then the folder looked in, as the command may have been run out of the root of the repository; last, what that command can no longer do. Exit code `1`, `outcome` `unavailable`, reason `ClientNotGenerated`.

```text
aucun code .NET généré par foundry pour acme-orders dans ce dépôt : générez d'abord le code avec foundry client generate acme-orders --lang csharp
Cherché dans src/Generated/AcmeOrders/, depuis le dossier où vous lancez la commande : lancez-la à la racine du dépôt.
La migration compare du code déjà généré à une version antérieure. Sans verrou (kiota-lock.json), foundry client generate part de la version en vigueur : du code généré maintenant n'a rien à migrer vers elle.
```

- **Code generated now is of the version in force.** Without a lock, `foundry client generate` asks for no version. Once the breaking version is in force, a repository that calls the API by hand gets a client already at it, and `foundry migrate` answers `ClientAlreadyAtVersion`: its calls written by hand are never analysed. No option generates an older version.
- **The lock decides.** The client of an API is in `src/Generated/<Name>/`, its `kiota-lock.json` beside it. A client written elsewhere, by Kiota alone, is not seen.
- **A client in another language** (the `language` of its lock: Python, Java) gets the same refusal, whose second line names its folder and says that only the .NET migration exists. The Python and the Java clients Foundry generates each have a folder of their own, `src/generated/<name>/` and `src/main/java/generated/<name>/`, which the command given leaves as it is; the Python one is named when the repository holds both. One found in the folder of the .NET client is not replaced by that command, which refuses it (`ClientOfAnotherLanguage`): it is moved away first. A lock found in one of these folders that is not that of this API, or cannot be read, is not named: the repository holds no code of this API.

## Give the command on the « Changements » page

Trigger: a person reads the comparison of two versions of an API that holds a breaking change. The panel « Migrer depuis votre poste » is under the table of the changes, one per comparison; the page alone writes it, from the answer it already reads.

| The comparison | The panel |
| --- | --- |
| merged, with a breaking change | `foundry migrate acme-orders --to 3.0.0` and its copy button, what the command does, its variant with `--apply` and its own copy button, the shape of the result and what it needs |
| only proposed, with a breaking change | no command, and why: `foundry migrate` refuses it (`MigrationOnlyProposed`) |
| without a breaking change, or that could not be classified | no panel |

The shape of the result is an example written in the page, named as such: nothing of the person's machine comes back to the portal.

The version is the one the comparison leads to. The panel names the version the client must have been generated at, as the portal compares no other pair, and says that without a lock `foundry client generate` starts from the version in force: the command serves code already generated.

## The repository is only read by the analysis

Only [`--apply`](#write-the-fixes-with---apply) writes in it, once the analysis is over.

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
| The repository is only read by the analysis | #590 AC-02 (same bytes, no file added) |
| Explain what to do without generated .NET code | #591 AC-01 (no generated code), AC-02 (another API alone) |
| Give the command on the « Changements » page | #591 AC-03 (the command to copy), AC-04 (what it does and needs) |
| Propose the fix of each call | #592 AC-01 (the diff of each call, nothing written), AC-03 (no published guide: no fix) |
| Write the fixes with `--apply` | #592 AC-02 (exactly the diffs shown), AC-03 (a call without fix untouched) |
| Give the command on the « Changements » page | #592 AC-04 (the variant with `--apply`, the shape of the result) |
