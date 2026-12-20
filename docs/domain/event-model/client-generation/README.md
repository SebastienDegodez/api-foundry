# Typed client generation

A person who calls an API of the catalogue has Kiota, the open-source generator Foundry adopts, write the typed client of all its operations in their own repository, with one command of the `foundry` command line: no package of the API is published, the code generated is reviewed in a pull request of that repository. Foundry runs the Kiota command line it pins and reimplements nothing. The « SDK » panel of the page of an API gives the command to copy and the Kiota packages to add.

Contexts: Catalogue (the contract in force it serves, aimed at the mock), ClientGeneration (the language, the name of the client, the pinned generator), entry points (the `foundry` command line, the HTTP API, the « SDK » panel). PRD: FR-401 (generation from the verified contract, one command), FR-410 (.NET first, Native AOT required for the .NET client), FR-411 (the portal gives the generation command per language).

```mermaid
timeline
  title Typed client generation
  section Command line
    foundry client generate acme-payments --lang csharp : the language, the name, the pinned Kiota, the contract served
    kiota generate : src/Generated/AcmePayments/ and kiota-lock.json
  section Portal
    SDK panel : one card per language, the command, the packages, where the client comes from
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

## Show the SDK panel

Context: entry point (the page of an API). Trigger: a person opens the tab « SDK » of the page of an API.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadClientGenerator` (`GET /api/portal/client-generator`) | — |
| Reads | Query | `ReadApiPage` | the version and the mock of the API |
| Outcome | Display | the « SDK » panel | one card per language (.NET « ready »), the command, the packages, a call of the client, « Where this client comes from », « Checked before release » |

Rules:

- **No package of the API.** The command is `foundry client generate <api> --lang csharp`, copied as it is; never a `dotnet add package` of the API.
- **Each zone on its own.** The generator and the page of the API are read apart: one failing leaves the other.
- **Its tab.** The panel is the tab « SDK » of the page of an API, after « Exemples », as the mock-up places it.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Read the contract of a client | #565 AC-01 (an API not in the catalogue refused as one that does not exist), Q2 (aimed at the mock), Q3 (a contract only proposed refused), Q6 |
| Plan and generate the client | #565 AC-01, AC-02 (Native AOT without warning), AC-03 (the mock answers without an address), AC-04 (no Kiota at the pinned version, nothing written), Q1, Q4, Q5 |
| Show the SDK panel | #565 AC-05 |
