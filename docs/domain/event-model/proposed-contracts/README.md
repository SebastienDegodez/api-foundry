# Proposed contracts

The contract Foundry consolidates from the traffic of a flow without a contract is no longer a preview kept a short while in memory: previewing it proposes it. The proposed contract is kept for the team space that owns the flow, dated, with the structure of the traffic only (operations, fields, types), never a value observed (NFR-02). The team reads it again in its space, even days later and after a redeployment, then accepts or rejects it once; the decision is traced in the team's decision journal and has no other effect: no pull request opens, no contract is published, the flow stays without a contract (FR-107, E1.13).

Contexts: [Proposal and decision](../proposal.md); reads Test design's published service `ConsolidateTrafficContract` ([Contract from traffic](../contract-from-traffic/README.md)). PRD: FR-107, NFR-02, E1.13, E2.4, §11 Isolation.

```mermaid
timeline
  title Proposed contracts
  section Command
    PreviewTrafficContract : proposes the contract of the flow, once per document
    AcceptProposedContract : accepted, journaled, nothing else
    RejectProposedContract : rejected, journaled, the flow stays without a contract
  section Event
    ProposalItemDecided : the decision, under the proposed contract's id
  section Read Model
    ProposedContractListViewModel : the proposed contracts of the team space, the most recent first
    ProposedContractViewModel : one proposed contract, whole
    ProposedApi : published to the catalogue, every proposed contract of every team space, without reason nor reviewer
```

## Propose the contract of a flow

Trigger: a person of the team previews the consolidated OpenAPI of a flow (`GET /api/traffic/contracts?flow=`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Read Model | `ConsolidatedContract` | from Test design's `ConsolidateTrafficContract`: the flow, its operations and fields, the document |
| Trigger | Query | `PreviewTrafficContract` (`Foundry.Application.Proposal`) | `TeamSpaceId`, `Flow: text` |
| Reads | Gateway | `IDeliveryChecks` | the verdict of the checks of E1.10 on the document |
| State change | Aggregate | `ProposedContract` | `ProposedContractId` (the SHA-256 of the document), `TeamSpaceId`, `ProposedFlow`, `ContractStructure` (`ProposedOperation`, `ProposedField`), the document, `ProposedAt` from `IDecisionClock`, state `Pending` |
| Writes | Repository | `IProposedContractRepository.Save` | `<foundry.decisions.directory>/<team space>/proposed-contracts/<id>.json` |
| Read Model | Read Model | `TrafficContractPreview` | as before, plus the `ProposedContractId` |

Rules:

- **Structure only.** `ProposedContractDraft` copies the flow, the operations (method, confirmed or corrected path pattern, calls) and the fields (place, path, required, presence, types and their counts, conflict) and the document; never `ToConfirm` nor `Unread`, never an example, an enum or a default (NFR-02).
- **Only what may be delivered.** A consolidation with no operation, or whose checks of E1.10 block, proposes nothing.
- **Once per document.** The same document proposed again finds the proposed contract already kept (same id): no duplicate, no new date, no new state. A traffic that changes the document proposes a new contract, dated; the former stays as it is (Q2).
- **Kept without limit.** No purge reads the proposed contracts (Q3).
- **The download stays.** `DownloadTrafficContract` reads the proposed contract of the digest previewed, instead of the preview kept in memory; `TrafficContractOutdated` when none is kept (Q4), `TrafficContractEmpty` when the flow has no operation (such a document is never kept).

## Read the proposed contracts

`ListProposedContracts` (Query, `TeamSpaceId`) reads `IProposedContractRepository.AllIn` and answers `ProposedContractListViewModel`: per proposed contract its id, its flow, `ProposedAt`, its number of operations, its state (`Pending`, `Accepted`, `Rejected`) and, once decided, who decided and when; the most recent first. `GET /api/proposed-contracts` serves it.

`RetrieveProposedContract` (Query, `TeamSpaceId`, id) answers `ProposedContractViewModel`: the proposed contract whole, its operations with their fields and types, the document and its state. Refusal `ProposedContractNotFound` (404), also for the id of another team space. `GET /api/proposed-contracts/{id}` serves it.

The Overview of the team space shows the zone « Proposed contracts » under what waits for the team, once Foundry proposed one: the flow, « proposed on 2026-12-09 at 10:00 », the number of operations and the state (« pending », « accepted by Inès on … », « rejected by Inès on … »); Read again unfolds the operations, their fields and types, and the document; Accept and Reject show only on a pending one.

## List the proposed APIs for the catalogue

`IProposedApis.Proposed` (Query, published in `Foundry.Application.Proposal.Published`, no team space) reads the team spaces that keep proposed contracts (`IProposedContractSpacesGateway.TeamSpaces`, new) and the proposed contracts of each (`IProposedContractRepository.AllIn`, unchanged), and answers per proposed contract a `ProposedApi`: its flow, its team space, the version of its document (`0.1.0`), `ProposedAt`, its state (`Pending`, `Accepted`, `Rejected`), the date of its decision, and its operations with their fields (place, path, required) and types. It never carries the `DecisionReason` nor the `Reviewer`, nor the calls counted: the catalogue of every team holds only public facts (NFR-02). The pass of the catalogue reads it ([API catalogue](../api-catalogue/README.md)).

## Decide a proposed contract

Trigger: a person of the team accepts or rejects a pending proposed contract.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Aggregate | `ProposedContract` | state `Pending` |
| Trigger | Command | `AcceptProposedContract` / `RejectProposedContract` | `TeamSpaceId`, id, `Reviewer` (the caller); a `DecisionReason` for a rejection, optional |
| State change | Aggregate | `ProposedContract.Accept` / `Reject` | state `Accepted` or `Rejected`, `DecisionStamp` (`Reviewer`, `IDecisionClock`) |
| State change | Domain Event | `ProposalItemDecided` | `DecidedItem` (`ProposalId` of the proposed contract's id, item `*` / `<flow key>.openapi.yaml`), `Ruling` (`Verdict.Accepted()` or `Verdict.Rejected(reason)`) |
| Writes | Gateway | `IDecisionJournalGateway` | the team space's `decisions.jsonl`, unchanged format, then the aggregate is saved |
| Read Model | Read Model | `ProposedContractViewModel` | the proposed contract after the decision |

Rules:

- **Decided by who may change the team space.** A reader reads the proposed contract and decides nothing: `ReaderMayNotChange` (403, [roles](../space-roles/README.md)).
- **Once.** A decided proposed contract refuses any other decision: `ProposedContractAlreadyDecided` (409). No undo.
- **Journal first.** A decision the journal did not keep is never saved, as for `AcceptItem` and `RejectItem`.
- **No other effect** (Q1): no pull request, no publication; a rejection writes no binding, so the flow stays without a contract.
- `ListDecisions` shows the decision unchanged. `POST /api/proposed-contracts/{id}/accept` and `POST /api/proposed-contracts/{id}/reject` (body optional, `{ "reason": "…" }`) serve them: each runs its command, then answers the proposed contract read back with `RetrieveProposedContract`.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Propose the contract of a flow | #544 AC-01 (kept, dated), AC-02 (no value of the traffic) |
| Read the proposed contracts | #544 AC-01 (listed and read again after a redeployment), AC-02 |
| List the proposed APIs for the catalogue | #545 AC-01 (the proposed contract of a flow without contract, its team, its dated review), AC-04 (never the reason of a rejection) |
| Decide a proposed contract | #544 AC-03 (accepted, journaled), AC-04 (rejected, journaled, the flow stays without a contract) |
