# Nominal examples

A person asks for the examples of a contract and gets one nominal example per operation, submitted for review.

Contexts: [Test design](../design.md), [Proposal and decision](../proposal.md). Tactical design: [design.md](../../../architecture/design.md) § Use cases. PRD: E1.1, E1.5.

```mermaid
timeline
  title Nominal examples
  section Command
    GenerateExamples : submits the examples for review
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    ProposalReview : read in Proposal and decision
```

## Generate nominal examples

Trigger: a person asks for the examples of the loaded contract. The caller creates the proposal identifier.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | see [Read a proposal for review](../proposal-review/README.md#read-a-proposal-for-review) |

`GenerateExamples` designs one nominal example per operation and writes them into one APIExamples `v1alpha1` file. It submits that file as a `SubmittedFile`, and one `ReviewItemDraft` per example, through `SubmitProposal` ([Submit a proposal](../proposal-review/README.md#submit-a-proposal)), with the `ProposalId` it received. The `Proposal` aggregate raises `ProposalSubmitted`.

Before designing, it asks Team context for the team's generation settings; without a seed it is refused with `SeedMissing` ([team space](../team-space/README.md#generate-with-the-teams-seed), [value resolution](../value-resolution/README.md)).

Refusals: the contract refusals of [Inspect a contract](../contract-inspection/README.md#inspect-a-contract) (`ContractNotSupported`, `ContractWithoutOperation`, `DuplicateOperation`, HTTP 422). No proposal is submitted.

The request sends, under `request.headers`, the headers the contract declares as parameters (`in: header`, of the operation or of its path, by reference or not):

- each required header, always; an optional one in a complete example only, left out of a required-only example (E1.16), as an optional field of the body;
- its value is resolved as a query parameter's ([value resolution](../value-resolution/README.md)) and traced at `request.headers.<name>`; as the text sent, the elements of an array separated by commas; a correction in the review is read and written the same way (`["a","c"]` is written `a,c`);
- a required header no rank resolves is left out and noted `RequiredValueToComplete`, never invented; so is one described by an object or by `content`, whose text Foundry does not write, and one whose value no header can carry (an object, `null`, a line break);
- `Accept`, `Content-Type` and `Authorization` declared as parameters are ignored, as OpenAPI asks; so is the header a security scheme of the contract carries an API key in, which is never written in an example, even when the operation declares it as a required parameter: it is then neither sent nor reported;
- names are compared without their case, the operation's header replacing its path's; a header and a parameter of the same name stay two values.

Observed: `ProposalReview.Items` (one per operation, `Technique` = `nominal`), `ProposalReview.Files` (one APIExamples file whose example responses conform to their operation's response schema).

The same command, with the same fields, also designs [declared errors and negatives](../declared-errors/README.md), [boundary values and partitions](../boundary-values-and-partitions/README.md) (with `Techniques`) and the examples of an [OpenAI-compatible contract](../llm-simulation/README.md); its values follow the [value resolution](../value-resolution/README.md) and the [team dictionaries](../team-dictionaries/README.md).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Generate nominal examples | #23 AC-01; #965 AC-01, AC-03, AC-04, AC-05 (request headers) |
