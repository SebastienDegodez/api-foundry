# Tactical design — Delivery

Context: Delivery (`delivery`, Generic). Context map: [context-map.md](context-map.md). Event model: [docs/domain/event-model/delivery.md](../domain/event-model/delivery.md).

In this story Delivery packs the files of an approved proposal into a ZIP when a person downloads it. Nothing is recorded: the archive is derived from the approved snapshot each time, so the context holds **no aggregate and no repository**. A `Delivery` aggregate comes only with a channel whose state must be remembered (a pull request, idempotent per revision).

## Use case

| Use case | Kind | Package | Calls | PRD |
| --- | --- | --- | --- | --- |
| `DownloadExamplesArchive` | Query, Read Model `ExamplesArchive` | `application.delivery.query` | `FindApprovedSnapshot` of `application.proposal.api`, `ArchiveWriter` | E1.5 |

It returns `ArchiveUnavailable` when the proposal has no approved snapshot: before approval no archive exists (AC-02).

## Value objects

| Value object | Holds | Rule |
| --- | --- | --- |
| `ArchiveName` | `<file-name stem>-examples.zip`, from the snapshot's `ProposalSubject` | `api-pastry-2.0-examples.zip` for API Pastry 2.0 (story #23, example 1). |

## Read model

`ExamplesArchive`: the archive name, its entries (the proposed files' repository paths, in snapshot order: `examples/api-pastry-2.0.examples.yaml`) and the archive content. Entries keep the repository layout of PRD §10, so the ZIP and a later pull request hold the same paths.

## Gateway

| Gateway | Layer and package | Asks | Implementation |
| --- | --- | --- | --- |
| `ArchiveWriter` | Application, `application.delivery.port` | « Pack these files into one archive. » Returns its content | `infrastructure.archive`: ZIP with fixed entry timestamps and entries in the given order, so the same snapshot gives the same bytes (CONTRIBUTING.md § Domain changes). |

`FindApprovedSnapshot` is the open host service of Proposal and decision; Delivery calls it directly and uses its published shape without translation ([context-map.md](context-map.md) § Relationships).

## Components

```mermaid
flowchart LR
  DownloadExamplesArchive[DownloadExamplesArchive: Query] --> FindApprovedSnapshot[FindApprovedSnapshot: Query]
  FindApprovedSnapshot --> ApprovedSnapshotView[ApprovedSnapshotView: Read Model]
  DownloadExamplesArchive --> ArchiveWriter[ArchiveWriter: Gateway]
  DownloadExamplesArchive --> ArchiveName[ArchiveName: Value Object]
  DownloadExamplesArchive --> ExamplesArchive[ExamplesArchive: Read Model]
```
