<!-- markdownlint-disable-file -->
# Implementation plan: navigate the portal by its own top bar (#668)

| Group | Scenarios | Rule | Enters through | Production code it needs | Test-plan rows |
|---|---|---|---|---|---|
| 1 | S1, S3 | a portal page shows the portal bar (lockup, « Portail », entries, search, avatar) and no tooling sidebar; the entry of the page open is current, the page of an API or an operation under « Catalogue » | `App` | `navigation.ts` (`PORTAL_PAGES`, `portalPage`, `portalEntries`), `app/PortalNavigation` (in `TopBar`, in place of the team space), `catalogue/ui/RecentChangesPageScreen` (« Changements »), `shell/person.ts`, shell avatar in `index.html` and `main.ts`, label `ui.tab.changes` | S1, S3, navigation, PortalNavigation, App, recent changes, person |
| 2 | S2 | « / » typed outside a field puts the cursor in the search, never from a field | `useSearchViewModel` | `useSearchViewModel` (`slash`), `SearchView` (kbd) | S2, useSearchViewModel |

Labels: `ui.tab.changes` (en, fr) in the message files, `MessagesApiTest` count, the `/api/messages` example regenerated with `node e2e/messages-example.mjs`.
