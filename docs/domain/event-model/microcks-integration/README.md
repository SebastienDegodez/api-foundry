# Foundry inside Microcks

The web component `<microcks-foundry>` opens from the navigation of Microcks, inside Microcks' page: it works with the session the person already has in Microcks, follows Microcks' theme, Paper or Deep Ink, and speaks the language the person chose for Foundry, whatever Microcks speaks (E5.6 = FR-506, §11 Langues = NFR-008, PO answers H11 and H12 of 2026-11-15).

Contexts: none gains a command, a query or an event. The feature belongs to the entry point `foundry-app` (the web component and the HTTP resources); it only reads what existing queries answer: `RetrieveTeamSettings` ([team space](../team-space/README.md)), `ListDecisions` ([decision journal](../decision-journal/README.md)), `ListImportedApis` ([contracts imported in Microcks](../microcks-contracts/README.md)), `RetrieveProposal` ([proposal review](../proposal-review/README.md)). PRD: E5.6, §11 Langues, §19 Vue d'ensemble (intégrée à Microcks).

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

What a host page gives the element, and what the element takes from it. Microcks has no extension point that loads a module from another application: the integration journey drives the real Microcks UI and adds, as a Microcks extension would, the navigation entry that loads `component/microcks-foundry.js` from Foundry and mounts the element.

| Concern | The host gives | The element does |
| --- | --- | --- |
| Address of Foundry | attribute `base` (`https://foundry.example.com`) | prefixes every call with it |
| Host | attribute `host="microcks"`, as the mock-up writes the element | opens on the overview; reads Microcks' session |
| Session (PRD H12) | property `session`: a function answering the person's access token (a promise of it is fine); without it and with `host="microcks"`, Microcks' keycloak-js instance `window.keycloak` | sends `Authorization: Bearer <token>` on every call, after `updateToken` when the host offers it; never redirects to a login page. Without either (stand-alone), the browser's own Foundry session cookie |
| Theme (E5.6) | class `dark` on an ancestor (Microcks' `body.dark`) or `data-theme="deep-ink"` on `<html>` | adopts its theme sheet `--foundry-*` in the document: Paper by default, Deep Ink under either marker; its shadow styles read only these properties, so a switch repaints at once, without reload |
| Language (NFR-008, H11) | nothing: the host's `<html lang>` is ignored | the person's choice (`localStorage['foundry.language']`), else the browser's preferred language; sets `lang` on the element only |

Foundry's side of the contract: the module and its theme sheet are public static files (`/component/*`, no data), the HTTP resources accept the bearer tokens of the realm Microcks logs in with (`quarkus.oidc.auth-server-url` = Microcks' realm, whose tokens carry the `groups` claim of [team space](../team-space/README.md)), and Foundry answers the cross-origin calls of the host origins listed in `FOUNDRY_HOST_ORIGINS` (CORS).

## Open Foundry from Microcks

Trigger: a person signed in to Microcks opens « Foundry » in Microcks' navigation.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveTeamSettings`, `ListDecisions`, `ListImportedApis` | the caller's `TeamSpaceId`, resolved from the host's bearer token |
| State change | — | none | — |
| Outcome | Read Model | `Overview` | see [The overview](#the-overview) |

Refusal: a token Foundry does not trust (another realm, expired and not renewed) is answered `401`; the element shows the refusal and never opens a login page inside Microcks.

Observed: the overview shows the team space of the token (`payments-team`); no login page, no request to Foundry without `Authorization`.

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
| 1 Waiting for your decision | examples to review | the open proposal's pending items (`ProposalReview.PendingCount`) |
| 2 Traffic listener | not receiving | nothing yet (traffic, T2) |
| 3 Contracts | the APIs imported in Microcks | `ListImportedApis` |
| 4 Open divergences | none yet | nothing yet (divergences, T2) |
| 5 How proposals were built | share of values set by algorithms and by AI | the open proposal's value origins |
| 6 Contract vs traffic | empty state | nothing yet (T2) |
| 7 Coverage by technique | see the coverage feature (E5.2) | — |
| 8 Deliveries | the archives delivered | `ListDecisions`, entries with a delivery |
| 9 Decision log | the latest decisions, who, what, when | `ListDecisions` |

## Traceability

| Issue | Acceptance criterion | Slice |
| --- | --- | --- |
| #63 | AC-01 Accès depuis Microcks (FR-506) | Open Foundry from Microcks, The overview |
| #63 | AC-02 Thème suivi (FR-506) | Follow the host theme |
| #63 | AC-03 Langue de l'utilisateur (NFR-008) | Speak the person's language |
