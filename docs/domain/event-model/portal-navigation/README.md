# Portal navigation

Standalone, the pages of the portal have their own top bar, as the mock-ups of the portal draw it, and not the sidebar of the tooling screens: a person who consumes APIs moves between the catalogue, the recent changes and the quality of the APIs without the tooling menu. The bar reads nothing of its own: each page reads what it already read.

Contexts: Catalogue (read only, unchanged), entry point (the standalone page of `<microcks-foundry>` and its shell). PRD: FR-106 (the search), FR-206 (the entry « Pour les agents »), FR-301 (the recent changes).

```mermaid
timeline
  title Portal navigation
  section Display
    Top bar of the portal : the lockup, « Portail », « Catalogue », « Changements », « Qualité », « Pour les agents », the search with « / », the avatar
    Changements : the recent changes and divergences the catalogue reads
    Qualité : the APIs of the catalogue side by side
```

## Navigate the portal by its top bar

Context: entry point. Trigger: standalone, a person opens a page of the portal (`#catalogue`, `#changes`, `#changes/<api>`, `#quality`, the « Catalogue » entry of the tooling sidebar, a result of the search), or chooses an entry of its top bar.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | — | a page of the portal: the catalogue (and the page of an API or of an operation opened from it), « Changements », « Qualité » | — |
| Reads | Query | `ReadCatalogue` (`GET /api/portal/catalogue`), on « Changements » and « Qualité » | `recentChanges` and `recentDivergences`; the APIs and `reliability`, with their points (`GET /api/portal/scores`) |
| Outcome | Display | the top bar of the portal | the lockup, « Portail », the entries, the one of the page open current, the search, the avatar of the person signed in |

Rules:

- **Pages of the portal.** The catalogue, « Changements » and « Qualité », which compares the APIs so that the catalogue carries no indicator. The page of an API, of one of its operations, of its changes or of its proposed contract opens under the page it was opened from: from the catalogue, « Catalogue » stays current; from « Qualité », the page of an API opens on its own « Qualité ». « Pour les agents » joins them with its page (EP-002); until then it is not shown. « La CLI de vos API » (`#cli`) opens from it and keeps it current.
- **No tooling menu.** On a page of the portal the sidebar of the tooling screens and the line of the team space are not shown; the logo opens the Overview and its sidebar again. The tutorial launcher stays in the bar.
- **An entry opens its page anew.** Choosing « Catalogue » from the page of an operation brings the catalogue back.
- **A link opens the changes of an API.** `#changes/<api>`, the address the changelog of an SDK gives, opens the « Changements » page of that API under « Catalogue », even in a team space without configuration, whose first launch waits. Inside Microcks it opens nothing.
- **« / » reaches the search.** On a page of the portal, « / » typed outside a field, a text area, a list or an editable text, without a modifier key, puts the cursor in the search, which shows « / »; typed in a field it stays there. Ctrl K (⌘K) works as on every screen.
- **The avatar.** The shell, which holds the sign-in, shows the initials of the name the access token carries (`name`, else `given_name` and `family_name`, else `preferred_username`): the first letters of the first and last names, else the first two letters of a single name; the name on hover, read aloud « Signed in as … » (« Session de … »). Without a sign-in, no avatar.
- **Language and colours.** The language picker and the colours button of the shell stay; the bar takes the tokens of the theme (`--selected`, `--primary` for the current entry).
- **Inside Microcks, nothing changes.** The portal is no entry there and the element keeps the host's frame.

Observed: on `#catalogue` signed in as Karim Alaoui, the top bar shows the lockup « API Foundry », « Portal », « Catalogue » (`aria-current="page"`), « Changes », « Quality » and « For agents », the search with « / », the language picker, the colours button and the avatar « KA » titled « Karim Alaoui »; no navigation « Screens ». « / » outside a field focuses the search, empty. The page of refunds.create opened from the card of acme-payments keeps « Catalogue » current. « Changes » shows « Recent changes »: « acme-payments v2.4.1 → v3.0.0 · 1 breaking · 2026-12-09 », which opens the « Changements » page of acme-payments. « Quality » compares the APIs; acme-payments opens on its tab « Quality ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Navigate the portal by its top bar | #668 AC-01 (the bar of the portal, no tooling sidebar), AC-02 (« / » reaches the search), AC-03 (the entry of the page open is current); #793 AC-02 (the link of a migration guide in the changelog of an SDK) |
