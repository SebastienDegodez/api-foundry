# Evolutions of a contract proposed by an agent

An agent whose code needs a field or a value the contract does not have must not invent it (P2.4). To say exactly what it would change, it
starts from the very words of the contract, which it reads part by part; then it proposes the change to the team that owns the API.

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
| Outcome | Answer | `{ id, api, state: "inReview" }` | nothing of the team that reviews it |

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
- **Kept once.** The same change, for the same reason, by the same agent of the same person and team space, is the proposal already there.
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
| Outcome | Read Model | `ContractEvolutionListViewModel` | for each: the API and the version read, when, the team space, the person and the agent, the reason, each change with its lines |

Rules:

- **The owner team alone.** The team space that proposes does not read it here, and no agent reads this list.
- **In its place.** Each change shows the three lines before and after it, and the number of its first line. In a contract written on one very long line, the passage stands alone.
- **As it is.** A character that shows nothing, or that turns the direction of reading, is written as its code: the change reads as it would be made.
- **The API decides.** An API that changes hands takes its proposals to its new team.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Read the text of a contract | #550, what the agent needs to propose: `contract-text.feature` |
| Propose a change of a contract | #550, AC-01, AC-02, AC-03, AC-05: `contract-evolutions.feature` |
| Read what is proposed for its APIs | #550, AC-01, AC-04: `contract-evolutions.feature` |
