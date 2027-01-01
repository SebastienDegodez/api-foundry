# Delivery preview and checks

Before anything leaves Foundry, a person sees what will leave and why, and the checks of E1.10 run: a failed check blocks the approval, so no archive, branch or pull request can exist for it (E1.10, principle 1 of the PRD).

Context: [Proposal and decision](../proposal.md). Tactical design: [proposal.md](../../../architecture/proposal.md) § Invariants P-I5, § Gateway (`IDeliveryChecks`). PRD: E1.10.

```mermaid
timeline
  title Delivery preview and checks
  section Command
    PreviewDelivery : Query, raises no event
    CheckDelivery : Query of the open host service, raises no event
    ApproveProposal : refused while a check fails
  section Event
    none : a preview is read, not recorded; a refused approval changes nothing
  section Read Model
    DeliveryPreview : files with added and removed lines, diff, changes with reason and algorithm, checks
    DeliveryVerdict : deliverable, one verdict per check
```

## The checks

`IDeliveryChecks` answers a `CheckReport` for a `DeliveryCandidate` (the files that would leave, the pull request text and the contract the proposal is designed from); only the candidate builds its report, bound to it. A report holds exactly one `CheckResult` per check, in this order:

| Check | Code | Fails on (finding reason, detail) |
| --- | --- | --- |
| Contract valid (OpenAPI or AsyncAPI) | `openapi-valid` | `OpenApiInvalid` (the parser's message), `ContractMissing` |
| APIExamples valid against `v1alpha1` | `api-examples-v1alpha1` | `UnknownProperty` (the property name), `SchemaViolation` (location and message). The root is closed: a root property the schema does not declare is unknown (PRD glossary, « propriétés supplémentaires interdites »). `*.examples.yaml`, `*.examples.yml` and their `ai-examples` forms are read; an empty file, a root that is not a mapping and a duplicate key are `SchemaViolation`; any other delivered file but an Arazzo file (read by `arazzo-1.1`) is `UnrecognisedFile`: nothing leaves unchecked |
| Operation keys conform to the contract | `operation-keys` | `UnknownOperation` (the `VERB /path` key), `ContractMissing` |
| Bodies conform to the contract | `bodies-conform` | `BodyOffContract` never fails: it flags each example whose bodies the contract's schemas refuse, as Microcks' `OPEN_API_SCHEMA` test would (path `<operation> <example>`, detail the fields: a missing required field by its path, `openClaims[0].type`, any other where it sits, a request body's prefixed `request.`, a whole body `body`). The response body is judged when its media type is JSON (`*/json`, `*+json`), against the response of its status; the request body against the request's when the operation takes a JSON media type (a form or a file is not judged). A body the contract gives no schema, or whose schema the validator cannot evaluate, is not judged; without contract, the check passes (the contract checks already fail). For an Events API, the content and the headers of each message (`headers.<name>`) are judged against their schemas. This flag says what remains to complete, it never blocks the delivery. `NotSentAsWritten` fails: a content or a header of a message that Microcks would evaluate or cut instead of sending it as written ([Examples of the messages](../event-examples/README.md)). For a GraphQL API, the variables are judged against the arguments and `data` against the fields its query asks for; `NotAnsweredAsWritten` (the mock would evaluate the answer), `VariableWithoutValue` (it would refuse the call; detail `request.variables.<name>`) and `SameArgumentsAsBefore` (it would answer with an earlier example; detail its name) fail ([Examples of a GraphQL API](../graphql-examples/README.md)). For a gRPC service, the two messages are judged against the `.proto` file, a second member of a `oneof` included, and `NotAnsweredAsWritten` fails ([Examples of a gRPC service](../grpc-examples/README.md)) |
| Arazzo 1.1 structure | `arazzo-1.1` | `SchemaViolation` (location and message): an `*.arazzo.yaml` or `*.arazzo.yml` file against the Arazzo JSON schema of the OpenAPI Initiative (versions `1.0.x` and `1.1.x`), then a `workflowId` or a `stepId` written twice, a `$steps.<id>.outputs.<name>` naming no output of an earlier step; an empty file, a root that is not a mapping and a duplicate key too ([Workflows from Gherkin scenarios](../scenario-workflows/README.md)). Passed with nothing to read when no Arazzo file leaves |
| No secret | `no-secret` | `SecretFound` (the kind: `private-key`, `github-token` (`gh*_`, `github_pat_`), `aws-access-key`, `slack-token`, `stripe-key`, `google-api-key`, `json-web-token`) in every file and in the pull request title and body (`pull-request/title`, `pull-request/body`). A credential an example may show (`authorization`, `password`, a long hex `client-secret` or `api-key`) fails in the pull request text but is only `SecretSuspected` in a file: a flag a person looks at, so a login API can be delivered. An `Authorization:` or `password:` value that is a placeholder (`<…>`, `${…}`, `{{…}}`, `****`, `xxx`, `...`, `changeme`, `placeholder`, `redacted`, `example`) is not a secret |
| AI file flagged | `ai-file-flagged` | `AiMentionMissing` (an `*.ai-examples.yaml` or `*.ai-examples.yml` file without « Generated by AI, review needed » in its header comment, E4.4; the file is recognised by its name while no AI provenance exists); an AI file with its mention is `AiFile`, a flag that does not fail |

A finding names its file path (a `bodies-conform` finding, the example). A check's outcome is `Failed` when one finding fails, `Flagged` when it has only flags, `Passed` otherwise. The first five checks read file formats and the contract (infrastructure); `no-secret` and `ai-file-flagged` are rules of the domain on the files' text.

## Preview a delivery

Trigger: a person opening the preview of a proposal. A pure read: the checks run each time, nothing is stored, no event is raised, nothing is packed or written.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalSubmitted` | see [Submit a proposal](../proposal-review/README.md#submit-a-proposal) |
| Trigger | Query | `PreviewDelivery` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `DeliveryPreview` | `ProposalId: ProposalId`, `Subject: ProposalSubject`, `Files: list of FilePreview (Path: text, AddedLines: count, RemovedLines: count, Diff: list of DiffLine (Kind: one of Added \| Removed \| Unchanged, Text: text))`, `Changes: list of (Item: ReviewItemKey, Reason: text, Algorithm: AlgorithmRef?, Severity: one of Breaking \| Compatible)`, `Checks: DeliveryVerdict`, `Approved: yes/no` |

Rules: the preview and the checks read what an approval would let out: the proposed files without the examples of the rejected items, and the changes of the items not rejected (E1.13). Foundry does not read the target repository yet, so every proposed file is new: its diff is all additions and `RemovedLines` is 0. The reason of a change is the technique that produced it; its algorithm is cited with its version (`boundary.values v1`).

Refusal: an absent proposal returns `ProposalNotFound`.

Observed: `DeliveryPreview.Files[].Path`, `.AddedLines`, `.RemovedLines`, `.Diff`; `DeliveryPreview.Changes[].Reason` and `.Algorithm`; `DeliveryPreview.Checks`; after the preview, no archive packed and nothing committed.

## Check a delivery

Trigger: another context or an entry point asking whether a proposal may leave (the pull request delivery, the CLI exit code). Published by the published drafts `Foundry.Application.Proposal.Published` in plain records.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `CheckDelivery` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `DeliveryVerdict` | `Deliverable: yes/no`, `Checks: list of CheckVerdict (Check: text, Outcome: one of passed \| flagged \| failed, Findings: list of CheckIssue (Reason: text, Path: text, Detail: text))` |

Refusal: an absent proposal returns `ProposalNotFound`.

Observed: `DeliveryVerdict.Deliverable` = no and the failed `CheckVerdict` naming `comment` for a file with an unknown root property.

## Block a delivery that fails a check

Trigger: a person approving a proposal (the only way out of Foundry). The approval asks `IDeliveryChecks` first.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ApproveProposal` | see [Approve a proposal](../proposal-review/README.md#approve-a-proposal) |
| Outcome | Error result | `DeliveryBlocked` | `Failed: list of CheckResult (Check: DeliveryCheck, Findings: list of CheckFinding (Reason: FindingReason, Path: text, Detail: text))` |

Rule P-I5: the approval runs the checks itself on the candidate it freezes, under the proposal's lock, so a decision or an edit made meanwhile cannot slip unchecked content into the snapshot; it requires no failed check; refused, it changes no state, raises no event, and the proposal stays without approved snapshot, so `DownloadExamplesArchive` answers `ArchiveUnavailable`. P-I1 (pending items) is checked first.

Observed: the `DeliveryBlocked` error result, its failed check (`api-examples-v1alpha1`) and the finding's detail (`comment`); `ProposalReview.Approved` = no; `ArchiveUnavailable` on download.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Preview a delivery | #21 AC-01, AC-04 (E1.10) |
| Check a delivery | #21 AC-02 (E1.10); consumers #22, #31; the check `arazzo-1.1`: #50 AC-01 (E3.3); the check `bodies-conform`: #615 AC-02, AC-04 (E1.10) |
| Block a delivery that fails a check | #21 AC-02 (E1.10) |
