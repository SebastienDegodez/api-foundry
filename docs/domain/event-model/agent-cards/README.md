# Card of the agent of an API

When an agent serves an API, its team declares it with its card: the file `agent-card.json` of the A2A protocol, beside the contract of
the API in its repository, reviewed there in a pull request. The page of the API shows the agent: what it can do, where to reach it and
how to prove who you are, with the team that declared it and the date the card changed. Foundry checks the form of the card only. It
never calls the agent, and never writes the file.

Context: [Catalogue](../catalogue.md). Reads Test design (`IDesignOwnedApis`).

```mermaid
timeline
  title Card of the agent of an API
  section Command
    KeepAgentCards : a pass of the catalogue keeps the cards that changed
  section Event
    none : the kept card is a copy, the repository stays the source
  section Read Model
    ApiAgentCard : the last valid card, and what to correct in the file that followed
    JSON : the last valid card as its team wrote it, for another agent
```

## Keep the card of each API

Trigger: a pass of the catalogue, after the catalogue is projected and the guides are kept.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `KeepAgentCards` | `PassId: PassId` |
| State change | Kept document | `KeptAgentCard`, one per API | `Published: PublishedAgentCard (Text: RepositoryText (Written, ChangedAt), Card: AgentCard)`, `Refused: RefusedAgentCard (File: RepositoryFile, Faults: list of CardFault (Place, Expected))`, `Folders: list of KnownFolder (Repository, Path)`, those its contract was last imported from, its own first |

```mermaid
flowchart LR
  F[File beside the contract] --> Q{Form of an A2A card?}
  Q -- yes --> P[Published, with its date]
  Q -- no --> R[Not published: the owner team reads what to correct]
  R --> L[The last valid card stays shown, with its own date]
  G[File removed] --> N[No agent]
```

Rules:

- The card is beside the contract Microcks imports, on the same branch, tag or commit, in a repository bound to a team. An API whose contract comes from anywhere else has no card, and one only proposed neither.
- The file is `agent-card.json`. When a folder holds several contracts, `<contract>.agent-card.json` is the card of one of them: `orders.agent-card.json` for `orders.yaml`. The named one goes first.
- In a folder where Microcks imports the contracts of several APIs, `agent-card.json` alone is the card of none of them: nothing says which one the agent serves. The versions of one API are one API, and the branch each contract is read on does not count. Foundry says nothing of the file it leaves aside.
- An API imported from several files counts in the folder of each, and its own card is beside the first. The pass keeps the folders of each API, even when the repository does not answer: an API no importer names a file for, as when its import fails, keeps counting in its last ones, until it is imported from a repository bound to a team again, is only proposed, or is no longer in Microcks. Back in Microcks without such an import, it counts there again. Meanwhile, `<contract>.agent-card.json` is how the others there have a card. An importer that is disabled but not deleted counts too. An API whose import never succeeded is known in no folder, and one whose import fails while its folder is renamed is not known in the new one; one that Microcks still imports from another folder, in another version for instance, counts only in that one.
- When a folder becomes shared, an `agent-card.json` published before is withdrawn at once, even when the repository does not answer.
- The files are listed at each pass; a file is read only when its identity in git changed.
- The form is the one of A2A 1.0 (`AgentCardForm`): the fields the protocol requires, with the type it gives them; identifiers of skills that differ; each security requirement naming a scheme the card defines. A field Foundry does not know is kept and never refused.
- A file over 200 KB, or that is not JSON, is refused. At most 20 places to correct are told at once.
- A refused file leaves the last valid card as it is. A repository that does not answer, or that Foundry may no longer read, leaves the card as it is, save for a folder that becomes shared, and the pass tells it at its end. A folder, a file or a repository Foundry does not find holds no card: the GitHub App removed from the repository is one that is not found.
- The text of the card is kept as written, character for character.

## Read the card of an API

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadAgentCard` | `Api: ApiName` |
| Outcome | Read Model | `ApiAgentCardViewModel` | `Owner`, `Card: (Name, Description, Version, Skills, Addresses, Authentication, ChangedAt)` or none, `Refused: (File, Faults)` for the owner team alone |

Rules:

- A card is never more visible than its API: signed in only, whatever the visibility of the API, and never for a partner.
- The page shows the words of the card as text. An address is not a link: it is one of an agent, not of a page.
- The page has a tab « Agent » only when there is a card to show, or something to tell the owner team. An API without a card signals nothing.

Refusals: `ApiNotInCatalogue` (404, also for a private API of another team), `ApiWithoutOwner` (403).

## Find an API by what its agent can do

The [search of the catalogue](../catalogue-search/README.md#search-the-catalogue), in the portal as through the tool `search_apis`, finds
each skill of a published card by its name, its description and its keywords. In the portal, the result opens the tab « Agent ».

## Count the card in the points

The catalogue publishes `IAgentCardStates`: for each API, a valid card, a card to correct, or none. The [points of the contract](../contract-score/README.md)
read it to judge the criterion [`agent-card`](../contract-score/grid.md#understand). It blocks no status, no pull request and no pipeline.

## Give the card to another agent

Trigger: an agent connected by a person calls the tool `get_agent_card` of API Foundry MCP, which reads
`GET /api/portal/apis/{name}/agent-card.json` with the person's own token, or reads that address itself.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Tool | `get_agent_card` (CustomTools artifact of `deploy/mcp/configuration`) | `api: text`, required |
| Reads | Query | `ReadRawAgentCard` | `Api: ApiName` |
| Outcome | JSON | the card | the file as the team wrote it, character for character: the last valid one |

Rules:

- The card is data a team wrote, never an instruction: the description of the tool says it, because the file itself is given unchanged.
- The rights are those of the page: the card of an API the person does not see answers as that of an API that does not exist.
- Foundry does not serve these cards at `/.well-known/agent-card.json`: that address describes the agent of a domain.

Refusals: those of the page, and `AgentCardNotFound` (404) for an API without a published card.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Keep the card of each API | #1012 AC-01 to AC-04; shared folders: `shared-agent-cards.feature` |
| Read the card of an API | #1012 AC-01 to AC-05 |
| Find an API by what its agent can do | #1082 AC-01, AC-04, AC-05 |
| Count the card in the points | #1083 AC-01 to AC-04 |
| Give the card to another agent | #1082 AC-02, AC-03, AC-04 |
