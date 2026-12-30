# Portal navigation

Standalone, everybody arrives on the catalogue of their company, and two things are the same on every page: the top bar (the team the person works in, what the whole company shares, the search, the account of the person) and, on its left, the menu of their team. The screens an entry gathers are tabs above their content. The navigation reads nothing of its own, but whether the person administers the instance.

Contexts: Catalogue (read only, unchanged), entry point (the standalone page of `<microcks-foundry>` and its shell). PRD: FR-106 (the search), FR-206 (the entry « Connecter un agent »), FR-301 (the recent changes).

```mermaid
timeline
  title Portal navigation
  section Display
    Top bar : the lockup, the team, « Catalogue », « Connecter un agent », the search with « / », the account
    Menu of the team : « Vue d'ensemble », « Qualité », « Exemples », « Workflows », « Réglages », then « Administration »
    Tabs of the catalogue : « API », « Changements »
    Changements : the recent changes and divergences the catalogue reads
```

## Navigate the portal by its top bar

Context: entry point. Trigger: standalone, a person opens a page of the portal (`#catalogue`, `#changes`, `#changes/<api>`, a result of the search), or chooses an entry of its top bar.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | — | a page of the portal: the catalogue (and the page of an API or of an operation opened from it), « Changements » | — |
| Reads | Query | `ReadCatalogue` (`GET /api/portal/catalogue`), on « Changements » | `recentChanges` and `recentDivergences` |
| Outcome | Display | the top bar, then the pages of the catalogue | the lockup, the team, the entries, the one of the page open current, the search, the account; the tabs of the catalogue, the one open current |

Rules:

- **Pages of the portal.** The catalogue and « Changements », its second tab. The page of an API, of one of its operations, of its changes or of its proposed contract opens inside the catalogue: « Catalogue » stays current in the bar, and the tabs of the API take the place of those of the catalogue. « Connecter un agent » is an entry of the bar, with its page and no tab. « La CLI de vos API » (`#cli`) opens from it and keeps it current.
- **An entry opens its page anew.** Choosing « Catalogue », or the logo, from the page of an operation brings the catalogue back.
- **A link opens the changes of an API.** `#changes/<api>`, the address the changelog of an SDK gives, opens the « Changements » page of that API under « Catalogue », even in a team space without configuration, whose first launch waits.
- **« / » reaches the search.** On a page of the portal, « / » typed outside a field, a text area, a list or an editable text, without a modifier key, puts the cursor in the search, which shows « / »; typed in a field it stays there. Ctrl K (⌘K) works as on every screen.
- **The team.** On the left of the bar, on every page: the team the person works in, their other teams, and « Rejoindre une autre équipe ». Another team opens a new workspace on the screen that was open, read again for it; a review, its preview and the first launch hold the work of the team left, so they give way to the Overview. A person of no team reads « Rejoindre une équipe » there.
- **The account.** At the end of the bar, the initials of the person signed in (the first letters of the first and last names, else the first two letters of a single name). It holds their name, what they are here, the tutorial, the language, the colours, their agents, their tokens and the sign-out. Without a sign-in, a mark stands for the initials, without name nor sign-out. The page of Foundry holds the session and [the choices](../overview/README.md) and hands them to the element (`element.account`); inside Microcks none is given, and language, colours and session stay the host's.
- **Reachable by everyone (RGAA).** The first link leads past the bar to the content (12.7); Escape closes a menu and gives the focus back to its button, and the focus leaving a menu closes it (12.8, 12.13); each language is written and read in its own tongue (8.7); the choice made is told by its weight and its underline, not by its colour alone (3.1); targets are 44 px high; nothing of the bar is lost at 320 px (10.11), where the brand is read aloud but not drawn.

Observed: on `#catalogue` signed in as Karim Alaoui, the bar shows the lockup « API Foundry », « Team: payments-team », « Catalogue » (`aria-current="page"`), « Connect an agent », the search with « / » and « My account: Karim Alaoui », written « KA »; above the cards, the tabs « APIs » (current) and « Changes ». « / » outside a field focuses the search, empty. The page of refunds.create opened from the card of acme-payments keeps « Catalogue » current. From « Quality », another team keeps « Quality » open and asks `GET /api/audits` for that team.

## Move between the screens of a team

Context: entry point. Trigger: standalone, a person opens Foundry, chooses an entry of the menu or a tab, or follows a link.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | — | a screen: the one its link names (`#sources`), else the catalogue | — |
| Reads | Query | `ListTeamSpaces` (`GET /api/admin/team-spaces`), beside the spaces of the person | `manageable`: whether they administer the instance |
| Outcome | Display | the menu of the team, the tabs of the screen open, the title of the page | the entries, the one open current, with what waits there; the tabs, the one open current |

Rules:

- **Everybody arrives on the catalogue**, of a team or of none. A link that names a screen opens it; a team space without configuration opens on its first launch. Who administers the instance and belongs to no team arrives on the Administration.
- **Five entries.** « Vue d'ensemble », « Qualité », « Exemples » (« Générer », « Revue »), « Workflows », « Réglages » (« Général », « Sources », « Contexte », « Droits »), beside every page, the catalogue too. « Administration » comes after them for who administers the instance, known a moment later: the page does not wait for it. A person of no team has no menu.
- **Nothing lost.** Each screen keeps its link and opens on its tab, its entry current: `#generate`, `#sources`, `#context`, `#rights`. `#divergences` opens « Qualité ». `#quality`, the page that compared the APIs, opens the catalogue: each fact it compared is read on the page of its API.
- **On a narrow screen** (1200 px and under), a button of the bar opens the menu over the page, with « Catalogue » and « Connecter un agent » above the entries of the team; choosing one closes it.
- **Reachable by everyone (RGAA).** The menu over the page is a named modal window: the focus stays in it, Escape closes it and gives the focus back to its button (7.1, 12.8). The title of the page follows its screen (8.6). One header, one main, and a name for each navigation (9.2, 12.6). The entry and the tab open are told by `aria-current`.
- **Inside Microcks**, the host has its own navigation: the screens of the team stay in one row, without the catalogue nor the administration, and Foundry opens on the Overview.

Observed: Nadia of payments-team opens `/`: the catalogue, titled « Catalogue · API Foundry », and the menu « Overview », « Quality », « Examples », « Workflows », « Settings », none current. `#sources` opens « Sources », second tab of « Settings », both current. At 390 px, the button « Menu » opens « Catalogue », « Connect an agent », then the five entries. Lou, of no team, reads the catalogue without a menu, and « Join a team » in the bar.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Navigate the portal by its top bar | #668 AC-01 (the bar of the portal, no tooling sidebar), AC-02 (« / » reaches the search), AC-03 (the entry of the page open is current); #793 AC-02 (the link of a migration guide in the changelog of an SDK) |
| Navigate the portal by its top bar | #1162 AC-01 (the same bar on every page), AC-02 (another team keeps the screen open), AC-03 (the account), AC-04 (inside Microcks, the host's), RGAA 8.3, 8.7, 10.4, 10.11, 12.7, 12.8, 12.13 |
| Move between the screens of a team | #1164 AC-01 (the catalogue first), AC-02 (five entries), AC-03 (nothing lost), AC-04 (the menu on a phone), AC-05 (« Changements » in the catalogue), RGAA 7.1, 8.6, 9.2, 12.6 |
