# Event model — Delivery

Context: Delivery (`delivery`, Generic). Tactical design: [docs/architecture/delivery.md](../../architecture/delivery.md).

## Story #23 — download the examples archive

```mermaid
timeline
  title Delivery — story #23
  section Command
    DownloadExamplesArchive : Query, raises no event
  section Event
    ProposalApproved : prior state, raised in Proposal and decision
  section Read Model
    ExamplesArchive : the ZIP of the approved files
```

### Slice L1 — Download the examples archive (AC-02; E1.5)

Trigger: a person downloading the archive of an approved proposal. A pure read of the approved snapshot: nothing is stored, no event is raised.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalApproved` | raised in Proposal and decision, slice P3 |
| Trigger | Query | `DownloadExamplesArchive` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ExamplesArchive` | `ArchiveName: ArchiveName`, `Entries: list of text`, `Content: binary content` |

Refusal: a proposal with no approved snapshot returns the error result `ArchiveUnavailable`. It changes no state and raises no event.

Observed: `ExamplesArchive.ArchiveName`, `ExamplesArchive.Entries` (one APIExamples file valid against `v1alpha1`), the `ArchiveUnavailable` error result before approval.
