# Contract compatibility

A contract owner never breaks a consumer without deciding it knowingly: every contract Foundry proposes is compared with the contract as it is now, each difference is classified by the versioned algorithm `diff.classifier v1` as breaking, compatible or risky for clients, and a breaking change is always shown with the major version it calls for (E1.14, E1.12).

Contexts: [Contract governance](../contract.md) (the classification), [Proposal and decision](../proposal.md) (the preview that shows it, the pull request text that repeats it). Tactical design: [contract.md](../../../architecture/contract.md) § Compatibility, [proposal.md](../../../architecture/proposal.md) § Contract corrections. PRD: E1.14, E1.12, §8 (`diff.classifier`), §19 (Prévisualisation avant PR, zones 2 and 3).

```mermaid
timeline
  title Contract compatibility
  section Command
    ClassifyCompatibility : Query of the open host service of Contract governance, raises no event
    PreviewContractCorrection : Query, now carries the compatibility of the proposed contract
  section Event
    none : a classification is read, never recorded
  section Read Model
    ContractCompatibility : the overall verdict, the current and the suggested version, each classified change
```

## Classify a proposed contract

Context: Contract governance. Trigger: Proposal and decision, through the open host service `application.contract.api`, whenever it shows a contract Foundry proposes next to the contract it replaces.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ClassifyCompatibility` | `Current: text`, `Proposed: text` (two contract texts) |
| Reads | Gateway | `ContractShapes` | each text read into a `ContractShape`: its `info.version` and the facts of its shape |
| Outcome | Read Model | `ContractCompatibility` | `Algorithm: text` (`diff.classifier v1`), `Compatibility: one of unchanged \| compatible \| risky \| breaking`, `CurrentVersion: text`, `SuggestedVersion: text` (empty when the version is not numbered), `Changes: list of CompatibilityChangeView (Operation: text, Part: text — request, or the response status —, Location: list of text, Kind: text, Value: text, Sign: removed \| added, Verdict: compatible \| risky \| breaking)` |

The shape of a contract is the set of facts a consumer relies on, read from the contract's own text: for each operation, its existence, its parameters (by place and name) and whether each is required, its request body, and each response status with its headers and body. In each schema: its type, each enum value, each property and whether it is required, the items of an array, the members of `allOf`, `oneOf` and `anyOf`. A local reference (`#/components/…`) is followed; a reference to another file is not (it needs that file), and neither is a reference already being followed (a recursive schema).

Rules of `diff.classifier v1` (PRD §8), for a fact of the current contract that the proposed one no longer holds (removed) or a new fact (added). A request is what a client sends; a response what it receives:

| Fact | Removed | Added |
| --- | --- | --- |
| Operation | breaking | compatible |
| Response status | breaking | risky for clients |
| Parameter or property | breaking | compatible |
| Required, in a request | compatible | breaking |
| Required, in a response | breaking | compatible |
| Enum value, in a request | breaking | compatible |
| Enum value, in a response | breaking | risky for clients |
| Type | breaking | compatible |

- One change per difference a person reads: a removed or added operation, response, parameter or property holds every fact under it, so its required flag, type and enum values are not listed again. Its verdict is the worst of its own and of the facts at its own place: a property added as required to a request is one change, breaking.
- The contract's compatibility is its worst change, `risky` above `compatible`; `unchanged` when the shapes are the same (a description, an example or a comment changed).
- The suggested version follows the contract's own numbering (one to three numbers): a breaking change calls for the next major version (`1.3.0` → `2.0.0`, `1.3` → `2.0`), a compatible or risky one for the next minor version (`1.3.0` → `1.4.0`), an unchanged shape for the next patch (`1.3.0` → `1.3.1`). A version that is not numbered (`v1`, `1.3.0-beta`) gets no suggestion.
- Changes come breaking first, then risky, then compatible; removed before added; in the order of the contract.
- The same two texts give the same classification (E1.12): nothing random, nothing recorded.

Refusal: `ContractNotReadable` when one of the texts is not an OpenAPI 3.x document (HTTP 422, as the correction).

Observed: `ContractCompatibility.Compatibility`, `.SuggestedVersion`, `.Changes[].Verdict`.

## Show the compatibility in the preview

Context: Proposal and decision. Trigger: a person opens the preview of a contract Foundry proposes ([preview the correction](../contract-correction/README.md#preview-the-correction)).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PreviewContractCorrection` | unchanged |
| Then | Query | `ClassifyCompatibility` | the current and the corrected text, to Contract governance |
| Outcome | Read Model | `ContractCorrectionPreview` | adds `Compatibility: ContractCompatibility` |

Rules:

- The preview always shows the compatibility, next to the file (zone 2) and under the diff with each classified change (zone 3). A breaking change is an alert with the suggested major version; a risky change is a warning « risky for clients ».
- The pull request body ends with the compatibility, its algorithm and the suggested version, in the team space's language, so the reviewers of the pull request read it too.
- The classification is of the caller's own contract only: no audit, finding or contract of another team space is read (§11 Isolation).

Observed: `ContractCorrectionPreview.Compatibility`; the line of the pull request body.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Classify a proposed contract | #27 AC-01, AC-02, AC-03 (E1.14, E1.12) |
| Show the compatibility in the preview | #27 AC-01, AC-02, AC-03 (zones 2 and 3 of the pull request preview) |
