# Evolutions of a contract proposed by an agent

An agent whose code needs a field or a value the contract does not have must not invent it (P2.4). To say exactly what it would change, it
starts from the very words of the contract, which it reads part by part; then it proposes the change to the team that owns the API. A
person of that team accepts it, which opens a pull request on the repository of the contract, or rejects it.

Contexts: [Catalogue](../catalogue.md), [Proposal and decision](../proposal.md). Entry points: API Foundry MCP, the HTTP API.

```mermaid
timeline
  title Evolutions of a contract proposed by an agent
  section Read Model
    ContractText : a part of the contract in force, without its comments
  section Command
    ProposeContractEvolution : an exact change, its reason, in review
  section Read Model
    ContractEvolutions : who proposes what to the owner team, and why
  section Command
    AcceptContractEvolution : opens the pull request
    RejectContractEvolution : opens none, the reason stays in the team
  section Read Model
    SentEvolutions : what became of it, for the team that asked
```

## Read the text of a contract

Trigger: an agent connected by a person calls the tool `get_contract_text` of API Foundry MCP, which reads
`GET /api/portal/apis/{name}/contract-text` with the person's own token.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Tool | `get_contract_text` (CustomTools artifact of `deploy/mcp/configuration`) | `api: text`, required; `containing: text`; `from: line` |
| Reads | Query | `ReadContractText` | `Api: ApiName`, `Asked: ExcerptAsked` |
| Outcome | Read Model | `ContractTextViewModel` | the API and its version in force, the lines read among all those of the contract, the lines that contain the word, the text |

Rules:

- **As its team wrote it.** The text is the one Microcks imported, lines, spaces and quotes included: a passage copied from it is found in that contract.
- **Without what the team wrote for itself.** A comment often names a person, a doubt or an internal address. It is never given: `#…` stands where it
  was, so that the agent knows its passage crosses one. The port `IUncommentedContracts` tells a comment from a `#` in a text; a contract it cannot read, or too long for Foundry to read, is not given.
- **Part by part.** An answer holds at most 400 lines and 40,000 characters. With a word, it starts ten lines before the first line that contains it, and
  names the first 50. A single line longer than that is cut: its rest is not read.
- **The rights of the page.** An API the person does not see answers as one that does not exist, and so does an API private to another team than the one
  the agent was given to, even when the person is of both. Only a REST or an Events API has a text to read: its
  contract is an OpenAPI or an AsyncAPI document.
- **The version in force.** Never the one a pull request proposes.

Refusals: `ApiNotInCatalogue` (404), `ApiWithoutOwner` (403), `NotAnInternalUser` (403), `ContractOnlyProposed` (409), `ContractTextNotOffered` (422), `CatalogueContractUnavailable` (503).

## Propose a change of a contract

Trigger: the agent calls the tool `propose_contract_change` of API Foundry MCP, which sends `POST /api/portal/agents/contract-evolutions` with the
person's own token. Its person must have let it propose ([rights of an agent](../agent-connection/README.md)).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Tool | `propose_contract_change` (CustomTools artifact of `deploy/mcp/configuration`) | `api: text`; `reason: text`, 1,000 characters at most; `edits`, 1 to 20, each `before: text` and `after: text`, 20,000 characters at most |
| Command | Command | `ProposeContractEvolution` | `Author: EvolutionAuthor`, `Api: ApiName`, `Request: EvolutionRequest` |
| Reads | Port | `IEvolvedContracts` | the contract in force, as an agent of that team space sees it |
| Writes | Aggregate | `ContractEvolution` | `EvolutionId`, `FiledEvolution`, `EvolutionSubject` |
| Reads | Query | `RetrieveSentEvolution` | where the proposal stands, for the team space of the agent |
| Outcome | Answer | `{ id, api, state, pullRequest }` | `inReview`, or what was decided when the same proposal is sent again; nothing else of the team that reviews it |

```mermaid
flowchart LR
  A[Agent] -- exact change, reason --> F{Each passage<br>found once?}
  F -- no --> R[Refused, with the number of the edit]
  F -- yes --> C{Still a contract<br>of this API?}
  C -- no --> B[Refused]
  C -- yes --> V[In review<br>for the owner team]
```

Rules:

- **Nothing changes.** Neither the contract, nor its repository, nor its mock: a person of the owner team decides.
- **An exact change.** Each `before` stands once in the contract, as written, and no other edit touches it. The refusal gives the edit, counted from 1.
- **Whatever the line ends.** A passage of several lines is found in a file written on Windows as in any other.
- **A comment stays unknown.** A passage that is only in a comment, or that crosses one, is not found: proposing tells an agent nothing that reading hides.
- **Still that contract.** The text, once changed, is read as OpenAPI or AsyncAPI, and names the same API.
- **Kept once.** The same change, for the same reason, by the same agent of the same person and team space, is the proposal already there. Decided, it stays decided:
  the agent reads so what became of it.
- **Twenty at a time.** A team space has at most 20 proposals in review for one API. Another team space has its own 20.
- **Its own API too.** A team may propose a change of the API it owns: a person still decides.

Refusals: `NotAnInternalUser`, `NotATeamSpaceMember`, `ReaderMayNotChange`, `AgentMayNotPropose` (403), `NoContractToEvolve` (404), `TooManyEvolutionsInReview` (409), `EvolutionPassageNotFound`, `EvolutionPassageAmbiguous`, `EvolutionChangesNothing`, `EvolutionEditsOverlap`, `EvolutionBreaksContract` (422), `ContractToEvolveUnreadable` (503).

## Read what is proposed for its APIs

Trigger: a member of the owner team, a reader included, opens the [Overview](../overview/README.md), which asks `GET /api/contract-evolutions`: its zone
« Changes agents propose » says who asks for what and why, and unfolds the exact lines.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ListContractEvolutions` | `TeamSpaceId` |
| Reads | Port | `IApisOfTeamSpace` | the APIs the team space owns now |
| Outcome | Read Model | `ContractEvolutionListViewModel` | for each: the API and the version read, when, the team space, the person and the agent, the reason, each change with its lines; its state and, once decided, who decided, for which team space, when, the pull request or the reason of the rejection |

Rules:

- **The owner team alone.** The team space that proposes does not read it here, and no agent reads this list.
- **In its place.** Each change shows the three lines before and after it, and the number of its first line. In a contract written on one very long line, the passage stands alone.
- **Nothing hidden.** A character that shows nothing, or that turns the direction of reading, is written as its code: the change reads as it would be made.
- **The API decides.** An API that changes hands takes its proposals to its new team, with their decisions; the reason of a rejection stays with the team space that gave it.

## Accept a change

Trigger: a person of the owner team presses « Accept and open the pull request » on the Overview: `POST /api/contract-evolutions/{id}/accept`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Command | Command | `AcceptContractEvolution` | `TeamSpaceId`, `EvolutionId`, `Reviewer` |
| Reads | Port | `IContractsOfTeamSpace` | the APIs the team space owns now, and the file of the contract on the main branch of its repository |
| Calls | Port | `IPullRequestForgeGateway` | the pull request, its one file |
| Writes | Aggregate | `ContractEvolution` | `EvolutionDecision`: who, for which team space, when, the pull request |
| Event | Domain event | `ContractChangeDelivered` | in the contract changes journal of the team space, with the change `evolution` ([contract changes](../decision-journal/README.md#record-a-contract-change)) |
| Outcome | Read Model | `ContractEvolutionListViewModel` | the change, as it now is |

```mermaid
flowchart LR
  P[In review] --> D{A person of<br>the owner team}
  D -- rejects --> R[Rejected<br>reason kept in the team]
  D -- accepts --> F{The passage still stands<br>once in the file?}
  F -- no --> O[Refused,<br>still in review]
  F -- yes --> C{Delivery checks}
  C -- fail --> O
  C -- pass --> L[Pull request opened<br>link read by both teams]
```

Rules:

- **A person decides.** An agent never does, whatever its rights; nor does a reader of the team space, nor anyone of another team.
- **The file of the repository.** The change is made in the file as it is today, comments and line ends kept, not in the text the agent read. Between two
  versions of the API, it goes to the one the agent read, when it is still there.
- **It fits, or it waits.** A passage that is gone, or that stands twice, refuses the acceptance; the change stays in review, to reject or to ask for again.
- **Not rewritten.** The reviewer does not rewrite the change: what they want otherwise, they write in the pull request.
- **Checked like any delivery.** A secret, in the change or in its reason, or a contract that is not valid, blocks the pull request. Its text says who asks, why, who accepted, and
  whether the change breaks a consumer.
- **A pull request of its own.** Two agents that ask for the same change have one each, which names the right team.
- **Decided once.** An acceptance Foundry could not keep is made again without a second pull request.

Refusals: `NotATeamSpaceMember`, `ReaderMayNotChange`, `ReviewNeedsAPerson`, `ForgePermissionMissing` (403), `EvolutionReservedToOwnerTeam`, `ForgeRepositoryNotFound` (404), `EvolutionAlreadyDecided`, `EvolutionOutdated`, `ContractFileNotFound`, `TeamFolderOutdated`, `PullRequestBranchExists`, `DeliveryBlocked` (409), `ForgeUnavailable` (503). A change that does not exist answers like one of another team.

## Reject a change

Trigger: « Reject » on the Overview, with a reason or without: `POST /api/contract-evolutions/{id}/reject`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Command | Command | `RejectContractEvolution` | `TeamSpaceId`, `EvolutionId`, `Reviewer`, `Reason`, 2,000 characters at most |
| Writes | Aggregate | `ContractEvolution` | `EvolutionDecision`: who, for which team space, when, why |
| Outcome | Read Model | `ContractEvolutionListViewModel` | the change, as it now is |

Rules: no pull request is opened, and the reason is read by the team space that gave it alone. Who may decide, and once, as for an acceptance.

## Follow what its agents proposed

Trigger: a member of the team space whose agents propose opens the Overview, whose zone « Changes your agents asked for » asks
`GET /api/contract-evolutions/sent`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ListSentEvolutions` | `TeamSpaceId` |
| Outcome | Read Model | `SentEvolutionViewModel` | for each, the most recent first: the API, when, the person and the agent, the reason, the state, the pull request |

Rules: it never tells who decided, nor that a rejection has a reason. The link of the pull request is given; whether it opens is up to the rights on the forge.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Read the text of a contract | #550, what the agent needs to propose: `contract-text.feature` |
| Propose a change of a contract | #550, AC-01, AC-02, AC-03, AC-05: `contract-evolutions.feature` |
| Read what is proposed for its APIs | #550, AC-01, AC-04: `contract-evolutions.feature` |
| Accept a change | #551, AC-01, AC-04: `contract-evolution-review.feature` |
| Reject a change | #551, AC-02, AC-04: `contract-evolution-review.feature` |
| Follow what its agents proposed | #551, AC-03: `contract-evolution-review.feature` |
