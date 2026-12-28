# Guides of an API

A team explains how to use its API in guides it writes in Markdown, in a folder `guides/` beside the contract of the API in its
repository, reviewed there in a pull request. The page of the API lists them in the order of the names of their files and shows the one
chosen, with the team that wrote it, the date of its last change, and that neither Microcks nor the traffic verified it. Foundry only
reads the repository, with the rights it has there already, and never writes a guide (PRD of the portal, §12, « Pages libres »).

Context: [Catalogue](../catalogue.md). Reads Test design (`IDesignOwnedApis`).

```mermaid
timeline
  title Guides of an API
  section Command
    KeepApiGuides : a pass of the catalogue keeps the guides that changed
  section Event
    none : the kept guides are a copy, the repository stays the source
  section Read Model
    ApiGuides : the guides of an API, and what was left out of them
    ApiGuide : one guide, its Markdown as written
```

## Keep the guides of each API

Trigger: a pass of the catalogue, after the catalogue is projected.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `KeepApiGuides` | `PassId: PassId` |
| State change | Kept document | `ApiGuides`, one per API | `Guides: list of ApiGuide (File: GuideFile (Name, Content: identity in git and size), Text: GuideText (Written, ChangedAt))`, `LeftOut: GuidesLeftOut (TooLong: list of GuideFile, TooMany: number)` |

Rules:

- The folder is `guides`, beside the contract Microcks imports, on the same branch, tag or commit, in a repository bound to a team. An API whose contract comes from anywhere else has no guide, and one only proposed neither.
- A guide is a file of that folder whose name ends in `.md`; its folders are not read.
- The files are listed at each pass; only those whose identity in git changed are read, with the date of the last commit that changed them.
- At most 50 guides per API, the first by name, and 200 KB per guide. The others are left out.
- The title of a guide is its first heading outside a block of code, else the name of its file without `.md`.
- A repository that does not answer, or that Foundry may no longer read, leaves the last guides of its APIs as they are; those read before it stopped are kept, those of the others are read, and the pass tells it at its end. A folder, a file or a repository Foundry does not find holds no guide.
- APIs whose contracts are in the same folder share its guides: each page shows them to whoever sees its API, a private one beside a public one included. A guide for one of them alone goes with its contract in a folder of its own.
- The document that cannot be read again counts as no guide: the next pass reads the repository.

## Read the guides of an API

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiGuides` | `Api: ApiName` |
| Outcome | Read Model | `ApiGuidesViewModel` | `Owner`, `Guides: list of (Name, Title, ChangedAt)`, `LeftOut` for the owner team alone |
| Trigger | Query | `ReadApiGuide` | `Api: ApiName`, `Guide: the name of its file` |
| Outcome | Read Model | `ApiGuideViewModel` | `Owner`, `Guide: (Name, Title, ChangedAt)`, `Text` |

Rules:

- A guide is never more visible than its API: signed in only, whatever the visibility of the API, and never for a partner.
- Foundry gives the Markdown as the team wrote it, and trusts none of it: the page shows its HTML as text, opens a link only to another site or a mail, and shows the alternative text of an image in its place, so that reading a guide runs nothing and asks nothing of another site.
- The page has a tab « Guides » only when there is a guide to read, or something to tell the owner team.

Refusals: `ApiNotInCatalogue` (404, also for a private API of another team), `ApiWithoutOwner` (403), `ApiGuideNotFound` (404).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Keep the guides of each API | #1028 AC-01, AC-03, AC-05 |
| Read the guides of an API | #1028 AC-01 to AC-05 |
