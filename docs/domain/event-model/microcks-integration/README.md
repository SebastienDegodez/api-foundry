# Foundry inside Microcks

The web component `<microcks-foundry>` opens from the navigation of Microcks, inside Microcks' page: it works with the session the person already has in Microcks, follows Microcks' theme, Paper or Deep Ink, and speaks the language the person chose for Foundry, whatever Microcks speaks (E5.6 = FR-506, §11 Langues = NFR-008, PO answers H11 and H12 of 2026-11-15).

Contexts: Proposal and decision gains one query, `SummarizeOpenProposals` (what waits for a decision over every proposal of a team space not yet approved), and its repository reads every proposal of a team space (`ProposalRepository.allIn`, P-I4). The rest belongs to the entry point `foundry-app` (the web component, its Microcks extension and the HTTP resources), which reads what existing queries answer: `RetrieveTeamSettings` ([team space](../team-space/README.md)), `ListDecisions` ([decision journal](../decision-journal/README.md)), `ListImportedApis` ([contracts imported in Microcks](../microcks-contracts/README.md)), `RetrieveProposal` and `DownloadExamplesArchive` ([proposal review](../proposal-review/README.md)). PRD: E5.6, §11 Langues, §19 Vue d'ensemble (intégrée à Microcks). Tested against Microcks 1.16.0 (uber JVM image) and Keycloak 26.2.5.

```mermaid
timeline
  title Foundry inside Microcks
  section Host (Microcks)
    Navigation entry : mounts the element with Foundry's address
    Session : keycloak-js, the person's access token
    Theme : body.dark (Deep Ink) or none (Paper)
  section Element
    Bearer token on every call : no login of its own
    Theme tokens : --foundry-* custom properties
    Language : the person's choice, never the host's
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
| Theme (E5.6) | class `dark` on an ancestor (Microcks' `body.dark`) or `data-theme="deep-ink"` on `<html>` | adopts its theme sheet (`theme/foundry-theme.css`, inlined in the module, never a file of its own) into the host document: `--foundry-*` custom properties only, Paper by default, Deep Ink under either marker; its shadow styles read only these properties, so a switch repaints at once, without reload |
| Downloads | nothing | inside a host, a download link (archive) is fetched with the bearer token and saved from a Blob under the name of `Content-Disposition`: the person neither leaves the host nor signs in again |
| Language (NFR-008, H11) | nothing: the host's `<html lang>` is ignored | the person's choice (`localStorage['foundry.language']`), else the browser's preferred language; sets `lang` on the element only |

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
| Trigger | Host event | class `dark` added to or removed from Microcks' `body` | — |
| State change | — | none: CSS custom properties `--foundry-*` change by inheritance | — |
| Outcome | Display | Paper or Deep Ink | `--foundry-page`, `--foundry-surface`, `--foundry-ink`, `--foundry-muted`, `--foundry-line`, `--foundry-primary`… |

Rule: Deep Ink applies under `.dark` or `:root[data-theme="deep-ink"]`, Paper otherwise. The element defines no colour of its own outside these properties, and its fallbacks are the Paper values.

Observed: the element's background and text colours are Deep Ink's less than 1 s after the switch, with no navigation.

## Speak the person's language

Trigger: the element is mounted, or the person picks a language in it.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `GET /api/messages` | `Accept-Language`: the person's choice |
| State change | — | the choice is remembered in the browser (`foundry.language`) | — |
| Outcome | Read Model | `UiMessages` | `Language`, `Messages` |

Rule: the person's choice, else the browser's preferred language, resolved by the shared kernel's `Language` (French or English, English otherwise). The host's language is never read.

Observed: Microcks' `<html lang="en">` stays `en`; the element's `lang` is `fr` and its labels are French.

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
| #63 | AC-03 Langue de l'utilisateur (NFR-008) | Speak the person's language |
