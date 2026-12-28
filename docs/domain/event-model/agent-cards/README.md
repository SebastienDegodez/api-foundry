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
```

## Keep the card of each API

Trigger: a pass of the catalogue, after the catalogue is projected and the guides are kept.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `KeepAgentCards` | `PassId: PassId` |
| State change | Kept document | `KeptAgentCard`, one per API | `Published: PublishedAgentCard (Text: RepositoryText (Written, ChangedAt), Card: AgentCard)`, `Refused: RefusedAgentCard (File: RepositoryFile, Faults: list of CardFault (Place, Expected))` |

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
- The files are listed at each pass; a file is read only when its identity in git changed.
- The form is the one of A2A 1.0 (`AgentCardForm`): the fields the protocol requires, with the type it gives them; identifiers of skills that differ; each security requirement naming a scheme the card defines. A field Foundry does not know is kept and never refused.
- A file over 200 KB, or that is not JSON, is refused. At most 20 places to correct are told at once.
- A refused file leaves the last valid card as it is. A repository that does not answer, or that Foundry may no longer read, leaves everything as it is, and the pass tells it at its end. A folder, a file or a repository Foundry does not find holds no card: the GitHub App removed from the repository is one that is not found.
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

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Keep the card of each API | #1012 AC-01 to AC-04 |
| Read the card of an API | #1012 AC-01 to AC-05 |
