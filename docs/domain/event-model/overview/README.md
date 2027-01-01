# The overview

The first screen of a team in Foundry's own page: what waits for the team, the deliveries and the latest decisions of the team space. The page around it lets the person choose the language and the colours.

Contexts: Proposal and decision (`SummarizeOpenProposals`, which reads every proposal of a team space through `IProposalRepository.AllIn`, P-I4) and the entry point. PRD: E5.6, §11 Langues, §19.

## The page

Foundry's page (§19 « Foundry autonome ») opens on the [catalogue](../api-catalogue/README.md), once the first launch is done; the overview is the first entry of the menu of the team. The top bar names the team space and holds a search that opens a screen or an API of Microcks (in Generate, chosen), reached with ⌘K or Ctrl+K; the account of the person, which holds the language and the colours, sits at its right. The [menu of the team](../portal-navigation/README.md#move-between-the-screens-of-a-team) is on its left, each entry with the figure the page already read (examples to review, audit findings, divergences), above the Connections panel: Microcks connected, skipped (« Connect » reopens the first launch) or not answering; the repository the first launch recorded; whether traffic has come. A link `#<screen>` (`#generate`, `#sources`) opens that screen. The [top bar](../portal-navigation/README.md) is the same on every page.

## Begin with what waits

Read only (PRD §19, Vue d'ensemble). Trigger: a member opens the overview. The first zone says in one sentence what waits for the team, with one main action at most:

| What was read | The sentence | The action |
| --- | --- | --- |
| findings on the contracts | « 11 findings to handle », their number by level, then each type with its number | « See the findings » opens [Quality](../contract-audit/README.md); a type opens it filtered on that type |
| no finding, but examples to review, proposed contracts to decide or changes agents propose | « No finding to handle », and what else waits | none |
| nothing left | « Nothing is waiting: no finding to handle, no example to review. » | none |
| no contract audited yet | « No contract audited yet » | « Audit contracts » opens Quality |
| a part that could not be read, and no finding elsewhere | « Some findings could not be read this time » | « Open Quality », which says which |

Rules:

- The findings are those « Quality » lists, of every type (audit, agents, traffic), counted as beside its entry of the menu: a divergence the team ignores counts nowhere.
- « Nothing is waiting » is never said before every part was read, nor when one could not be.
- The examples to review come with the share of their proposals' values an AI set (E4.4).
- The type chosen is a way in, not a setting: « Quality » opened from the menu shows every finding.

Below, a zone comes only when it has something to say, or when it could not be read, and says so:

| Zone | Shows | Read from |
| --- | --- | --- |
| Changes agents propose | the exact changes of the contracts of its APIs that agents ask for, who asks and why, to accept or to reject; the decided ones, folded | [evolutions of a contract](../contract-evolutions/README.md) |
| Changes your agents asked for | what became of the changes its own agents proposed to other teams | [evolutions of a contract](../contract-evolutions/README.md#follow-what-its-agents-proposed) |
| Proposed contracts | the contracts deduced from the traffic | [proposed contracts](../proposed-contracts/README.md) |
| Notices to consumers | the proposed versions that break what the team calls | [notices to the consumers](../consumer-notices/README.md) |
| Coverage by operation, by technique | the coverage of the proposal open in the page | [coverage](../coverage/README.md) |

What the team delivered and decided closes the page, with its empty state: the [delivered examples](../delivered-examples/README.md), the pull requests and archives (`ListDecisions`, the contract changes), the latest decisions (`ListDecisions`).

The coverage of the contracts by their traffic is read in « Quality », tab « Traffic coverage »; how the divergences are followed up, in the Settings.

Observed: Inès of payments-team reads « 11 findings to handle », chooses « Agents 3 »: Quality opens, « Agents 3 » pressed.

## Summarize the open proposals

Trigger: the overview opens.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `SummarizeOpenProposals` | `TeamSpaceId: TeamSpaceId` |
| State change | — | none | — |
| Outcome | Read Model | `OpenProposalsSummary` | `OpenProposals: number`, `PendingItems: number`, `Values: number`, `AiValues: number` |

Rules: only the proposals of that team space (P-I4); a proposal counts while it is not approved; `PendingItems` sums their items awaiting a decision, `Values` the values their items trace (E1.8), `AiValues` those of them an AI set (E4.4).

Observed: `OpenProposalsSummary.PendingItems`, and the share of `AiValues` in `Values`, in the first zone.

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
| #63 | AC-01 (FR-506), the overview | Begin with what waits, Summarize the open proposals |
| #63 | AC-03 Langue (NFR-008), revised by the PO on 2026-12-04 | Choose the language and the colours |
| #1165 | AC-01, AC-02, AC-03 | Begin with what waits |
| #1162 | AC-03, AC-04 | Choose the language and the colours |
