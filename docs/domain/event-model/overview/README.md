# The overview

The first screen of a team in Foundry's own page: what waits for a decision, the contracts, the coverage, the deliveries and the latest decisions of the team space. The page around it lets the person choose the language and the colours.

Contexts: Proposal and decision (`SummarizeOpenProposals`, which reads every proposal of a team space through `IProposalRepository.AllIn`, P-I4) and the entry point. PRD: E5.6, §11 Langues, §19.

## The page

Foundry's page (§19 « Foundry autonome ») opens on the [catalogue](../api-catalogue/README.md), once the first launch is done; the overview is the first entry of the menu of the team. The top bar names the team space and holds a search that opens a screen or an API of Microcks (in Generate, chosen), reached with ⌘K or Ctrl+K; the account of the person, which holds the language and the colours, sits at its right. The [menu of the team](../portal-navigation/README.md#move-between-the-screens-of-a-team) is on its left, each entry with the figure the page already read (examples to review, audit findings, divergences), above the Connections panel: Microcks connected, skipped (« Connect » reopens the first launch) or not answering; the repository the first launch recorded; whether traffic has come. A link `#<screen>` (`#generate`, `#sources`) opens that screen. The [top bar](../portal-navigation/README.md) is the same on every page.

## The zones

Read only (PRD §19, Vue d'ensemble). A zone without data shows its empty state, never invented figures.

| Zone | Shows | Read from |
| --- | --- | --- |
| 1 Waiting for your decision | examples to review; divergences to judge | `SummarizeOpenProposals.PendingItems`; the [follow-up of the divergences](../divergence-follow-up/README.md) |
| 2 Traffic listener | always « Not receiving » | nothing yet, even when traffic has come |
| 3 Contracts | the APIs imported in Microcks | `ListImportedApis` |
| 4 Open divergences | always empty | nothing yet; zone 1 counts them |
| 5 How proposals were built | share of values set by algorithms and by AI | `SummarizeOpenProposals.Values`, `AiValues` |
| 6 Contract vs traffic | the findings of the contracts some call reached | [contract coverage by traffic](../contract-traffic-coverage/README.md) |
| 7 Coverage by technique | the coverage of the proposal open in the page | [coverage](../coverage/README.md) |
| 8 Deliveries | the pull requests and the archives delivered | `ListDecisions`; the contract changes for their pull requests |
| 9 Decision log | the latest decisions, who, what, when | `ListDecisions` |

The main column also lists the [proposed contracts](../proposed-contracts/README.md), the [notices to the consumers](../consumer-notices/README.md) and the [delivered examples](../delivered-examples/README.md).

## Summarize the open proposals

Trigger: the overview opens.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `SummarizeOpenProposals` | `TeamSpaceId: TeamSpaceId` |
| State change | — | none | — |
| Outcome | Read Model | `OpenProposalsSummary` | `OpenProposals: number`, `PendingItems: number`, `Values: number`, `AiValues: number` |

Rules: only the proposals of that team space (P-I4); a proposal counts while it is not approved; `PendingItems` sums their items awaiting a decision, `Values` the values their items trace (E1.8), `AiValues` those of them an AI set (E4.4).

Observed: `OpenProposalsSummary.PendingItems` (zone 1), `OpenProposalsSummary.Values` and `AiValues` (zone 5).

## Choose the language and the colours

Trigger: Foundry's own page (`index.html`) opens, or the person picks a language or colours in their account, in the top bar.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | — | the shell (`webui/src/shell/`) | the language chosen, else the browser's (English or French, English otherwise); the colours chosen, else the system's |
| State change | — | each choice is remembered in the browser (`localStorage['foundry.language']`, `localStorage['foundry.theme']`: `paper` or `deep-ink`) | — |
| Then | — | attributes `lang` and `theme` on the element; `lang` and `data-theme` on the page | — |
| Then | Query | `GET /api/messages` | `Accept-Language`: the element's `lang` |
| Outcome | Display | `UiMessages`; Paper or Deep Ink | `Language`, `Messages` |

Rules: the shell runs before the element's module, so the element starts with its language and asks for its labels once; a change of language is one more request. The colours are the person's choice, else the system's (`prefers-color-scheme: dark` gives Deep Ink), followed while nothing is chosen. Storage refused or missing (private window, blocked site data): the choice lasts until the page is closed. The element shows the choices the shell gives it (`element.account`) and tells it the one made; given none, as inside Microcks, it offers none.

Observed: Paper on a light system; Deep Ink chosen, then French: the element's `theme` and `lang` follow, after a reload both are kept with one request for the labels; on a dark system and no choice, Deep Ink.

## Traceability

| Issue | Acceptance criterion | Slice |
| --- | --- | --- |
| #63 | AC-01 (FR-506), the overview | The zones, Summarize the open proposals |
| #63 | AC-03 Langue (NFR-008), revised by the PO on 2026-12-04 | Choose the language and the colours |
| #1162 | AC-03, AC-04 | Choose the language and the colours |
