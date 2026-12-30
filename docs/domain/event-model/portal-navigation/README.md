# Portal navigation

Standalone, one top bar is the same on every page: the team the person works in, what the whole company shares (the catalogue, how to connect an agent), the search and the account of the person. The pages about the APIs hold a row of their own under it, and not the sidebar of the tooling screens. The bar reads nothing of its own: each page reads what it already read.

Contexts: Catalogue (read only, unchanged), entry point (the standalone page of `<microcks-foundry>` and its shell). PRD: FR-106 (the search), FR-206 (the entry « Connecter un agent »), FR-301 (the recent changes).

```mermaid
timeline
  title Portal navigation
  section Display
    Top bar : the lockup, the team, « Catalogue », « Connecter un agent », the search with « / », the account
    Pages of the catalogue : « Catalogue », « Changements », « Qualité des API »
    Changements : the recent changes and divergences the catalogue reads
    Qualité : the APIs of the catalogue side by side
```

## Navigate the portal by its top bar

Context: entry point. Trigger: standalone, a person opens a page of the portal (`#catalogue`, `#changes`, `#changes/<api>`, `#quality`, the « Catalogue » entry of the tooling sidebar, a result of the search), or chooses an entry of its top bar.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | — | a page of the portal: the catalogue (and the page of an API or of an operation opened from it), « Changements », « Qualité » | — |
| Reads | Query | `ReadCatalogue` (`GET /api/portal/catalogue`), on « Changements » and « Qualité » | `recentChanges` and `recentDivergences`; the APIs and `reliability`, with their points (`GET /api/portal/scores`) |
| Outcome | Display | the top bar, then the pages of the catalogue | the lockup, the team, the entries, the one of the page open current, the search, the account; the row of the pages of the catalogue, the one open current |

Rules:

- **Pages of the portal.** The catalogue, « Changements » and « Qualité », which compares the APIs so that the catalogue carries no indicator. The page of an API, of one of its operations, of its changes or of its proposed contract opens under the page it was opened from: from the catalogue, « Catalogue » stays current; from « Qualité », the page of an API opens on its own « Qualité ». « Connecter un agent » is an entry of the bar, with its page and no row. « La CLI de vos API » (`#cli`) opens from it and keeps it current.
- **No tooling menu.** On a page of the portal the sidebar of the tooling screens and the line of the team space are not shown; the logo opens the Overview and its sidebar again.
- **An entry opens its page anew.** Choosing « Catalogue » from the page of an operation brings the catalogue back.
- **A link opens the changes of an API.** `#changes/<api>`, the address the changelog of an SDK gives, opens the « Changements » page of that API under « Catalogue », even in a team space without configuration, whose first launch waits.
- **« / » reaches the search.** On a page of the portal, « / » typed outside a field, a text area, a list or an editable text, without a modifier key, puts the cursor in the search, which shows « / »; typed in a field it stays there. Ctrl K (⌘K) works as on every screen.
- **The team.** On the left of the bar, on every page: the team the person works in, their other teams, and « Rejoindre une autre équipe ». Another team opens a new workspace on the screen that was open, read again for it; a review, its preview and the first launch hold the work of the team left, so they give way to the Overview. A person of no team reads « Rejoindre une équipe » there.
- **The account.** At the end of the bar, the initials of the person signed in (the first letters of the first and last names, else the first two letters of a single name). It holds their name, what they are here, the tutorial, the language, the colours, their agents, their tokens and the sign-out. Without a sign-in, a mark stands for the initials, without name nor sign-out. The page of Foundry holds the session and [the choices](../overview/README.md) and hands them to the element (`element.account`); inside Microcks none is given, and language, colours and session stay the host's.
- **Reachable by everyone (RGAA).** The first link leads past the bar to the content (12.7); Escape closes a menu and gives the focus back to its button, and the focus leaving a menu closes it (12.8, 12.13); each language is written and read in its own tongue (8.7); the choice made is told by its weight and its underline, not by its colour alone (3.1); targets are 44 px high; nothing of the bar is lost at 320 px (10.11), where the brand is read aloud but not drawn.

Observed: on `#catalogue` signed in as Karim Alaoui, the bar shows the lockup « API Foundry », « Team: payments-team », « Catalogue » (`aria-current="page"`), « Connect an agent », the search with « / » and « My account: Karim Alaoui », written « KA »; under it « Catalogue » (current), « Changes » and « API quality »; no navigation « Screens ». « / » outside a field focuses the search, empty. The page of refunds.create opened from the card of acme-payments keeps « Catalogue » current. From « Quality », another team keeps « Quality » open and asks `GET /api/audits` for that team.

Not done here: the sidebar of the tooling screens still names the catalogue, the agents, the tokens and « Rejoindre un espace ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Navigate the portal by its top bar | #668 AC-01 (the bar of the portal, no tooling sidebar), AC-02 (« / » reaches the search), AC-03 (the entry of the page open is current); #793 AC-02 (the link of a migration guide in the changelog of an SDK) |
| Navigate the portal by its top bar | #1162 AC-01 (the same bar on every page), AC-02 (another team keeps the screen open), AC-03 (the account), AC-04 (inside Microcks, the host's), RGAA 8.3, 8.7, 10.4, 10.11, 12.7, 12.8, 12.13 |
