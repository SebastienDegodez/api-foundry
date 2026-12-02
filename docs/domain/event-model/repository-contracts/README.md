# Contracts read in git repositories

A person declares, as the input contract, a file on a branch of the team's git repository (GitHub first, Azure DevOps next), instead of uploading it. Foundry only reads the repository, through a GitHub App: reading never writes (E1.1, PRD §11 Innocuité).

Context: [Test design](../design.md). Tactical design: [design.md](../../../architecture/design.md) § Gateways (`RepositoryContracts`). PRD: E1.1, §11 Tests.

```mermaid
timeline
  title Contracts read in git repositories
  section Command
    RetrieveRepositoryContract : Query, raises no event
  section Event
    none : the repository is read, nothing is recorded
  section Read Model
    ContractDocument : the file read on the branch, then ContractOverview and GenerateExamples as for an uploaded file
```

## Declare a repository file as the input contract

Trigger: a person names a repository, a branch and the path of the contract file. Its content is read from the branch, then inspected and generated from exactly like an uploaded file: the `ContractDocument` is source-neutral.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveRepositoryContract` | `Location: ContractLocation (Branch: RepositoryBranch (Repository: RepositoryName, Branch: BranchName), Path: ContractPath)` |
| Outcome | Read Model | `ContractDocument` (the value object of [design.md](../../../architecture/design.md) § Value objects) | `Name: text` (the path of the file), `Content: text` (the file as the branch holds it) |
| Then | Query | `InspectContract` | `Contract: ContractDocument` ([contract inspection](../contract-inspection/README.md)) |
| Outcome | Read Model | `ContractOverview` | `ApiName: text`, `ApiVersion: text`, `Operations: list of OperationKey` |
| Then | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Techniques: list of Technique` ([nominal examples](../nominal-examples/README.md)) |
| State change | Domain Event | `ProposalSubmitted` | raised by Proposal and decision |

Rules:

- A repository is named `owner/name`, a branch by its git name (`main`, `release/1.3`), the path relative to the repository root (`openapi.yaml`, `contracts/order-api.yaml`); anything else is refused with `RepositoryLocationInvalid` before the repository is asked.
- The content is the file as the branch holds it, unchanged; only reads are sent.

Refusals (none changes state or raises an event):

- `RepositoryLocationInvalid`: not a repository, branch or path. HTTP 400, naming the text.
- `RepositoryContractNotFound`: no such file on that branch, or the GitHub App does not reach the repository. HTTP 404, naming the path, branch and repository.
- `RepositoryUnavailable`: GitHub does not answer within its timeout, answers an error, or no GitHub App is configured. HTTP 503, « GitHub indisponible » (« GitHub unavailable »). Every other contract source stays usable.
- `ContractNotSupported`: the file is not an OpenAPI 3.x contract ([contract inspection](../contract-inspection/README.md)).

Observed: `ContractOverview.Operations` of the file read; the proposal's API name and version (`ProposalReview`); nothing written to the repository.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Declare a repository file as the input contract | #22 AC-01 |
