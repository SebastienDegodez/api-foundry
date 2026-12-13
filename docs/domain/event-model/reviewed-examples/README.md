# Reviewed and delivered examples

The page of an operation shows the examples of that operation a person of the team reviewed and a merged pull request delivered: each one nominal or an error (« erreur 422 »), with the technique that produced it, the provenance of its values (kinds of origin, never a value) and « relu par Inès Garnier le 2026-12-08 ». The examples the team's rule accepted are shown apart, « accepté par la règle automatique, non relu », without a reviewer. The card of each API in the catalogue counts its reviewed and delivered examples, dated by the merge of the last of them: « 12 exemples relus et livrés au 2026-12-08 ». An example of a pull request still open, or closed without a merge, is neither counted nor shown. No example is labelled « vérifié »: none was replayed against the mock yet (FR-102, FR-104, NFR-02).

Contexts: [Catalogue](../catalogue.md), which reads, through its port `IMergedExamplesGateway` whose adapter asks it, [Proposal and decision](../proposal.md)'s published query `IMergedExamples.Merged` (new) over the [delivered examples journal](../delivered-examples/README.md). PRD: FR-102, FR-104, NFR-02.

```mermaid
timeline
  title Reviewed and delivered examples
  section Command
    OpenPullRequest : writes, besides each example, the instant of its last acceptance and the status of its response
    ProjectApiExamples : right after ProjectCatalogue in the same pass, the examples delivered of each API
  section Query
    IMergedExamples.Merged : Proposal and decision, each example a merged pull request delivered, by its last merge
    ReadCatalogue : the card counts the reviewed examples, dated by the last merge
    ReadApiOperation : the page shows the reviewed examples, and apart those of the team's rule
  section Read Model
    ApiExamples : on each entry of the internal view, the examples delivered for its version in force
    CatalogueExamplesViewModel : the count and its date
    OperationExamplesViewModel : the reviewed examples, then those of the team's rule
```

## Keep the instant of the review and the status of each example

Context: Proposal and decision. Trigger: Foundry opened and pinned the pull request of a proposal, as in the [delivered examples journal](../delivered-examples/README.md).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `OpenPullRequest` | unchanged |
| Reads | Gateway | `IDecisionJournalGateway` | the last acceptance of each item by a person, now with its instant (`DecisionStamp.DecidedAt`): `ItemReviewers` answers an `ExampleAcceptance` (new: `Reviewer`, `At: date?`), the team's rule undated |
| Reads | Port | `IExampleStatuses.Of` (new) | the files of the delivery → `ExampleStatuses` (new): the status of the response of each example its APIExamples files give (`operations.<operation>.<example>.response.status`) |
| State change | Domain Event | `ExamplePullRequestOpened` | `ExampleReview` (`ExampleProduction` with `ExampleDesign` (new: technique, `Status: text?`), `ExampleAcceptance`) |
| Writes | Gateway | `IDeliveredExamplesJournalGateway.Record` | the opening line, with `reviewedAt` and `status` when known |

Rules:

- **The instant of the review** is the instant of the last acceptance of the item by a person, the one whose reviewer the line already names. The team's rule has none.
- **The status of the response** is the one the delivered APIExamples file declares for the example; the first file that gives one decides. A file that cannot be read, an example without a status, gives none.
- **A line written before** holds neither: it reads « relu par X », undated, and its kind follows its technique.

## List the merged examples

Context: Proposal and decision (published to the Catalogue). Trigger: the pass of the catalogue, once. Writes nothing.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `IMergedExamples.Merged` (new) | none |
| Reads | Gateway | `IDeliveredExamplesJournalGateway.TeamSpaces`, `.Journal` | the journal of every team space |
| State change | Value | `ExampleDeliveries.Merged`, `MergedExample.LastOfEach` (new) | each opening whose pull request merged, with the instant of its merge; per example (API version, operation, name), its last merged delivery, whatever the team space |
| Outcome | Read Model | `MergedExampleViewModel` (new) | `Api: ApiIdentity`, `Operation`, `Example`, `Technique`, `Status: text?`, `Origins: list of text`, `ReviewedBy: text?`, `ReviewedAt: date?`, `MergedAt: date` |

Rules:

- **Livré means merged.** A pull request still open, or closed without a merge, delivers nothing.
- **Names, codes and dates only**, never a value of an example (NFR-02). The reviewer and the instant of the review are none for an example the team's rule accepted.

## Keep the delivered examples of each API

Context: Catalogue. Trigger: the pass of the catalogue, right after `ProjectCatalogue`, under the same lock.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiExamples` (new) | none |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` the pass just wrote; none before the first pass |
| Reads | Gateway | `IMergedExamplesGateway.Merged` (new; its adapter asks `IMergedExamples.Merged`) | `MergedApiExample` (new), one per example delivered |
| State change | Read Model | `InternalCatalogue` | each entry keeps, in `ApiFindings`'s `ApiEvidence` (new, beside its traffic divergences), `ApiExamples` (new, first-class collection of `DeliveredApiExample`: `ExampleOfOperation` (operation, name), `ExampleTrace` (`ExampleMaking`: `ExampleAnswer` (technique, status), origins; `ExampleEndorsement`: `ExampleReviewer?` (name, instant), delivered at)) |
| Writes | Gateway | `ICatalogueStoreGateway.Write` | `.catalogue/internal.json`, `examples` per API, absent when it has none |

Rules:

- **The version in force.** An entry keeps the examples delivered for its name and version only.
- **Before the first pass**, nothing is written. A journal that cannot be read leaves no example until the next pass.

## Read the examples on the card and on the page

Context: Catalogue. Trigger: `ReadCatalogue` and `ReadApiOperation`, unchanged.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Outcome | Read Model | `CatalogueExamplesViewModel` (new), on each `CatalogueApiViewModel` | `Reviewed: int`, `DeliveredAt: date?` |
| Outcome | Read Model | `OperationExamplesViewModel` (new), on `OperationPageViewModel` | `Reviewed`, `Automatic`: lists of `OperationExampleViewModel` (`Example`, `Kind: nominal \| error`, `Status: text?`, `Technique`, `Origins`, `ReviewedBy: text?`, `ReviewedAt: date?`, `DeliveredAt: date`) |

Rules:

- **Reviewed by a person only.** The card counts the examples a person reviewed, never those the team's rule accepted; its date is the merge of the last of them, none when it counts none (« aucun exemple relu et livré »).
- **Kind.** An example is an error when its status is 4xx or 5xx, else, without a status, when its technique designs an error response (`declared-error`, `constraint-negative`); nominal otherwise.
- **Apart.** The page lists the reviewed examples, then, apart, those the team's rule accepted, « accepté par la règle automatique, non relu », without a reviewer.
- **Never « vérifié ».** A reviewed example reads « relu et livré »: no example was replayed against the mock yet.

Observed: `examples` (`reviewed`, `deliveredAt`) on each API of `GET /api/portal/catalogue`; `examples` (`reviewed`, `automatic`, each with `example`, `kind`, `status`, `technique`, `origins`, `reviewedBy`, `reviewedAt`, `deliveredAt`) on the operation of `GET /api/portal/apis/{name}/operations/{operation}`. The card shows « 12 exemples relus et livrés au 2026-12-08 »; the page of refunds.create shows « remboursement-total · nominal · technique : Nominal · provenance : dictionnaire · relu et livré · relu par Inès Garnier le 2026-12-08 », « montant-superieur-au-paiement · erreur 422 · … », then under « Acceptés par la règle automatique » « remboursement-partiel · … · accepté par la règle automatique, non relu · livré le 2026-12-10 ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Keep the instant of the review and the status of each example | #537 AC-01 (« relu par … le … »), AC-03 (nominal or error 422) |
| List the merged examples | #537 AC-01 (dated by the last merge), AC-02 (the team's rule apart), AC-05 (an open or closed pull request delivers nothing) |
| Keep the delivered examples of each API | #537 AC-01, AC-02, AC-05 |
| Read the examples on the card and on the page | #537 AC-01 (the count dated), AC-02 (never counted), AC-03 (nominal and error, technique, provenance, reviewer; the team's rule apart), AC-04 (« relu et livré », never « vérifié »), AC-05 |
