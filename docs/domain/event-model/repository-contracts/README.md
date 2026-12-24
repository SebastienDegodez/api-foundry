# Contracts read in git repositories

A person declares, as the input contract, a file on a branch of the team's git repository, on GitHub or on Azure DevOps, instead of uploading it. Foundry only reads the repository, through a GitHub App on GitHub and through its Azure DevOps identity (a personal access token or a service principal's token) on Azure DevOps: reading never writes (E1.1, PRD §11 Innocuité).

Context: [Test design](../design.md). Tactical design: [design.md](../../../architecture/design.md) § Gateways (`IRepositoryContractsGateway`). PRD: E1.1, §11 Tests.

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
| Trigger | Query | `RetrieveRepositoryContract` | `TeamSpaceId: TeamSpaceId`, `Location: ContractLocation (Branch: RepositoryBranch (Repository: RepositoryName (Forge, Name), Branch: BranchName), Path: ContractPath)` |
| Outcome | Read Model | `ContractDocument` (the value object of [design.md](../../../architecture/design.md) § Value objects) | `Name: text` (the path of the file), `Content: text` (the file as the branch holds it) |
| Then | Query | `InspectContract` | `Contract: ContractDocument` ([contract inspection](../contract-inspection/README.md)) |
| Outcome | Read Model | `ContractOverview` | `ApiName: text`, `ApiVersion: text`, `Operations: list of OperationKey` |
| Then | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Techniques: list of Technique` ([nominal examples](../nominal-examples/README.md)) |
| State change | Domain Event | `ProposalSubmitted` | raised by Proposal and decision |

Rules:

- §11 Isolation: a team space reads only the repositories its `.foundry/config.yaml` allows, by forge (`repositories: {github: [payments/order-api], azure-devops: [contoso/Payments/order-api]}`), and that an administrator bound to it (`foundry.github.team-bindings`, `foundry.azure-devops.team-bindings`); none when it names none or none is bound. A team naming another team's repository in its own settings reaches it no more. Any other is refused before the forge is asked, as `RepositoryContractNotFound`, the same answer as for an absent file, so the answer never tells whether another team's repository exists. The generation from a repository file goes through the same query, so it is refused alike.
- A repository carries its forge (`github`, the default of the entry point, or `azure-devops`), and is named as that forge names it: on GitHub exactly `owner/name`, on Azure DevOps exactly `organization/project/repository` (`contoso/Payments/order-api`; on Azure DevOps Server the collection stands for the organization); a branch by its git name (`main`, `release/1.3`), the path relative to the repository root (`openapi.yaml`, `contracts/order-api.yaml`); anything else is refused with `RepositoryLocationInvalid` before the repository is asked.
- The location is read by the gateway of its forge, one per forge behind the same `IRepositoryContractsGateway`: a forge Foundry has no identity for answers `RepositoryUnavailable`, the other forges and sources stay usable.
- The content is the file as the branch holds it, unchanged; only reads are sent: on GitHub with a token limited to the repository and to `contents:read`, on Azure DevOps with a token that needs no more than « Code (Read) ».

Refusals (none changes state or raises an event):

- `RepositoryLocationInvalid`: not a repository, branch or path. HTTP 400, naming the text and the characters Foundry takes.
- `RepositoryContractNotFound`: the team space does not allow the repository, no such file on that branch, or the forge's identity does not reach the repository (the GitHub App is not installed on it, the Azure DevOps project or repository is absent or hidden from the token); one answer for all. HTTP 404, naming the path, branch and repository.
- `RepositoryUnavailable`: the forge does not answer within its timeout, answers an error, or none is configured. HTTP 503, naming the forge: « GitHub indisponible » (« GitHub unavailable »), « Azure DevOps indisponible ». Every other contract source stays usable.
- `ContractNotSupported`: the file is not an OpenAPI 3.x contract ([contract inspection](../contract-inspection/README.md)).

Observed: `ContractOverview.Operations` of the file read; the proposal's API name and version (`ProposalReview`); nothing written to the repository.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Declare a repository file as the input contract | #22 AC-01; #84 AC-01 (Azure DevOps) |
