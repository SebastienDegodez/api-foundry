<!-- markdownlint-disable-file -->
# Test plan: navigate the portal by its own top bar (#668)

## Scenarios

| # | Scenario | Component | Tags |
|---|---|---|---|
| S1 | S1_Karim ouvre le catalogue sous la barre du haut du portail, avec son avatar | foundry | @AC-01 @visual @happy-path |
| S2 | S2_Karim tape « / » sur une page du portail et le curseur va dans la recherche du catalogue | foundry | @AC-02 @happy-path |
| S3 | S3_Karim ouvre la page d'une opération depuis le catalogue et « Catalogue » reste surligné | foundry | @AC-03 @visual @happy-path |

Walking skeleton exemption: the story adds no endpoint, command or message; the web UI has no Gherkin runner, so the Playwright journeys of `webui/e2e/portal-navigation.spec.ts` are the acceptance tests of the scenarios, written as comments above them (as `e2e/catalogue.spec.ts` does).

## Coverage matrix

| Scenario | Use Case Boundary | Layer | Double Type | Extraction Reason | Priority |
|---|---|---|---|---|---|
| S1 (Paper, Deep Ink) | standalone page, signed in | Entry point (browser) | real Keycloak (Testcontainers), Microcks mocking `e2e/foundry-api.yaml` | — | P1 |
| S2 | standalone page | Entry point (browser) | Microcks mocking `e2e/foundry-api.yaml` | — | P1 |
| S3 (Paper, Deep Ink) | standalone page | Entry point (browser) | Microcks mocking `e2e/foundry-api.yaml` | — | P1 |
| Portal pages and entries of the bar, current entry | `portalEntries`, `portalPage` | Shared application | none | — | P1 |
| The bar, its entries, the current one | `PortalNavigation` | View (Vitest) | none | — | P1 |
| « / » outside a field, never from a field, in the shadow root | `useSearchViewModel` | ViewModel (Vitest) | `fakeFoundryApi` | — | P1 |
| The portal bar in place of the top bar and the sidebar; inside Microcks unchanged; « Changements » | `App` | Composition (Vitest) | `fakeFoundryApi` | — | P1 |
| The recent changes page | `useRecentChangesViewModel` | ViewModel (Vitest) | `fakeFoundryApi` | — | P2 |
| Initials of a name, name of an access token | `person.ts` (shell) | Shell helper (Vitest) | none | branch_unreachable_via_AC (malformed token, empty name) | P2 |
