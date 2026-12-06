# Foundry inside Microcks

The web component `<microcks-foundry>` opens from the navigation of Microcks, inside Microcks' page: it works with the session the person already has in Microcks, follows Microcks' theme, Paper or Deep Ink, and speaks Microcks' language (E5.6 = FR-506, §11 Langues = NFR-008, PO answer H12 of 2026-11-15). The element itself never offers a language or colour choice (PO decisions of 2026-12-04, which replace the answer H11 of 2026-11-15 « the person's preference, even inside Microcks »; PRD §14 still states H11 until its owner updates it). Standalone, with no Microcks around it, the Foundry shell, the page around the element (`index.html`), owns both choices and passes them to the element through its `lang` and `theme` attributes; inside Microcks, the element inherits both from Microcks.

Contexts: Proposal and decision gains one query, `SummarizeOpenProposals` (what waits for a decision over every proposal of a team space not yet approved), and its repository reads every proposal of a team space (`ProposalRepository.allIn`, P-I4). The rest belongs to the entry point `Foundry.Api` (the web component, its Microcks extension and the HTTP resources), which reads what existing queries answer: `RetrieveTeamSettings` ([team space](../team-space/README.md)), `ListDecisions` ([decision journal](../decision-journal/README.md)), `ListImportedApis` ([contracts imported in Microcks](../microcks-contracts/README.md)), `RetrieveProposal` and `DownloadExamplesArchive` ([proposal review](../proposal-review/README.md)). PRD: E5.6, §11 Langues, §19 Vue d'ensemble (intégrée à Microcks). Tested against Microcks 1.16.0 (uber JVM image) and Keycloak 26.2.5.

```mermaid
timeline
  title Foundry inside Microcks
  section Host (Microcks)
    Navigation entry : mounts the element with Foundry's address
    Session : keycloak-js, the person's access token
    Theme : body.dark or data-theme dark (Deep Ink), else Paper
    Language : html lang
  section Element
    Bearer token on every call : no login of its own
    Theme tokens : --foundry-* custom properties
    Language : the host's, no language or colour picker
  section Read Model
    Overview : zones 1 to 9 of §19
```

## Host contract

What a host page gives the element, and what the element takes from it. Microcks has no extension point that loads a module from another application: Foundry ships its own Microcks extension, `component/microcks-extension.js` ([Install the Microcks extension](#install-the-microcks-extension)), which adds the « Foundry » navigation entry, loads `component/microcks-foundry.js` from Foundry and mounts the element with `base` and `host="microcks"`.

| Concern | The host gives | The element does |
| --- | --- | --- |
| Address of Foundry | attribute `base` (`https://foundry.example.com`) | prefixes every call with it |
| Host | attribute `host="microcks"`, as the mock-up writes the element | opens on the overview; reads Microcks' session |
| Session (PRD H12) | property `session`: a function answering the person's access token (a promise of it is fine); without it and with `host="microcks"`, Microcks' keycloak-js instance `window.keycloak` | sends `Authorization: Bearer <token>` on every call, after `updateToken` when the host offers it; never redirects to a login page. Without either (stand-alone), the browser's own Foundry session cookie |
| Theme (E5.6) | Microcks v2: `data-theme="dark"` or `data-theme="light"` on `<html>` (key `microcks-theme`); Microcks 1.x: class `dark` on `body` | adopts its theme sheet (`theme/foundry-theme.css`, inlined in the module, never a file of its own) into the host document: `--foundry-*` custom properties only, Paper by default, Deep Ink under `<html data-theme="dark">` (drawn on Microcks v2's own surfaces `--surface`, `--border`, `--text`…) or `.dark`; its shadow styles read only these properties, so a switch repaints at once, without reload |
| Downloads | nothing | inside a host, a download link (archive) is fetched with the bearer token and saved from a Blob under the name of `Content-Disposition`: the person neither leaves the host nor signs in again |
| Language (NFR-008, PO 2026-12-04) | its page's `<html lang>` (Microcks v2 has no language setting of its own: `<html lang="en">`) | speaks its own `lang` attribute when a host sets one, else that language, else the browser's preferred one; follows a change of either without reload; never writes its own `lang` attribute (marks its content instead); offers no language choice, and a choice made standalone in the Foundry shell is ignored |
| Colour choice (E5.6, PO 2026-12-04) | its theme (above) | offers no colour choice; a choice made standalone is ignored |

Without a host (stand-alone, §19 « Foundry autonome », zones 1 and 2), the element also opens on the overview, once the first launch is done. Its top bar names the team space and holds a search that opens a screen or an API of Microcks (in Generate, chosen), reached with ⌘K or Ctrl+K; the Foundry shell's language and colour pickers sit at its right. Its screens are listed on its left, grouped as the mock-up groups them (Build, Check, Configure, Administration), each with the figure the page already read (examples to review, audit findings, divergences), above the Connections panel: Microcks connected, skipped (« Connect » reopens the first launch) or not answering; the repository the first launch recorded; whether traffic has come. A link `#<screen>` (`#generate`, `#sources`) opens that screen. Inside Microcks the same entries are tabs, without groups, search nor panel.

Foundry's side of the contract:

- The module and the Microcks extension are public static files (`/component/*`, code without data).
- The HTTP resources accept the bearer tokens of the realm Microcks signs in with (`quarkus.oidc.auth-server-url` = Microcks' realm), only when their `aud` claim names Foundry (`quarkus.oidc.token.audience`, `FOUNDRY_OIDC_AUDIENCE`, default `microcks-foundry`): a token issued for another client of the realm is refused (`401`). The realm therefore gives Microcks' UI client `microcks-app-js` two mappers: an *Audience* mapper adding `microcks-foundry` to its access tokens, and a *Group Membership* mapper writing the `groups` claim of [team space](../team-space/README.md) (full path off).
- Foundry answers the cross-origin calls of the exact origins listed in `FOUNDRY_HOST_ORIGINS` (comma-separated, no `*`, no regular expression), without credentials (a bearer token, never a cookie), and exposes `Content-Disposition`. Unset, no other origin may call it.

## Install the Microcks extension

Microcks' page must load one script from Foundry, after its own: `<script type="module" src="https://foundry.example.com/component/microcks-extension.js"></script>`. Either:

- a reverse proxy in front of Microcks rewrites its `index.html` (NGINX: `sub_filter '</body>' '<script type="module" src="https://foundry.example.com/component/microcks-extension.js"></script></body>'; sub_filter_once on;`), or
- a Microcks image built `FROM` the official one replaces its `index.html` with one that names the script.

If Microcks is served with a Content Security Policy, it must allow Foundry's origin for scripts and calls: `Content-Security-Policy: script-src 'self' https://foundry.example.com; connect-src 'self' https://foundry.example.com <Keycloak origin>`. `style-src` must keep `'unsafe-inline'`: the element's shadow styles are inline.

Then set `FOUNDRY_HOST_ORIGINS` to Microcks' origin, point Foundry's OIDC at Microcks' realm and add the two mappers above. The extension derives Foundry's address from its own URL, adds the entry each time Microcks draws its navigation, and gives the content area back to Microcks when another entry is clicked.

## Open Foundry from Microcks

Trigger: a person signed in to Microcks opens « Foundry » in Microcks' navigation.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveTeamSettings`, `ListDecisions`, `ListImportedApis`, `SummarizeOpenProposals` | the caller's `TeamSpaceId`, resolved from the host's bearer token |
| State change | — | none | — |
| Outcome | Read Model | `Overview` | see [The overview](#the-overview) |

Refusal: a token Foundry does not trust (another realm, another audience, expired and not renewed) is answered `401`; the element shows the refusal and never opens a login page inside Microcks.

Observed: the overview shows the team space of the token (`payments-team`); no login page, no request to Foundry without `Authorization`.

## Summarize the open proposals

Trigger: the overview opens, also after a reload of Microcks' page.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `SummarizeOpenProposals` | `TeamSpaceId: TeamSpaceId` |
| State change | — | none | — |
| Outcome | Read Model | `OpenProposalsSummary` | `OpenProposals: number`, `PendingItems: number`, `Values: number` |

Rules: only the proposals of that team space (P-I4); a proposal counts while it is not approved; `PendingItems` sums their items awaiting a decision, `Values` the values their items trace (E1.8). AI is no value source yet, so every traced value is set by an algorithm (zone 5).

Observed: `OpenProposalsSummary.PendingItems` (zone 1), `OpenProposalsSummary.Values` (zone 5).

## Follow the host theme

Trigger: the person switches Microcks between light and dark.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Host event | Microcks v2's `<html data-theme>` switched between `light` and `dark` (Microcks 1.x: class `dark` on `body`) | — |
| State change | — | none: CSS custom properties `--foundry-*` change by inheritance | — |
| Outcome | Display | Paper or Deep Ink | `--foundry-page`, `--foundry-surface`, `--foundry-ink`, `--foundry-muted`, `--foundry-line`, `--foundry-primary`… |

Rule: inside Microcks, Deep Ink applies under Microcks v2's `<html data-theme="dark">` or Microcks 1.x's `body.dark`, Paper under `data-theme="light"` or no marker. Standalone, Foundry's own page sets `<html data-theme="deep-ink">` (or `paper`), never read from a host. The element defines no colour of its own outside these properties, and its fallbacks are the Paper values.

Observed: the element's background and text colours are Deep Ink's less than 1 s after the switch, with no navigation.

## Speak the host's language

Trigger: the element is mounted inside Microcks, or Microcks' page changes its `<html lang>`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `GET /api/messages` | `Accept-Language`: the host page's `lang`, else the browser's preferred language |
| State change | — | none | — |
| Outcome | Read Model | `UiMessages` | `Language`, `Messages` |

Rule: the element's language is, in this order, its own `lang` attribute (set by the Foundry shell or by a host), else the host page's `<html lang>` (how Microcks gives its language when it has one), else the browser's, else English; the server resolves it with the shared kernel's `Language` (French or English, English otherwise). The element follows each change of its `lang` attribute and, inside Microcks, of the page's `<html lang>`, without reload; a language already asked for is not asked again. It never writes its own `lang` attribute, which is its host's: it marks the language on its content (`.foundry[lang]`). Inside Microcks no shell runs, so what the person chose standalone (`foundry.language`, `foundry.theme`) is not read, and the element shows no choice.

Observed: Microcks' page with `<html lang="fr">`: the element's content has `lang="fr"`, its labels are French, `#language` and `#theme` are absent; `<html lang>` back to `en`: English labels, no reload, one request for the labels.

## Choose the language and the colours standalone

Trigger: Foundry's own page (`index.html`, no `host`) opens, or the person picks a language or colours in the Foundry shell, the bar above the element.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | — | the shell (`component/foundry-shell.js`) | the language chosen, else the browser's (English or French, English otherwise); the colours chosen, else the system's |
| State change | — | each choice is remembered in the browser (`localStorage['foundry.language']`, `localStorage['foundry.theme']`: `paper` or `deep-ink`) | — |
| Then | — | attributes `lang` and `theme` on the element; `lang` and `data-theme` on the page | — |
| Then | Query | `GET /api/messages` | `Accept-Language`: the element's `lang` |
| Outcome | Display | `UiMessages`; Paper or Deep Ink | `Language`, `Messages` |

Rules: the shell runs before the element's module, so the element starts with its language and asks for its labels once; a change of language is one more request. The colours are the person's choice, else the system's (`prefers-color-scheme: dark` gives Deep Ink), applied before the first paint by `index.html` and followed while nothing is chosen. The shell names its pickers in English or French, in the language chosen, styled with the `--foundry-*` tokens. Storage refused or missing (private window, blocked site data): the choice lasts until the page is closed. The element offers no choice of its own and never sets a colour or a language on itself.

Observed: Paper on a light system; Deep Ink chosen, then French: the element's `theme` and `lang` follow, after a reload both are kept (`#theme` = `deep-ink`, `#language` = `fr`, page background `#263140`) with one request for the labels; no `#language` nor `#theme` inside the element; on a dark system and no choice, Deep Ink.

## The overview

The screen Microcks shows (PRD §19, Vue d'ensemble, mock-up `docs/ui/FoundryModule.png`), read only, from the queries above. A zone whose feature is not built yet shows its empty state, never invented figures.

| Zone | Shows | Read from |
| --- | --- | --- |
| 1 Waiting for your decision | examples to review | `SummarizeOpenProposals.PendingItems` |
| 2 Traffic listener | not receiving | nothing yet (traffic, T2) |
| 3 Contracts | the APIs imported in Microcks | `ListImportedApis` |
| 4 Open divergences | none yet | nothing yet (divergences, T2) |
| 5 How proposals were built | share of values set by algorithms and by AI | `SummarizeOpenProposals.Values` (AI is no source yet) |
| 6 Contract vs traffic | empty state | nothing yet (T2) |
| 7 Coverage by technique | see the coverage feature (E5.2) | — |
| 8 Deliveries | the archives delivered, downloaded with the session | `ListDecisions`, entries with a delivery |
| 9 Decision log | the latest decisions, who, what, when | `ListDecisions` |

## Traceability

| Issue | Acceptance criterion | Slice |
| --- | --- | --- |
| #63 | AC-01 Accès depuis Microcks (FR-506) | Open Foundry from Microcks, Summarize the open proposals, The overview |
| #63 | AC-02 Thème suivi (FR-506) | Follow the host theme |
| #63 | AC-03 Langue (NFR-008), revised by the PO on 2026-12-04 | Speak the host's language, Choose the language and the colours standalone |
