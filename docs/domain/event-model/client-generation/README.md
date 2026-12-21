# Typed client generation

A person who calls an API of the catalogue has Kiota, the open-source generator Foundry adopts, write the typed client of all its operations in their own repository, with one command of the `foundry` command line: no package of the API is published, the code generated is reviewed in a pull request of that repository. Foundry runs the Kiota command line it pins and reimplements nothing. The « SDK » panel of the page of an API gives the command to copy and the Kiota packages to add, and says where the code comes from: the contract with its dated audit and divergences, Kiota with the date of its last proof on the reference contract, and how many verified examples of the API were replayed against the mock. Foundry adopts a version of Kiota only once the CI proved it.

Contexts: Catalogue (the contract in force it serves, aimed at the mock), ClientGeneration (the language, the name of the client, the pinned generator), entry points (the `foundry` command line, the HTTP API, the « SDK » panel). PRD: FR-401 (generation from the verified contract, one command), FR-404 (the proof of the generator), FR-102 (the dated audit and divergences), FR-410 (.NET first, Native AOT required for the .NET client), FR-411 (the portal gives the generation command per language).

```mermaid
timeline
  title Typed client generation
  section Command line
    foundry client generate acme-payments --lang csharp : the language, the name, the pinned Kiota, the contract served
    kiota generate : src/Generated/AcmePayments/ and kiota-lock.json
  section CI of API Foundry
    Kiota proof : order-api-1.3, its 12 verified examples, Native AOT, the mock : record on the branch memory
  section Portal
    SDK panel : one card per language, the command, the packages, where the client comes from, the proof, the verified examples
  section SDK repository
    Initialise : the owner team, the pinned Kiota in the image, the .NET model, its CI, its manifest : one pull request from foundry/init-sdk-dotnet
    Merged : the repository is the team's, autonomous on the contract it was initialised on
```

## Read the contract of a client

Context: Catalogue. Trigger: the command line asks the instance for the contract of the API to generate (`GET /api/portal/apis/{name}/client-contract`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadClientContract` | the name of the API |
| Reads | Port | `IKeptCatalogueGateway`, `IApiContractTextsGateway` | the entry the last pass kept, the text Microcks holds of its version in force |
| Outcome | Read Model | `ClientContractViewModel` | `name`, `version`, `content`: the contract whose only server is the mock of the API |

Rules:

- **The contract in force, as the catalogue serves it.** An API the catalogue does not hold is refused as an API that does not exist (`ApiNotInCatalogue`, 404): the catalogue has no audience yet, so « not visible » is « not in the catalogue ».
- **Never a contract only proposed.** An entry of the catalogue that is a proposal is refused (`ContractOnlyProposed`, 409).
- **Aimed at the mock.** Every `servers` of the contract (root, paths, operations) is replaced by one: the mock of the API on the Microcks of the instance. The generated client calls the mock unless the person sets another `BaseUrl`.
- **Unavailable.** Without a Microcks address the refusal is `MockAddressUnknown`; without the text of the contract, `CatalogueContractUnavailable` (503).

Observed: `GET /api/portal/apis/acme-payments/client-contract` answers `acme-payments`, `2.3.0` and the contract whose `servers` is `https://microcks.acme.internal/rest/acme-payments/2.3.0`.

## Plan and generate the client

Context: ClientGeneration, entry point (the command line). Trigger: `foundry client generate <api> --lang <language>` in a repository.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PlanApiClient` | the name of the API, the language typed |
| Reads | Port | `IPinnedClientGenerator`, `IInstalledClientGeneratorGateway`, `IClientContractsGateway` | the pinned Kiota, the version of the `kiota` of the PATH, the contract served |
| Outcome | Read Model | `ApiClientPlanViewModel` | the contract, the language, the class `AcmePaymentsClient`, the namespace `AcmePayments`, the folder `src/Generated/AcmePayments`, the version of Kiota |
| Then | Adapter | `kiota generate` | the client in the folder and `kiota-lock.json` |

Rules:

- **One language delivered: C#.** Any other is refused before anything is read: « language not available yet: python; only csharp is delivered » (« langage pas encore disponible : python ; seul csharp est livré »), exit code 64.
- **The name of the client.** Each run of letters and digits of the name of the API starts with a capital, the rest is dropped, « Api » before a leading digit: `acme-payments` gives the namespace `AcmePayments` and the class `AcmePaymentsClient`. A name without a letter or digit is refused (`ClientNameUnderivable`).
- **The pinned Kiota, else nothing is written.** The version is the one of `.config/dotnet-tools.json`. Without `kiota` in the PATH, or at another version, the command refuses before reading the contract and gives the install command.
- **The contract passed as a file.** Downloaded with the identity of the person, written to a temporary folder outside the repository, removed after the run; Kiota writes the client and its lock in the repository, and the command line never changes the code produced.
- **The packages of the client.** The ones `kiota info -l csharp` lists at the pinned version, kept in `Resources/kiota/csharp.json` of Infrastructure; an integration test compares them with the live answer.

Observed: in a repository, `foundry client generate acme-payments --lang csharp` writes `src/Generated/AcmePayments/` with `kiota-lock.json` and prints « Kiota … wrote the client of acme-payments 2.3.0 in src/Generated/AcmePayments/ (AcmePaymentsClient). ». A project referencing it and the Kiota packages publishes in Native AOT with `TreatWarningsAsErrors` and `IlcTreatWarningsAsErrors` and, without an address, its call of `refunds.create` with the nominal example receives `201 rf_7Hk2Qa ACCEPTED` from the mock.

## Prove the pinned Kiota on the reference contract

Context: ClientGeneration, CI of API Foundry (job « Kiota proof »). Trigger: a pull request that changes the version pinned, the generation of clients, the reference contract or the proof; every push on main.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | CI job | `kiota-proof` | `tests/Foundry.IntegrationTest/ClientGeneration/KiotaProofTests.cs` (trait `Category=KiotaProof`) |
| Reads | Data | order-api-1.3 and its verified examples | `tests/Resources/reference/order-api-1.3`, `tests/Resources/reference/kiota-proof` (examples and their `JSON_BODY` dispatcher) |
| Outcome | Verdict | one line per example not answered as it says | the contract, the operation, the example, the answer expected and received |
| Then | Record | `kiota-proof/proof.json` on the branch `memory` (main only) | `generator`, `version`, `provedAt`, `contract`, `examples` |

Rules:

- **One reference contract.** order-api-1.3 alone, with its 12 verified examples (six answered 201, six refused 400); its variants for compatibility, correction and Microcks are not part of it. Each request is one a typed client can send.
- **The options of the command.** The pinned Kiota generates the complete client as `foundry client generate` does: the contract aimed at its mock, the name derived from the contract. The project that references it publishes in Native AOT with every trimming and AOT warning an error.
- **Each answer as the example says.** Each example is sent by the generated client; the status and the body read back must be those of the example, every 400 arriving in the exception Kiota generated for that status. A Microcks of its own serves the mock: the shared one holds other examples of Order API 1.3.
- **A failure blocks the adoption.** The job is in the `needs` of « CI ok »: a version of Kiota whose proof fails cannot be merged, the failure naming `order-api-1.3 · POST /orders · <example>`. Its record is not written, so the image keeps the proof of the version before.
- **The record of the proof.** On main, after each success, the job writes the record and keeps it on the branch `memory`; the release puts it in `src/Foundry.Infrastructure/Resources/kiota/proof/` before building the image, which embeds it. A build without it carries no proof.

Observed: the 12 examples answered as they say; `email-mal-forme` received in the exception `Problem`; with the answer of `email-mal-forme` changed to « Invalid order », the verdict is « order-api-1.3 · POST /orders · email-mal-forme: expected 400 … ».

## Show the SDK panel

Context: entry point (the page of an API). Trigger: a person opens the tab « SDK » of the page of an API.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadClientGenerator` (`GET /api/portal/client-generator`) | the version pinned, the packages, `proof` (`provedAt`, `contract`, `examples`, `stale`) |
| Reads | Query | `ReadApiPage`, `ReadCatalogue` | the version and the mock of the API; its dated audit, divergences and verified examples |
| Outcome | Display | the « SDK » panel | one card per language (.NET « ready »), the command, the packages, a call of the client, « Where this client comes from », « Checked before release » |

Rules:

- **No package of the API.** The command is `foundry client generate <api> --lang csharp`, copied as it is; never a `dotnet add package` of the API.
- **Each zone on its own.** The generator and the page of the API are read apart: one failing leaves the other.
- **Its tab.** The panel is the tab « SDK » of the page of an API, after « Exemples », as the mock-up places it.
- **Where the code comes from.** The contract and its version in force, the dated summary of its audit and its contract / traffic divergences as the catalogue card writes them, never their detail; Kiota and its version pinned, « éprouvé le 2026-12-08 sur order-api-1.3 (12 exemples vérifiés) », « · ancienne » beyond the staleness threshold of the portal (`foundry.catalogue.stale-after`, seven days by default), or « pas encore éprouvé » when the record proves another version or there is none.
- **Verified examples.** « Vérifié » counts the verified examples of the API (reviewed, their last test in Microcks passed): « 7 exemples vérifiés rejoués contre le mock »; with none, « 0 exemple vérifié rejoué contre le mock » flagged « non vérifié », never hidden.

## Give an SDK repository

Context: ClientGeneration, entry points (the Administration screen, the HTTP API). Trigger: the administrator, who created the repository on the forge and installed the Foundry GitHub App on it, gives it to Foundry for an API and a language.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GiveSdkRepository` (`PUT /api/admin/sdk-repositories/{name}/{language}`) | the API, the language (`csharp`), the forge (GitHub by default), the repository `owner/name` |
| Reads | Query | the installation of the App on the repository, the top level of its default branch | the rights the App holds in writing, the names at the root |
| Outcome | Event | an SDK repository recorded | the API, the language, the forge, the repository |
| Reads | Query | `ListSdkRepositories` (`GET /api/admin/sdk-repositories`), `ReadApiSdkRepositories` (`GET /api/portal/apis/{name}/sdk-repositories`) | each repository with its state « to initialise » |

Rules:

- **Foundry never creates a repository.** It only reads the installation of its App and the root of the repository the administrator created.
- **Administrator only.** The use case checks the right; a person who is not an administrator is refused and the zone « SDK repositories » of the Administration screen is not shown to them.
- **The rights initialisation needs.** `contents`, `pull_requests` and `workflows` in writing; every missing right is named (« Droit manquant pour l'application Foundry : workflows: write ») and nothing is recorded. The App not installed, or the repository not found, is refused naming the repository.
- **A repository empty of code.** Only README, LICENSE (any extension) and `.gitignore` are accepted at the root; any other file or folder is refused, listing the names in excess.
- **One repository, one API and one language.** A repository already given to another API or language is refused naming its holder; an API and language that already have another repository keep it; giving the same repository again changes nothing.
- **Forges.** The port is forge-neutral and routed by forge; GitHub alone answers today, another forge is refused as not served.
- **The « SDK » tab.** The page of an API lists its SDK repositories, « .NET · to initialise » with the repository, readable by anyone who reads the page; an API private to another team (A5.2) shows none, as one that does not exist.

## Initialise an SDK repository

Context: ClientGeneration, Catalogue (the owner team of the API and its contract in force, through its published `IOwnedContracts`), entry points (the « SDK » tab, the HTTP API). Trigger: a member of the team that owns the API clicks « Initialiser le dépôt » on a repository « to initialise ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `InitialiseSdkRepository` (`POST /api/portal/apis/{name}/sdk-repositories/{language}/initialisation`) | its id, the API, the language (`csharp`) |
| Reads | Query | the owner team of the API, the repository given for the API and the language, its state on the forge (the manifest `.foundry/manifest.json` of its default branch, the pull request open from `foundry/init-sdk-dotnet`), the Kiota installed, the contract in force | the team, the repository, its state, the version of Kiota, the contract aimed at the mock |
| Outcome | Event | an initialisation pull request opened | the repository, the branch `foundry/init-sdk-dotnet`, the title « Initialiser le SDK .NET d'acme-payments 2.3.0 », the files: the code Kiota wrote in `src/AcmePayments.Client/Generated/` with its `kiota-lock.json`, the files created once (`Custom/`, the project, its tests, `contract/acme-payments.yaml`, `.github/workflows/ci.yml`, `global.json`, `.config/dotnet-tools.json`, README, CHANGELOG) and the manifest |
| Reads | Query | `ReadApiSdkRepositories` (`GET /api/portal/apis/{name}/sdk-repositories`) | each repository with its state and its address on the forge: « to initialise » (initialisable by the owner team), « initialising » with the link to the pull request, « autonomous » with the contract it was initialised on, « unknown » when the forge does not answer |

Rules:

- **The owner team alone.** Only a member of the team that owns the API is offered the button; anyone else calling the route is refused (`SdkInitialisationReservedToOwnerTeam`, 403) and no pull request is opened. An API whose owner is unknown is initialised by nobody.
- **Foundry runs Kiota itself.** The image carries the official self-contained binary of the Kiota Foundry pins, without a .NET runtime; Kiota absent or at another version refuses the initialisation (`ClientGeneratorMissing`, 503) and nothing is written; Kiota failing refuses it (`ClientGenerationFailed`, 422). The image checks the SHA-256 of the binary against `.config/kiota-binaries.sha256` before unpacking it, and a CI check fails when the pinned version changes without its fingerprints. In the read-only image, Kiota writes only to `/tmp` and does not look for updates (`KIOTA_OFFLINE_ENABLED`).
- **The contract in the model.** The title, the version, the operations and the example names of the contract are escaped for each file they land in (XML, C# literal, comment); the contract file is named from the API in lowercase letters, digits and dashes.
- **The contract in force.** A contract only proposed is refused (`SdkContractNotInForce`, 409); a catalogue that cannot be read refuses the initialisation (`SdkContractUnreadable`, 503).
- **One pull request, never a push to the default branch.** Every file lands in one commit on `foundry/init-sdk-dotnet`, titled as the pull request; a repository without a commit first gets a README of one line. A second click while the pull request is open opens none: the tab shows its link. Two clicks at once: the second finds the branch created, reads the pull request again and writes nothing when one is open. A branch left from a pull request closed without a merge is moved onto the new commit, only when no pull request is open from it.
- **Generated and created once.** The manifest names `src/AcmePayments.Client/Generated/` « generated »: only a regeneration by Foundry rewrites it. Every other file is « created once »: it is the team's after the merge.
- **The CI of the repository is its own.** It publishes the client in Native AOT, then runs its tests against a Microcks that Testcontainers starts with `contract/acme-payments.yaml`, never the Microcks of the instance, with no token; it publishes no package. The model pins .NET (`global.json`) and Kiota (`.config/dotnet-tools.json`) at Foundry's versions of the day.
- **Autonomous once merged.** The manifest on the default branch holds the contract; the tab shows « .NET · autonome · contrat 2.3.0 » and no longer offers the button; a new initialisation is refused (`SdkRepositoryAlreadyInitialised`, 409).
- **The link is always there.** The tab links each repository on its forge in a new window, announced as such; a forge that does not answer, or an App not installed, shows the repository « état inconnu » with its link, the other repositories unaffected, and refuses the initialisation (`SdkRepositoryStateUnknown`, 503). After a refusal the tab reads the repositories again.
- **A repository given first.** An API without a repository in the language is refused naming it (`SdkRepositoryNotGiven`, 404).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Read the contract of a client | #565 AC-01 (an API not in the catalogue refused as one that does not exist), Q2 (aimed at the mock), Q3 (a contract only proposed refused), Q6 |
| Plan and generate the client | #565 AC-01, AC-02 (Native AOT without warning), AC-03 (the mock answers without an address), AC-04 (no Kiota at the pinned version, nothing written), Q1, Q4, Q5 |
| Prove the pinned Kiota on the reference contract | #566 AC-01 (12 verified examples answered on the mock), AC-02 (a changed answer fails naming the example; no record), Q1, Q3 |
| Show the SDK panel | #565 AC-05; #566 AC-01, AC-02 (the proof of the version pinned only), AC-03 (audit, divergences, proof, dated), AC-04, AC-05 (verified examples, « non vérifié »), Q2 |
| Give an SDK repository | #789 AC-01 (recorded, « .NET · à initialiser » in the « SDK » tab, no repository created), AC-02 (a missing right named, nothing recorded), AC-03 (one repository serves one API and one language), AC-04 (not offered to a person who is not an administrator), Q1 (README, LICENSE and .gitignore alone, the names in excess listed) |
| Initialise an SDK repository | #790 AC-01 (one pull request, the code Kiota wrote, the files created once, the manifest, the link in the tab), AC-02 (the CI of the model: Native AOT, the tests on a Microcks started by Testcontainers), AC-03 (a second click opens none), AC-04 (autonomous once merged, on its contract), AC-05 (the owner team alone; 403 for anyone else), Q1 (Kiota in the image), Q2 (no Microcks of the instance, no token), Q3 (.NET and Kiota pinned at Foundry's versions), Q4 (`foundry/init-sdk-dotnet`) |
