<!-- markdownlint-disable-file -->
# Light design: navigate the portal by its own top bar (#668)

## Context

- Catalogue (read only): the portal pages of standalone Foundry, the catalogue, the page of an API or of an operation and the recent changes. No new query, no new route: the bar reads what the screens already read.
- Microcks integration: the standalone shell (`index.html`, `src/shell/`) owns the language, the colours and the sign-in; inside Microcks nothing changes (the catalogue is no entry there, the element inherits the host's frame, rule of 2026-12-04).

## Use cases

- No Command or Query. Two pure helpers of the shared navigation (`src/shared/application/navigation.ts`): the portal pages (`catalogue`, `changes`) and the entries of the portal bar, the one of the page open marked current; the page of an API or of an operation stays under « Catalogue ».
- Display: `PortalNavigation` (new, `src/app/`), in the top bar in place of the team space on a portal page: the lockup, « Portail », the entries, the search of the catalogue (FR-106) with its « / » shortcut; no tooling sidebar.
- Display: « Changements » (new portal page `changes`): the recent changes Foundry kept (`GET /api/portal/catalogue`, `recentChanges`), each opening the « Changements » page of its API.
- Shell: the avatar of the person signed in, the initials of the name the access token carries (`name`, else `preferred_username`).

## Scenario groups

1. AC-01: the bar on the catalogue, signed in (entries, search, avatar, no sidebar).
2. AC-02: « / » outside a field puts the cursor in the search.
3. AC-03: the page of an operation keeps « Catalogue » current.

## Assumptions

- « Pour les agents » stays out of the bar until the page of EP-002 (#548) exists (development notes of the story).
- The avatar belongs to the shell, which holds the sign-in: without OIDC sign-in (development preview), no avatar.
- The search stays the search of the top bar (screens, catalogue names, APIs of Microcks); on a portal page it shows « / » instead of Ctrl K, and both shortcuts work.
- The tutorial launcher stays in the portal bar, so the tour of the catalogue is still offered; the team space line under the bar is not shown on a portal page (the mock-up has none).
- The logo opens the Overview of the tooling screens, as before.
