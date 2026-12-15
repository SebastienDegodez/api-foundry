# Team memory

A team learns values while it reviews: each value a person writes in place of a proposed one is remembered for the team space, « en base », never in its repository. A value the team confirmed often enough is proposed for promotion; a person promotes it by a pull request onto `.foundry/memory/`, or discards it for good. Once that pull request is merged, the next generation resolves the field at rank 4 of PRD §9, « mémoire promue »; the remembered values never change a generation by themselves (§11 Reproductibilité). Hybrid memory, as PRD H1 decides: learning in Foundry, promotion by pull request (E4.2).

Contexts: [Team context](../teamcontext.md) (the learned values, the promoted files, the revision of a memory file), [Proposal and decision](../proposal.md) (a correction teaches the memory, the pull request of a promotion), [Test design](../design.md) (rank 4). Tactical design: [teamcontext.md](../../../architecture/teamcontext.md) § Team memory, [design.md](../../../architecture/design.md) § Domain services (`PromotedMemory`), [proposal.md](../../../architecture/proposal.md) § Team folder changes. PRD: E4.2, H1, §9 rank 4, §10 `memory/`, §11 Isolation, §11 Reproductibilité, §11 Audit, principle 1.

```mermaid
timeline
  title Team memory
  section Command
    CorrectItem : a person corrects a value; Team context remembers it
    DiscardLearnedValue : a person discards a proposed value for good
    OpenTeamFolderPullRequest : a person promotes a proposed value by a pull request
  section Event
    LearnedValueConfirmed : appended to the team space's memory journal
    LearnedValueDiscarded : appended to the team space's memory journal
  section Read Model
    TeamMemoryOverview : the values proposed for promotion, with their confirmations, and the promoted files
    TeamFolderChangePreview : the pull request of a promotion onto .foundry/memory/
    ProposalReview : a field resolved at rank 4, origin memory <file>
```

## Rules

- **What is learned.** The field is the corrected path without its place in the example (`request.body.`, `response.body.`, `request.parameters.`) and without array indexes: a correction at `response.body[0].customer.id` teaches `customer.id`. The value is the text the person wrote: a JSON string without its quotes (`"SOLD_OUT"` is `SOLD_OUT`), a number or a boolean as written, a text that is not JSON as typed. Only a scalar is learned: an object, an array or `null` teaches nothing.
- **Never a secret nor a masked value (§11 Données).** Nothing is learned from a field whose name, anywhere in it, names a credential as the divergences read it (`password.value`, `secret.data`, `privateKey`, `accessKey`, `Cookie`, `userPwd`, `user.otp`, `cardCvv`, `ssn`, …), nor a value the sender masked (`***`, `xxxx`, `REDACTED`, `[masked]`), nor a value shaped as a key or token (`ghp_…`, `AKIA…`, `xox…-`, `sk_live_…`, `AIza…`, a JSON web token, a private key header), nor a value holding a control character or a line or paragraph separator. The promotion pull request is also read by the no-secret check of E1.10, its file, each list item read beside its key (`user.pwd:` then `- hunter2` reads as `user.pwd: hunter2`), and its text; any secret there fails.
- **Bounds (untrusted input).** A field holds at most 128 characters, letters, digits, `_` and `-` in segments separated by `.`; a value at most 128 characters. Anything longer or of another shape is not learned, and is not found when a person asks to promote or discard it.
- **Confirmations.** Each proposal in which a value was corrected is one confirmation of that field and value, whoever made it in the team: correcting it again in the same proposal adds none. A value is proposed for promotion once confirmed in **3** proposals, as long as it was never discarded and no file of `.foundry/memory/` already holds it for that field.
- **Discarded for good.** A discarded value is never proposed again for that field, however often it is corrected after. The discards are shared with the values observed in traffic ([dictionary values from traffic](../traffic-dictionary-values/README.md)): a value discarded for a field from either is proposed by neither.
- **Isolation (§11).** A team space learns, reads, promotes and discards only its own values: another team's value is not found, as an unknown one.
- **Journal.** The memory journal of a team space is two files of `<foundry.decisions.directory>/<team space>/`, one JSON line per entry (field, value, verdict, proposal, author, time), appended under a file lock and shared by every replica; a line it cannot read is skipped (§11 Audit). The confirmations go to `memory.jsonl`, of which only the last 16 MiB are read; the discards go to `memory-discards.jsonl`, never cut, so that a value discarded for good never comes back: it holds at most 16 MiB, a discard beyond them is refused rather than another one forgotten. With the `sqlite` storage mode, the same lines are rows of the instance's database, with the same bounds.
- **Reproducibility (§11).** Only the files of `.foundry/memory/` change a generation; the journal never does.

## Learn a corrected value

Context: Team context. Trigger: Proposal and decision, once a correction of an item is journaled and committed ([Decision journal](../decision-journal/README.md#record-a-decision)), through the published event `ProposalItemCorrected` (`Foundry.Application.Proposal.Published`, raised from the domain event `ItemCorrected`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `CorrectItem` (Proposal and decision) | `ProposalId`, `TeamSpaceId`, `Item`, `Reviewer`, `Correction (Path, Value)` |
| Then | Event | `ProposalItemCorrected` (published by Proposal and decision, handled by `RememberProposalCorrectionHandler` in Team context) | `TeamSpaceId: TeamSpaceId`, `Proposal: text`, `Path: text`, `Value: text`, `Author: text` |
| State change | Domain Event | `LearnedValueConfirmed` | `Value: LearnedValue (Field: MemoryField, Value: MemoryValue)`, `Proposal`, `Author`, `At` |

A correction that teaches nothing (a credential field, a masked or secret value, an object, a path out of bounds, a value already discarded) raises no event and never refuses the correction; nor does a memory that cannot record it, which is logged.

Observed: the confirmations of `customer.id` = `CUS-20931` in `TeamMemoryOverview` after three corrections.

## Show the team memory

Context: Team context. Trigger: a member opens the Context screen, zone 4 « Memory ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `LearnedValueConfirmed`, `LearnedValueDiscarded` | see above |
| Trigger | Query | `RetrieveTeamMemory` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `TeamMemoryOverview` | `Proposed: list of (Field: text, Value: text, Confirmations: number)`, `Promoted: list of (File: text, Field: text, Values: number)`, `Threshold: number` |

`Proposed` holds the values proposed for promotion, the most confirmed first, then by field and value, at most 50; `Promoted` the files of `.foundry/memory/` in file-name order.

Refusals: `MemoryFileNotReadable` (`Name`) for a file of `.foundry/memory/` a generation cannot read.

Observed: `TeamMemoryOverview.Proposed` (`customer.id`, `CUS-20931`, 3), `.Promoted` (`customers.yaml`, `customer.id`), nothing of another team space.

## Discard a learned value

Context: Team context. Trigger: a member clicks « Discard » on a proposed value.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DiscardLearnedValue` | `TeamSpaceId: TeamSpaceId`, `Field: text`, `Value: text`, `Author: text` |
| State change | Domain Event | `LearnedValueDiscarded` | `Value: LearnedValue`, `Author`, `At` |
| Outcome | Read Model | `TeamMemoryOverview` | without the discarded value |

Refusals (no event): `LearnedValueNotFound` (`Field`, `Value`) for a value the team space does not propose: unknown, below its threshold, discarded already, promoted already, of another team space, or out of bounds; `TeamMemoryFull` (`TeamSpaceId`) for a discard beyond the 16 MiB its discards keep, the value still proposed.

Observed: `CUS-00000` absent from `TeamMemoryOverview.Proposed` after its discard, even after a fourth correction.

## Promote a learned value by a pull request

Context: Proposal and decision, the circuit of [Team folder editing](../team-folder-editing/README.md). Trigger: a member clicks « Promote » on a proposed value, sees the preview, then opens the pull request onto a repository their team space allows.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PreviewTeamFolderChange` | `TeamSpaceId`, `Edit: MemoryPromotion (Field: text, Value: text)`, `Author: Reviewer` |
| Trigger | Command | `OpenTeamFolderPullRequest` | `TeamSpaceId`, `Edit: MemoryPromotion`, `Author: Reviewer`, `Base: RepositoryBranch` |
| Then | Query | `TeamFolderRevisions` (memory) | to Team context: `TeamSpaceId`, `Field`, `Value` |
| Then | Gateway | `IPullRequestForgeGateway` | the one revised memory file, as in [Open the pull request of a change](../team-folder-editing/README.md#open-the-pull-request-of-a-change) |
| Outcome | Read Model | `TeamFolderChangePreview`, `OpenedPullRequest` | `Path` = `.foundry/memory/customers.yaml`, one added line `  - CUS-20931` |

Rules:

- Only a value the team space proposes is revised, else `LearnedValueNotFound`, before any pull request is prepared.
- The file is the first file of `.foundry/memory/`, in file-name order, whose field is the learned field: the value is added as one more list item, written like its last item, every other line kept byte for byte; in a flow list without items below it (`customer.id: [CUS-1]`, `[]`), at the end of that list. Without such a file, `.foundry/memory/<field>.yaml` is created (`customer.id:` then `  - CUS-20931`), or `<field>-2.yaml`, `-3` and on when a file of that name holds another field; the base must not hold it yet, else `TeamFolderOutdated`.
- The revised file must read as a generation reads it (one YAML key holding a list of scalars), else `MemoryFileNotReadable`.
- A value is written plain when YAML reads it back as the same text, else between double quotes.
- Then every rule of the team folder change applies: repository allowed first (`ForgeRepositoryNotFound`, §11 Isolation), the same edit naming the same branch `foundry/<file stem>-<hash>`, title and body in the team space's pull request language, the base holding the file as Foundry read it, one file in one commit, and no secret in the file nor in the pull request text (`DeliveryBlocked`, E1.10).
- Nothing is remembered of the promotion: once merged, the value is in `.foundry/memory/` and no longer proposed.

Observed: `TeamFolderChangePreview.Path`, `.Diff` (only `+   - CUS-20931`), `.Branch` `foundry/customers-…`; on GitHub simulated by Microcks the one file `.foundry/memory/customers.yaml` and the pull request; with a refused value, no call to the forge.

## Resolve a field at rank 4

Context: Team context, then Test design. Same trigger as [Give a generation its settings](../value-resolution/README.md#give-a-generation-its-settings) and [Generate examples whose values are traced](../value-resolution/README.md#generate-examples-whose-values-are-traced).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveGenerationSettings` | `TeamSpaceId` |
| Outcome | Read Model | `GenerationSettings` | `Memory: list of DictionaryValues (Name, Field, Values)`, the `.yaml` and `.yml` files of `.foundry/memory/` in file-name order, read again at every call |
| Trigger | Command | `GenerateExamples` (and `GenerateExamplesFromScenarios`, `ProposeTrafficExamples`) | as before |
| Outcome | Read Model | `ProposalReview` | `Items[].Values[].Origin` = `memory customers.yaml` |

Rules:

- A memory file targets a field whose path, without its place in the example and its array indexes, ends with the file's field, segment by segment, ignoring case: `customer.id` targets `request.body.customer.id` and `response.body[0].customer.id`, not `request.body.id`.
- Rank 4 answers only when no rank before it does (contract, Gherkin, dictionary); the first file that targets the field and holds a value of its type answers, drawn with the team's seed like a dictionary (`IDrawSource`).

Refusals: those of the generation, plus `MemoryFileNotReadable` from Team context; no proposal is submitted.

Observed: `customer.id` = one of the values of `customers.yaml`, `Origin` = `memory customers.yaml`; the same value for the same seed.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Learn a corrected value | #89 AC-01 (E4.2, H1) |
| Show the team memory | #89 AC-01, AC-03 (E4.2, §11 Isolation) |
| Discard a learned value | #89 AC-03 (E4.2) |
| Promote a learned value by a pull request | #89 AC-02 (E4.2, principle 1, E1.10) |
| Resolve a field at rank 4 | #89 AC-02 (§9 rank 4, §11 Reproductibilité) |
