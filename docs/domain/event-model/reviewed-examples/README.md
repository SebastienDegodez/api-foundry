# Reviewed and delivered examples

The page of an operation shows the examples of that operation a person of the team reviewed and a merged pull request delivered: each one nominal or an error (« erreur 422 »), with the technique that produced it, the provenance of its values (kinds of origin, never a value) and « relu par Inès Garnier le 2026-12-08 ». The examples the team's rule accepted are shown apart, « accepté par la règle automatique, non relu », without a reviewer. The card of each API in the catalogue counts its reviewed and delivered examples, dated by the merge of the last of them: « 12 exemples relus et livrés au 2026-12-08 ». An example of a pull request still open, or closed without a merge, is neither counted nor shown. A reviewed example whose last test in Microcks passed is « vérifié »: the page shows « ✓ Rejoué dans Microcks » and « Rejoué dans Microcks le 2026-12-08 », the card counts it, dated by the most recent of those tests, « 3 exemples vérifiés dans Microcks au 2026-12-08 ». A reviewed example never replayed stays « relu et livré », one whose last test failed reads « relu et livré · dernier test échoué le 2026-12-08 »; an example the team's rule accepted is never « vérifié » (FR-102, FR-104, NFR-02).

Contexts: [Catalogue](../catalogue.md), which reads, through its port `IMergedExamplesGateway` whose adapter asks it, [Proposal and decision](../proposal.md)'s published query `IMergedExamples.Merged` over the [delivered examples journal](../delivered-examples/README.md) and the last reading of Microcks of each team space. PRD: FR-102, FR-104, NFR-02.

```mermaid
timeline
  title Reviewed and delivered examples
  section Command
    OpenPullRequest : writes, besides each example, the instant of its last acceptance and the status of its response
    ReadMicrocksExamples : first in the pass, the last test of each example of the journals
    ProjectApiExamples : right after ProjectCatalogue in the same pass, the examples delivered of each API, each with its last test
  section Query
    IMergedExamples.Merged : Proposal and decision, each example a merged pull request delivered, by its last merge, with its last test
    ReadCatalogue : the catalogue counts the verified examples, dated by their last test, else the reviewed examples, dated by the last merge
    ReadApiOperation : the page shows the reviewed examples, verified or not, and apart those of the team's rule
  section Read Model
    ApiExamples : on each entry of the internal view, the examples delivered for its version in force, verified or not
    CatalogueExamplesViewModel : the counts and their dates
    OperationExamplesViewModel : the reviewed examples, then those of the team's rule, each with its last test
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
| Outcome | Read Model | `MergedExampleFact` (new) | `Api: ApiIdentity`, `Operation`, `Example`, `Technique`, `Status: text?`, `Origins: list of text`, `ReviewedBy: text?`, `ReviewedAt: date?`, `MergedAt: date` |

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

## Read the examples in the catalogue and on the page

Context: Catalogue. Trigger: `ReadCatalogue` and `ReadApiOperation`, unchanged.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Outcome | Read Model | `CatalogueExamplesViewModel` (new), on each `CatalogueApiViewModel` | `Reviewed: int`, `DeliveredAt: date?` |
| Outcome | Read Model | `OperationExamplesViewModel` (new), on `OperationPageViewModel` | `Reviewed`, `Automatic`: lists of `OperationExampleViewModel` (`Example`, `Kind: nominal \| error`, `Status: text?`, `Technique`, `Origins`, `ReviewedBy: text?`, `ReviewedAt: date?`, `DeliveredAt: date`) |

Rules:

- **Reviewed by a person only.** The catalogue counts for each API the examples a person reviewed, never those the team's rule accepted; its date is the merge of the last of them, none when it counts none (« aucun exemple relu et livré »).
- **Kind.** An example is an error when its status is 4xx or 5xx, else, without a status, when its technique designs an error response (`declared-error`, `constraint-negative`); nominal otherwise.
- **Apart.** The page lists the reviewed examples, then, apart, those the team's rule accepted, « accepté par la règle automatique, non relu », without a reviewer.
- **Relu et livré.** A reviewed example that is not verified reads « relu et livré » ([Read the verified examples in the catalogue and on the page](#read-the-verified-examples-in-the-catalogue-and-on-the-page)).

Observed: `examples` (`reviewed`, `deliveredAt`) on each API of `GET /api/portal/catalogue`; `examples` (`reviewed`, `automatic`, each with `example`, `kind`, `status`, `technique`, `origins`, `reviewedBy`, `reviewedAt`, `deliveredAt`) on the operation of `GET /api/portal/apis/{name}/operations/{operation}`. « Qualité » shows « 12 relus » and the Markdown of the API « 12 exemples relus et livrés au 2026-12-08 »; the page of refunds.create shows « remboursement-total · nominal · technique : Nominal · provenance : dictionnaire · relu et livré · relu par Inès Garnier le 2026-12-08 », « montant-superieur-au-paiement · erreur 422 · … », then under « Acceptés par la règle automatique » « remboursement-partiel · … · accepté par la règle automatique, non relu · livré le 2026-12-10 ».

## Give each merged example its last test

Context: Proposal and decision (published to the Catalogue). Trigger: `IMergedExamples.Merged`, at the pass of the catalogue, once. Writes nothing; never reads Microcks.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `IMergedExamples.Merged` | none |
| Reads | Gateway | `IDeliveredExamplesJournalGateway.TeamSpaces`, `.Journal` | the journal of every team space |
| Reads | Gateway | `IKeptMicrocksReadingsGateway.Read` | the last reading of Microcks of the team space whose merged delivery wins ([Delivered examples journal](../delivered-examples/README.md)) |
| State change | Value | `MicrocksReading.StateOf` | the `ExampleInMicrocks` of the example, joined by `ExampleSubject` (API and version, operation, name) |
| Outcome | Read Model | `MergedExampleFact` | as before, with `LastTest: LastTestFact?` (new: `Outcome: passed \| failed`, `At: date`) |

Rules:

- **The key is the API, its version, the operation and the name of the example.** An example renamed between two deliveries is a new example, never replayed until a test replays it under its new name.
- **No last test** when the team space has no reading, when Microcks does not hold the example, when it never replayed it, or when Microcks holds a later version of the API that does not hold it yet.

## Keep the last test of each delivered example

Context: Catalogue. Trigger: the pass of the catalogue, `ReadMicrocksExamples` first, then `ProjectCatalogue`, `ProjectApiExamples`, `ProjectApiOperations`, under the same lock, so that the examples read the reading of the same pass.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectApiExamples` | none |
| Reads | Gateway | `IMergedExamplesGateway.Merged` | `MergedApiExample`, now with its last test |
| State change | Read Model | `InternalCatalogue` | each `DeliveredApiExample` keeps on its `ExampleTrace` `ExampleReplay?` (new: `TestOutcome`, at) |
| Writes | Gateway | `ICatalogueStoreGateway.Write` | `.catalogue/internal.json`, `examples[].lastTest` (`outcome`, `at`), absent when none |

Rules:

- **Microcks out of reach.** The reading of the pass fails alone; the last reading stays, with its date, and the examples keep their last test.

## Read the verified examples in the catalogue and on the page

Context: Catalogue. Trigger: `ReadCatalogue` and `ReadApiOperation`, unchanged.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| State change | Value | `DeliveredApiExample.Verified`, `ApiExamples.VerifiedCount`, `.LastVerifiedAt` | the rule below |
| Outcome | Read Model | `CatalogueExamplesViewModel` | `Reviewed: int`, `DeliveredAt: date?`, `Verified: int` (new), `VerifiedAt: date?` (new) |
| Outcome | Read Model | `OperationExamplesViewModel` | `Reviewed`, `Automatic`, `AllVerified: bool` (new); each `OperationExampleViewModel` gains `Verified: bool` and `LastTest: ExampleLastTestViewModel?` (new: `Outcome: passed \| failed`, `At: date`) |

Rules:

- **Verified means reviewed and replayed.** An example is verified when a person reviewed it and its last test in Microcks passed; the last test decides, a pass followed by a failure does not verify. An example the team's rule accepted is never verified, whatever its tests.
- **The count of the API.** The catalogue counts the verified examples of the API, dated by the most recent of their last tests: « 48 exemples vérifiés dans Microcks au 2026-12-08 », « 12 messages exemples vérifiés au 2026-12-08 » for an Events API, as its Markdown writes them; « Qualité » keeps the count alone, « 48 vérifiés ». With none verified, it keeps the count of the reviewed examples, « 12 exemples relus et livrés au 2026-12-08 », or « aucun exemple relu et livré ».
- **The page.** A verified example carries « ✓ Rejoué dans Microcks », « Rejoué dans Microcks le 2026-12-08 » (the day its last test was launched) and « vérifié », with its technique, its provenance and « relu par … le … ». A reviewed example whose last test failed reads « relu et livré · dernier test échoué le 2026-12-08 »; one never replayed, « relu et livré ». An example of the team's rule whose last test passed reads « accepté par la règle automatique, non relu · rejoué dans Microcks ».
- **The title of the examples.** When every reviewed example of the operation is verified, the card of the examples is titled « Exemples vérifiés », « 2 exemples · chacun rejoué dans Microcks »; otherwise « Exemples relus et livrés », « 1 sur 2 vérifiés dans Microcks » when some are. The examples of the team's rule stay apart and never count.

Observed: `examples` (`reviewed`, `deliveredAt`, `verified`, `verifiedAt`) on each API of `GET /api/portal/catalogue`; on the operation of `GET /api/portal/apis/{name}/operations/{operation}`, `examples.allVerified` and, on each example, `verified` and `lastTest` (`outcome`, `at`). The page of refunds.create shows « refund-25-eur · ✓ Rejoué dans Microcks · Rejoué dans Microcks le 2026-12-08 · vérifié · technique : Nominal · provenance : dictionnaire · relu par Inès le 2026-12-02 ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Keep the instant of the review and the status of each example | #537 AC-01 (« relu par … le … »), AC-03 (nominal or error 422) |
| List the merged examples | #537 AC-01 (dated by the last merge), AC-02 (the team's rule apart), AC-05 (an open or closed pull request delivers nothing) |
| Keep the delivered examples of each API | #537 AC-01, AC-02, AC-05 |
| Read the examples in the catalogue and on the page | #537 AC-01 (the count dated), AC-02 (never counted), AC-03 (nominal and error, technique, provenance, reviewer; the team's rule apart), AC-04 (« relu et livré », never « vérifié »), AC-05 |
| Give each merged example its last test | #543 AC-01, AC-03 (never replayed), AC-04 (the last test decides) |
| Keep the last test of each delivered example | #543 AC-01, AC-02, AC-04 |
| Read the verified examples in the catalogue and on the page | #543 AC-01 (« Rejoué dans Microcks », dated, « vérifié »), AC-02 (the count of the API, dated), AC-03 (« relu et livré », not counted), AC-04 (« relu et livré · dernier test échoué le … »), AC-05 (the team's rule, never verified), AC-maquette-1 (« N exemples vérifiés dans Microcks », « N messages exemples vérifiés »), AC-maquette-2 (« Exemples vérifiés », « ✓ Rejoué dans Microcks ») |
