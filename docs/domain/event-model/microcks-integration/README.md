# Foundry inside Microcks

> **Not available yet.** Microcks cannot load a module from another application, so Foundry cannot be opened from Microcks, and there is nothing to install or configure in Microcks. Use Foundry standalone, on its own page.

| | Standalone | Inside Microcks |
| --- | --- | --- |
| State | **Works today** | **Planned**: waits for Microcks to load modules |
| Address | Foundry's own page | an entry « Foundry » in Microcks' navigation |
| Sign-in | Foundry's own ([deployment](../../../architecture/deployment.md)) | the Microcks session, no second login |
| Language and colours | chosen in Foundry's top bar | those of Microcks |
| Described in | [Standalone, today](#standalone-today) | [Inside Microcks, planned](#inside-microcks-planned) |

Both use the same web component, `<microcks-foundry>`. Foundry's half of the integration is written and tested; the half that Microcks must provide does not exist.

Contexts: Proposal and decision (`SummarizeOpenProposals`, which reads every proposal of a team space through `IProposalRepository.AllIn`, P-I4) and the entry point. PRD: E5.6, §11 Langues, §19.

## Standalone, today

Foundry's page (§19 « Foundry autonome ») opens on the overview, once the first launch is done. Its top bar names the team space and holds a search that opens a screen or an API of Microcks (in Generate, chosen), reached with ⌘K or Ctrl+K; the Foundry shell's language picker and colours button sit at its right. Its screens are listed on its left, grouped as the mock-up groups them (Build, Check, Configure, Administration), each with the figure the page already read (examples to review, audit findings, divergences), above the Connections panel: Microcks connected, skipped (« Connect » reopens the first launch) or not answering; the repository the first launch recorded; whether traffic has come. A link `#<screen>` (`#generate`, `#sources`) opens that screen. The pages of the portal have [their own top bar](../portal-navigation/README.md).

### The overview

The first screen (PRD §19, Vue d'ensemble, mock-up `docs/ui/FoundryModule.png`), read only. A zone without data shows its empty state, never invented figures.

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

### Summarize the open proposals

Trigger: the overview opens.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `SummarizeOpenProposals` | `TeamSpaceId: TeamSpaceId` |
| State change | — | none | — |
| Outcome | Read Model | `OpenProposalsSummary` | `OpenProposals: number`, `PendingItems: number`, `Values: number`, `AiValues: number` |

Rules: only the proposals of that team space (P-I4); a proposal counts while it is not approved; `PendingItems` sums their items awaiting a decision, `Values` the values their items trace (E1.8), `AiValues` those of them an AI set (E4.4).

Observed: `OpenProposalsSummary.PendingItems` (zone 1), `OpenProposalsSummary.Values` and `AiValues` (zone 5).

### Choose the language and the colours standalone

Trigger: Foundry's own page (`index.html`, no `host`) opens, or the person picks a language or colours in the Foundry shell, the bar above the element.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | — | the shell (`webui/src/shell/`) | the language chosen, else the browser's (English or French, English otherwise); the colours chosen, else the system's |
| State change | — | each choice is remembered in the browser (`localStorage['foundry.language']`, `localStorage['foundry.theme']`: `paper` or `deep-ink`) | — |
| Then | — | attributes `lang` and `theme` on the element; `lang` and `data-theme` on the page | — |
| Then | Query | `GET /api/messages` | `Accept-Language`: the element's `lang` |
| Outcome | Display | `UiMessages`; Paper or Deep Ink | `Language`, `Messages` |

Rules: the shell runs before the element's module, so the element starts with its language and asks for its labels once; a change of language is one more request. The colours are the person's choice, else the system's (`prefers-color-scheme: dark` gives Deep Ink), followed while nothing is chosen. The shell names its pickers in English or French, in the language chosen, styled with the `--foundry-*` tokens. Storage refused or missing (private window, blocked site data): the choice lasts until the page is closed. The element offers no choice of its own.

Observed: Paper on a light system; Deep Ink chosen, then French: the element's `theme` and `lang` follow, after a reload both are kept (`#theme` = `deep-ink`, `#language` = `fr`, page background `#263140`) with one request for the labels; no `#language` nor `#theme` inside the element; on a dark system and no choice, Deep Ink.

## Inside Microcks, planned

**None of this can be seen in Microcks today.** This part says how Foundry will behave once a page of Microcks mounts the element with `base` and `host="microcks"`. The element will open on the same overview, its screens as tabs, without groups, search nor Connections panel.

### Host contract

What the page of Microcks will have to give the element, and what the element already does with it.

| Concern | The host gives | The element does |
| --- | --- | --- |
| Address of Foundry | attribute `base` (`https://foundry.example.com`) | prefixes every call with it |
| Host | attribute `host="microcks"`, as the mock-up writes the element | opens on the overview; reads Microcks' session |
| Session (PRD H12) | property `session`: a function answering the person's access token (a promise of it is fine); without it and with `host="microcks"`, Microcks' keycloak-js instance `window.keycloak` | sends `Authorization: Bearer <token>` on every call, after `updateToken` when the host offers it; never redirects to a login page. Without either (stand-alone), the browser's own Foundry session cookie |
| Theme (E5.6) | Microcks v2: `data-theme="dark"` or `data-theme="light"` on `<html>` (key `microcks-theme`); Microcks 1.x: class `dark` on `body` | adopts its theme sheet (`theme/foundry-theme.css`, inlined in the module, never a file of its own) into the host document: `--foundry-*` custom properties only, Paper by default, Deep Ink under `<html data-theme="dark">` (drawn on Microcks v2's own surfaces `--surface`, `--border`, `--text`…) or `.dark`; its shadow styles read only these properties, so a switch repaints at once, without reload |
| Downloads | nothing | inside a host, a download link (archive) is fetched with the bearer token and saved from a Blob under the name of `Content-Disposition`: the person neither leaves the host nor signs in again |
| Language (NFR-008, PO 2026-12-04) | its page's `<html lang>` (Microcks v2 has no language setting of its own: `<html lang="en">`) | speaks its own `lang` attribute when a host sets one, else that language, else the browser's preferred one; follows a change of either without reload; never writes its own `lang` attribute (marks its content instead); offers no language choice, and a choice made standalone in the Foundry shell is ignored |
| Colour choice (E5.6, PO 2026-12-04) | its theme (above) | offers no colour choice; a choice made standalone is ignored |

Foundry's side, already in place:

- The module is a public static file (`/component/*`, code without data).
- The HTTP endpoints accept the bearer tokens of the realm Microcks signs in with (`FOUNDRY_OIDC_AUTH_SERVER_URL` = Microcks' realm), only when their `aud` claim names Foundry (`FOUNDRY_OIDC_AUDIENCE`, default `microcks-foundry`): a token issued for another client of the realm is refused (`401`). The realm therefore gives Microcks' UI client `microcks-app-js` two mappers: an *Audience* mapper adding `microcks-foundry` to its access tokens, and a *Group Membership* mapper writing the `groups` claim of [team space](../team-space/README.md) (full path off). The instance names that client in `FOUNDRY_OIDC_PERSON_CLIENTS`: without it, nobody administers Foundry from Microcks, nor reviews a proposal, nor manages their personal tokens or asks to join a space there.
- Foundry answers the cross-origin calls of the exact origins listed in `FOUNDRY_HOST_ORIGINS` (comma-separated, no `*`, no regular expression), without credentials (a bearer token, never a cookie), and exposes `Content-Disposition`. Unset, no other origin may call it.

### Open Foundry from Microcks

Trigger: a person signed in to Microcks opens « Foundry » in Microcks' navigation (this entry does not exist yet).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveTeamSettings`, `ListDecisions`, `ListImportedApis`, `SummarizeOpenProposals` | the caller's `TeamSpaceId`, resolved from the host's bearer token |
| State change | — | none | — |
| Outcome | Read Model | `Overview` | see [The overview](#the-overview) |

Refusal: a token Foundry does not trust (another realm, another audience, expired and not renewed) is answered `401`; the element shows the refusal and never opens a login page inside Microcks.

Expected: the overview shows the team space of the token (`payments-team`); no login page, no request to Foundry without `Authorization`.

### Follow the host theme

Trigger: the person switches Microcks between light and dark.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Host event | Microcks v2's `<html data-theme>` switched between `light` and `dark` (Microcks 1.x: class `dark` on `body`) | — |
| State change | — | none: CSS custom properties `--foundry-*` change by inheritance | — |
| Outcome | Display | Paper or Deep Ink | `--foundry-page`, `--foundry-surface`, `--foundry-ink`, `--foundry-muted`, `--foundry-line`, `--foundry-primary`… |

Rule: inside Microcks, Deep Ink applies under Microcks v2's `<html data-theme="dark">` or Microcks 1.x's `body.dark`, Paper under `data-theme="light"` or no marker. The element defines no colour of its own outside these properties, and its fallbacks are the Paper values.

Expected: the element's background and text colours are Deep Ink's less than 1 s after the switch, with no navigation.

### Speak the host's language

Trigger: the element is mounted inside Microcks, or Microcks' page changes its `<html lang>`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `GET /api/messages` | `Accept-Language`: the host page's `lang`, else the browser's preferred language |
| State change | — | none | — |
| Outcome | Read Model | `UiMessages` | `Language`, `Messages` |

Rule: the element's language is, in this order, its own `lang` attribute (set by the Foundry shell or by a host), else the host page's `<html lang>` (how Microcks gives its language when it has one), else the browser's, else English; the server resolves it with the shared kernel's `Language` (French or English, English otherwise). The element follows each change of its `lang` attribute and, inside Microcks, of the page's `<html lang>`, without reload; a language already asked for is not asked again. It never writes its own `lang` attribute, which is its host's: it marks the language on its content (`.foundry[lang]`). Inside Microcks no shell runs, so what the person chose standalone (`foundry.language`, `foundry.theme`) is not read, and the element shows no choice.

Expected: Microcks' page with `<html lang="fr">`: the element's content has `lang="fr"`, its labels are French, `#language` and `#theme` are absent; `<html lang>` back to `en`: English labels, no reload, one request for the labels.

## Traceability

| Issue | Acceptance criterion | Slice |
| --- | --- | --- |
| #63 | AC-01 Accès depuis Microcks (FR-506) | Open Foundry from Microcks, Summarize the open proposals, The overview |
| #63 | AC-02 Thème suivi (FR-506) | Follow the host theme |
| #63 | AC-03 Langue (NFR-008), revised by the PO on 2026-12-04 | Speak the host's language, Choose the language and the colours standalone |
