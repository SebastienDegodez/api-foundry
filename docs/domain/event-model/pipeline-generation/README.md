# Pipeline generation

A developer runs `foundry generate` in a pipeline, with no web page: the same use cases as the web page generate the examples of a contract, the checks of E1.10 run on what would leave, a coverage report per operation is printed, and the exit code says whether the artefacts Foundry produced are valid, never whether the implementation conforms (E1.6, E1.10, principle 7 of the PRD).

Contexts: [Test design](../design.md) (generation, unchanged), [Proposal and decision](../proposal.md) (coverage report, export of the checked files), [Contract governance](../contract.md) (the expected errors not declared). Entry point: `Foundry.Cli`. Tactical design: [proposal.md](../../../architecture/proposal.md) § Use cases. PRD: E1.6, E1.10, E5.4.

```mermaid
timeline
  title Pipeline generation
  section Command
    InspectContract : Query, the contract's operations
    GenerateExamples : Command, as from the web page
    CheckDelivery : Query of the open host service
    ReportOperationCoverage : Query, raises no event
    ReportValueNotes : Query, raises no event
    ExportDelivery : Query, refused while a check fails
    ListUndeclaredErrors : Query of Contract governance, the expected errors not declared
  section Event
    ProposalSubmitted : raised by GenerateExamples, as from the web page
  section Read Model
    OperationCoverageReport : per operation, the techniques of its examples
    ValueNotesReport : the values to complete or review
    DeliveryVerdict : deliverable, one verdict per check
    DeliveryExport : the checked files and their archive
    UndeclaredErrors : per operation, the expected error responses it does not declare
```

## Run a pipeline generation

Trigger: a pipeline step running `foundry generate --contract <source>`. The command reads the contract from its source (a file path, or `microcks:<API name>:<version>` for an API imported in Microcks, [Contracts imported in Microcks](../microcks-contracts/README.md)), then chains the use cases below in this order. The team space is the folder holding `.foundry/` (`--team-space`, the current directory by default): its seed, examples mode and dictionaries apply as on the web page.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `InspectContract` | `Contract: ContractDocument` ([contract inspection](../contract-inspection/README.md)) |
| Outcome | Read Model | `ContractOverview` | `ApiName: text`, `ApiVersion: text`, `Operations: list of OperationKey` |
| Then | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Techniques: list of Technique` (`--technique`, the standard ones when none) |
| State change | Domain Event | `ProposalSubmitted` | see [Submit a proposal](../proposal-review/README.md#submit-a-proposal) |
| Then | Query | `CheckDelivery` | see [Check a delivery](../delivery-preview/README.md#check-a-delivery) |
| Then | Query | `ReportOperationCoverage` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Operations: list of OperationKey` (the contract's, from `ContractOverview`) |
| Outcome | Read Model | `OperationCoverageReport` | `Operations: list of OperationCoverage (Operation: OperationKey, Techniques: list of TechniqueCode)`; `WithNominal: count`, `WithError: count`, `OperationCount: count` |
| Then | Query | `ReportValueNotes` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ValueNotesReport` | `Notes: list of (Item: ReviewItemKey, Path: text, Reason: text)` |
| Then | Query | `ExportDelivery` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `DeliveryExport` | `ArchiveName: ArchiveName`, `Files: list of ProposedFile (Path: text, Content: text)`, `Archive: bytes` (ZIP of the files, the paths of PRD §10) |
| Then | Query | `ListUndeclaredErrors` (`Foundry.Application.Shared.ContractAudits`) | `Content: text` (the contract's) |
| Outcome | Read Model | `UndeclaredErrors` | `list of UndeclaredError (Operation: text, Status: text)`, in operation order then status order |

Rules:

- The coverage of an operation lists, in item order and once each, the technique codes of the items that would leave (an item not rejected, E1.13): `nominal`, `declared-error`, `constraint-negative`, `boundary-values`, `equivalence-partitions`, `gherkin`. An operation of the contract with no such item has none. The report follows the order of the operations it is given.
- An operation is covered by a nominal when one of its techniques is `nominal`; by an error when one is `declared-error` or `constraint-negative` (the examples of the error responses the contract declares, E1.2, E1.17). The printed summary is « 6/6 opérations avec un nominal, 4/6 avec une erreur » (« 6/6 operations with a nominal, 4/6 with an error »).
- `ReportValueNotes` lists, in item order, the notes on the values of the items that would leave (a rejected item's notes no longer concern the delivery): a required value no rank resolves (`RequiredValueToComplete`), a required boolean or error code deduced from the contract alone (`DeducedValueToReview`, « valeur déduite du contrat, à relire »), an identifier numbered after its name (`GenericPlaceholder`), see [value resolution](../value-resolution/README.md). The CLI prints them after the checks, under « Valeurs à compléter ou à relire » (« Values to complete or review »), one line per note: « GET /customers/{customerId}/open-items nominal : response.body.openClaims[0].type (valeur obligatoire à compléter) »; no such section when there is none. A note never changes the exit code: the check `bodies-conform` flags the same bodies ([checks](../delivery-preview/README.md#the-checks)), so a proposal Microcks would refuse never leaves without saying what remains to complete.
- `ExportDelivery` reads the same `DeliveryCandidate` as the checks, through `IDeliverySources` and the static `DeliveryGate`: the files without the examples of rejected items. It runs the checks itself on that candidate and answers its files only when no check failed (P-I5); a flagged check does not block. Nothing is stored, no event is raised, no snapshot is frozen: the proposal stays unapproved.
- The CLI writes the exported files under `--output-directory` (the current directory by default), at their repository paths with `--out files` (the default; every path is checked to stay under the directory before the first file is written), or the archive `<file-name stem>-examples.zip` with `--out zip`. It writes nothing when a check failed. It opens no branch and no pull request and sends nothing to Microcks: what a pipeline writes reaches a repository or Microcks only through a later step a person controls (E1.5).
- The exit code reflects only the validity of the artefacts Foundry produced (E1.6): `0` when no check failed (flags included), `2` when a check failed, the failed check named on the error output (« Contrôle en échec : APIExamples valides contre v1alpha1 »). Foundry never calls the implementation and never reads a Microcks test result, so a non-conforming implementation never changes it (principle 7).
- Any other refusal stops the command before any check, with its own exit code: `64` for a usage error (unknown option, missing `--contract`, unknown `--out`, a source not supported such as `git:`, an address option (`--review-page-url`, `--microcks-url`, `--microcks-token-url`) that is not an absolute `http` or `https` address, checked before the contract is read), `1` when the generation cannot run (contract unreadable or not OpenAPI 3.x, team space without seed, Microcks unavailable, imported API not found, a file that cannot be read or written).
- The report reminds of each error response the contract is expected to declare and does not, as `audit.expected-errors v1` finds it ([Contract audit](../contract-audit/README.md#audit-the-contracts-of-a-team-space)), one line each after the coverage summary: « GET /customers/by-siren/{siren} : 404 attendue, non déclarée » (« 404 expected, not declared »). No example of it is generated (E1.2), and it never changes the exit code. A contract the audit cannot read lists none.
- Known limit: only the values of the contract's named examples of a path parameter are kept out of the generated dispatch keys. An operation dispatched by a query parameter can still reuse the contract's value, and when every value of an enum is already taken the colliding value is kept without a note.
- Every line is printed in the person's language (`--language fr|en`, else the `LANG` of the environment, else English, E1.21); codes, paths and operation keys are never translated.

Refusals (none raises an event): `ProposalNotFound` (P-I4) and `DeliveryBlocked` (P-I5) on `ReportOperationCoverage` and `ExportDelivery`; on the CLI, the exit codes above.

Observed: the exit code; the expected errors not declared, one line each; the coverage lines (« 6/6 opérations avec un nominal, 4/6 avec une erreur ») and one line per operation with its techniques; the verdict of each check and the failed check named; the values to complete or review; the files or the archive written, or none.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Run a pipeline generation | #31 AC-01 (E1.6), AC-02 (E1.6, E1.10), AC-03 (E1.6); #615 AC-01, AC-02 (the values to complete named, the bodies off their schema flagged, the files still written), AC-04 (E1.6, E1.10); the expected errors not declared, #616 AC-06 (E1.2, E1.9) |
