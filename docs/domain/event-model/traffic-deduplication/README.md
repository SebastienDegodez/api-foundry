# Traffic deduplication

Observed traffic repeats itself: a hundred reads of a pastry tell a reviewer no more than one read of each case they cover. `traffic.dedup v1` groups the calls of an operation that fall in the same case, the same equivalence class (E2.16, PRD §8 `traffic.dedup`), and keeps one candidate example per class, which says how many calls it stands for. A call whose value the contract does not allow stays a class of its own, flagged outside the contract. Nothing reaches a repository or Microcks without a review (principle 1).

Contexts: [Test design](../design.md) (the classes and their candidates), [Proposal and decision](../proposal.md) (the review item carries the calls it stands for). Tactical design: [design.md](../../../architecture/design.md), [proposal.md](../../../architecture/proposal.md). PRD: E2.16, E1.12, §8 `traffic.dedup`, §19 (Review, zones 2 and 3). It extends the slices « List the candidates of each API » and « Open the candidates of an API for review » of [Traffic reception](../traffic-reception/README.md), whose triggers, ownership rule and refusals stay as they are.

```mermaid
timeline
  title Traffic deduplication
  section Command
    ProposeTrafficExamples : « Open candidates », one API
  section Event
    ProposalSubmitted : one review item per class, with the calls it stands for
  section Read Model
    TrafficCandidateList : the classes of each API, one candidate each
    ProposalReview : zone 3, « Traced from » 120 calls, OutsideContract noted
```

## Group the calls of an operation by class

Trigger: the person opens the Sources screen (zone 3), or opens the candidates of an API.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListTrafficCandidates` (`Foundry.Application.Design`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `ListObservedExchanges` (Traffic observation), `ListTeamContracts` | as in [Traffic reception](../traffic-reception/README.md) |
| Outcome | Read Model | `TrafficCandidateList` | `Apis: list of ApiTrafficCandidates` (`Api`, `Source`, `Owner`, `Contract`, `Cases: ObservedCases`: per class its candidate `Example` and `Calls: count`), `Unreached: list of text` |

Rules (`traffic.dedup v1`, E2.16):

- Two calls matched to the same operation are of the same class when they have the same response status, the same response media type (none for a response without body), and the same partition for every scalar field the contract declares for that operation: its parameters (path and query), its request body's properties, and the properties of the response body it declares for that status.
- The partition of a field's observed value: `absent` when the call does not carry it; the value itself when the schema enumerates its values and allows it (`S`, `M` and `L` are three classes), or for a boolean; `valid` for any other value the schema allows (`Millefeuille` and `Eclair` are one class of `name`); `outside` for a value it does not allow (its type, its enumeration, its numeric bounds). A path or query value is read as its parameter's type reads it (`42` is a number for an `integer`).
- A class keeps its first call, in the order received, as its candidate: no sampling, no randomness. Candidates stay numbered `traffic-1`, `traffic-2`… per operation, in the order their class first appears; each says how many calls of the class traffic kept (`Calls`), from 1.
- A field whose value is `outside` notes the candidate `OutsideContract` on that field (`response.body.size`, `request.parameters.size`), so a rare call outside the contract stays a candidate of its own and is flagged, never dropped nor merged with the allowed ones.
- The candidate cites `traffic.dedup v1` (E1.12); the technique stays `traffic`.
- Bounded on untrusted traffic (§11 Données, E2.1): one pass over the calls per contract, one lookup per call; at most 100 classes per contract (`ObservedCalls.CANDIDATE_LIMIT`), the first to appear, a call of a further class counted nowhere. A class is told by values the contract declares (its enumerated values) or by the four partitions, never by observed text, so it costs at most the fields the contract declares. A body Foundry cannot read as a JSON object carries no field, and a read never fails. A number checked against bounds or a numeric enumeration is read only when it is safe to: one of more than 64 characters, or whose exponent or scale goes past 1 000 either way (`1e9999999999`, `1e-9999999999`), is `outside`, never parsed; an enumerated number is the declared value it equals (`1.0` is `1`); a contract's `pattern` and `format` are not run on observed values (no unbounded backtracking on a sender's text).

Known blind spots of « outside the contract » in v1, each a call left in a class of allowed values or flagged without a fault of its own:

- A contract's `pattern` and `format` are not run on observed values (no unbounded backtracking on a sender's text), so a value they refuse is `valid`.
- A body whose root is not the declared type, or that Foundry cannot read as a JSON object, carries no field: its fields are `absent`, not `outside`.
- A required field the call does not carry is only `absent`: its class differs, but it is not flagged.
- `null` on a typed field is always `outside`, since v1 does not model `nullable`.

## Review the classes

Trigger: the person clicks « Open candidates » on one API (Sources, zone 3).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProposeTrafficExamples` (`Foundry.Application.Design`) | `ProposalId`, `TeamSpaceId`, `Api: ApiIdentity` |
| Reads | Query | `ListTrafficCandidates` | as above |
| State change | Domain Event | `ProposalSubmitted` (Proposal and decision, through `SubmitProposal`) | one review item per class (`ReviewItemDraft`, `ObservedCalls: count`), the examples file of the API, the contract |
| Outcome | Read Model | `ProposalReview` | per item `RepresentedCalls` (in `TraceSource`, beside the scenario), its notes (`OutsideContract`, `IncompleteExchange`), `traffic.dedup v1` |

Rules:

- Review zone 3: the « Traced from » column of a traffic item reads « 120 calls » (« 120 appels »), and « Why this example » says it stands for those observed calls; an `OutsideContract` note names the field outside the contract.
- The examples file holds one example per class, the flagged one included: the reviewer rejects it or corrects it, as for any item.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Group the calls of an operation by class | #37 AC-01 (120 calls, 3 classes, each with its count), AC-02 (40 calls differing only by status: one per status), AC-03 (a single call outside the contract stays a flagged class) |
| Review the classes | #37 AC-01 (each candidate says how many calls it stands for), AC-03 (flagged outside the contract) |
