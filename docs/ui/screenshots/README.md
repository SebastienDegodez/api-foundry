# Screenshots

The PNGs without a `v2-` prefix come from the Playwright journeys of `foundry-app` (`target/screenshots`): Foundry
standalone, its own page. The `v2-` PNGs show the web component `<microcks-foundry host="microcks">` inside the
Microcks v2 shell, in its light and dark themes (1440 px wide, device scale factor 1, full page). They replay the
`/api/*` responses Foundry gave during the journey ITs, so their data is the data those tests assert.

Note: the `v2-` captures predate Foundry's inherited mode. The « Language » select they show inside Microcks no
longer appears there: inside Microcks, Foundry takes Microcks' language (`<html lang>`) and theme and offers no
language or colour choice; only Foundry's own page offers both ([Foundry inside Microcks](../../domain/event-model/microcks-integration/README.md#host-contract)).
The `foundry-module-*` PNGs show the Microcks 1.x shell, which Foundry's documentation no longer puts forward.

## HAR import (Sources, zone 3), in the Microcks v2 shell

The journey `HarImportJourneyIT` drives the same screen in Foundry's own page. The `v2-` screens replay `/api/*`
answers written with the values that journey and `HarImportApiIT` assert for `payments-team` (the reference
`pastry-session.har`: 18 exchanges added, 6 requests ignored; its variant with two `Authorization: Bearer` headers
refused with 422), and the `ui.*` labels of the message files as `/api/messages` serves them. Each screen exists as
`-light.png` and `-dark.png`.

| Screen | Shows |
| --- | --- |
| `v2-sources-har-import` | Zone 3 after the import of `pastry-session.har`: the masking note, *18 exchanges added · 6 requests ignored · 0 incomplete*, the reception report and the 18 candidates of API Pastry HAR 2.0, a common API (recorded before `traffic.dedup v1`, E2.16: the same session now gives 3 candidates, one per pastry size, which `HarImportJourneyIT` asserts). |
| `v2-sources-har-import-fr` | The same import in French. |
| `v2-sources-har-refused` | The HAR with an unmasked `Authorization` header refused: the message names the header to mask, nothing was kept. |
| `v2-sources-har-refused-fr` | The same refusal in French. |

## Contract from traffic (Generate, zone 1), in the Microcks v2 shell

The journey `ContractFromTrafficJourneyIT` drives the same screen in Foundry's own page
(`generate-contract-from-traffic.png`, `generate-contract-from-traffic-fr.png`). The `v2-` screens replay the `/api/*`
answers Foundry gave to `orders-team` in that journey's setting (`ContractFromTrafficSources`: a real OTLP export of
`orders-svc`, its three path patterns confirmed), nothing in them edited. Each screen exists as `-light.png` and
`-dark.png`.

| Screen | Shows |
| --- | --- |
| `v2-generate-contract-from-traffic` | Zone 1 with the card « Contract from traffic » chosen (FROM OTLP traffic, no contract yet · GIVES a consolidated OpenAPI with named parameters · No AI needed), the flow `orders-svc` previewed: `POST /orders` 43 calls, `customer.id` *Required · 40/40*, `customer.email` *Optional · 37/40*, `quantity` *Type conflict, not decided: integer 38 · string 2*; `GET /orders/{orderId}` and `GET /orders/history`; the checks before delivery (`openapi-valid` *Passed*, those that read only APIExamples files *Not applicable*); the YAML document; *Download OpenAPI*. |
| `v2-generate-contract-from-traffic-fr` | The same preview in French (*Facultatif · 37/40*, *Conflit de type, non tranché : integer 38 · string 2*). |

| Mock-up → screen |
| --- |
| `docs/ui/Generate.png`, zone 1, card « Contract from traffic » → `v2-generate-contract-from-traffic-light.png` |

## EP-003: contract audit, in the Microcks v2 shell

Recorded from `ContractAuditJourneyIT`, `ContractCorrectionJourneyIT`, `TeamAuditRulesJourneyIT` and
`ContractCompatibilityJourneyIT`: each screen replays the `/api/*` JSON responses that Foundry gave to one test method
of these ITs (the response bodies are saved as they were received, nothing in them is edited), so its data is the data
that test asserts. The French screens replay the French test of the same IT. Each screen exists as `-light.png` and
`-dark.png`.

| Screen | Shows |
| --- | --- |
| `v2-audit-contracts` | Audit list of `audit-team` (ruleset foundry v1): Order API 1.3 in git (*git · primary*) and in Microcks (*Microcks · secondary*), Payment API 2.1 (*Microcks · primary*) marked *common API* with its warning written under the list; the part of each source comes from the audit overview; the findings of Order API 1.3 and the Fix it card. |
| `v2-audit-contracts-fr` | The same audit in French. |
| `v2-audit-common-api` | API ownership in the audit list: own contracts next to the common Payment API 2.1, opened: no finding, so no Fix it card. |
| `v2-audit-team-rules` | `payments-team` audits with its own ruleset `payments-team v3`: 1 rule disabled, OWASP security findings (API2:2023, API4:2023, API6:2023); every API is common to this team. |
| `v2-audit-team-rules-claims` | `claims-team v1` reads the same contract: the missing 4xx response is a warning, not an error. |
| `v2-audit-team-rules-context` | Context tab, Audit rules: the 14 rules of `payments-team v3` with their level, `audit.naming` disabled. |
| `v2-audit-team-rules-context-fr` | The same rules in French. |
| `v2-audit-correction-preview` | Correction preview of Order API 1.3 read in Microcks: diff of the finding lines only, why each change, compatibility *Risky for clients* 1.3 → 1.4, download only (not deliverable), so no checks before opening. |
| `v2-audit-correction-preview-fr` | The same preview in French. |
| `v2-audit-correction-pull-request` | The git contract `payments/order-api` corrected (+12 −0, six 400 responses): actions at the top right, the pull request opened on GitHub (#44) linked right under them, the pull request text next to *Checks before opening*: the checks of E1.10 on the fixed contract and the pull request text, the ones that read only APIExamples files *Not applicable*. |
| `v2-audit-compatibility-breaking` | Contract compatibility: the correction of Shipping API 1.3.0 is *Breaking* (diff.classifier v1), alert and major version 2.0.0 suggested, with why each change breaks. |
| `v2-audit-compatibility-breaking-fr` | The breaking-change alert in French. |
| `v2-audit-divergences` | Field-level differences of the Shipping API 1.3.0 correction, opened from the preview: *POST /shipments ✕ Breaking*, then field, current contract, fixed contract and impact, row by row (diff.classifier v1). |
| `v2-audit-divergences-fr` | The field-level differences in French. |

In dark mode, the element draws on the Microcks v2 surfaces (`--surface`, `--border`, `--text`…) and leaves the page
background to the shell.

### Side by side with the mock-ups

Mock-up on the left, the light screen on the right (Microcks sidebar cropped).

| Comparison | Mock-up → screen |
| --- | --- |
| `v2-compare-audit.png` | `docs/ui/Audit.png` → `v2-audit-contracts-light.png` |
| `v2-compare-divergence.png` | `docs/ui/Divergence.png`, zones 1 and 2 → `v2-audit-divergences-light.png` |
| `v2-compare-pr-preview.png` | `docs/ui/PRPreview.png` → `v2-audit-correction-pull-request-light.png` |


## Path patterns, in the Microcks v2 shell

Recorded from `PathPatternsJourneyIT` (team space `audit-team`, user `ines`): each screen replays the `/api/*` JSON
responses that Foundry gave to one test method of this IT, saved as they were received, nothing in them edited. The
correction screen replays the responses of the first test and shows the inline form with `/orders/history` typed in it.
Each screen exists as `-light.png` and `-dark.png`.

| Screen | Shows |
| --- | --- |
| `v2-sources-path-patterns` | Sources, the *Path patterns* card (path.naming v2): `/orders/{id}` named after the contract Order API 1.3 (3 calls, `/orders/history` among them), `/carts/{cartId}` named after the segment before it; both *To confirm*, no decision yet. |
| `v2-sources-path-patterns-fr` | The same card in French. |
| `v2-sources-path-pattern-correction` | *Correct* opened on `/orders/{id}`: the pattern it should be, `/orders/history`, written in the inline form. |
| `v2-sources-path-patterns-corrected` | After the confirmation of `/carts/{cartId}` and the correction to `/orders/history`, then 8 more calls: `/orders/history` is its own pattern, *Corrected*, 9 calls, with no *Correct* left since a person kept it fixed; `/orders/{id}` keeps `C-1042` and `C-1099`; the path decisions journal, most recent first, with the decider and the time; the candidates of Order API 1.3 drop to 2 (recorded before `traffic.dedup v1`, E2.16: `C-1042` and `C-1099` are now one class, hence one candidate). |
| `v2-sources-path-patterns-corrected-fr` | The same, in French. |

The mock-ups have no zone for path patterns: the card sits at the top of the Sources screen and takes the table style
of its zone 2 (*Contracts*, the traffic mapping column). `v2-compare-sources-path-patterns.png` puts
`docs/ui/Sources.png` next to `v2-sources-path-patterns-light.png` (Microcks sidebar cropped).

## EP-004: traffic deduplication, in the Microcks v2 shell

Recorded from a local-only browser run against Foundry (a Quarkus test with the shared Microcks container, not
committed): `audit-team`'s Collector exported 39 reads of Payment API 2.1 (30 payments found, 8 unknown answered 404,
1 payment whose `amount` is the text `"forty"`), then Inès opened its candidates from Sources. The `/api/*` JSON answers
Foundry gave to that browser are replayed as they were received, nothing in them edited; the English and French screens
each replay the run in their language, which opened its own proposal, so the French *Review* tab counts the pending
items of both runs (6). The same rule is asserted by `TrafficCandidatesApiIT` and `SourcesJourneyIT` (Order API: two
reads of one class, one candidate « 2 calls »).

| Screen | Shows |
| --- | --- |
| `v2-review-traffic-classes` | Review of the candidates from traffic: 39 calls give 3 candidates (`traffic.dedup v1`), *Traced from* « 30 calls », « 8 calls » (→ 404), « 1 call »; *Why this example* of the first: « stands for 30 calls of the same case ». |
| `v2-review-traffic-classes-fr` | The same review in French (« 30 appels »). |
| `v2-review-traffic-outside-contract` | The single call outside the contract kept as its own candidate, flagged « ⚠ Outside the contract: amount » in the list and in *Why this example*. |
| `v2-review-traffic-outside-contract-fr` | The same in French (« Hors contrat : amount »). |

Side by side with the mock-up: `v2-compare-review-traffic.png`, `docs/ui/Review.png` zones 2 and 3 →
`v2-review-traffic-outside-contract-light.png` (zone 2: the technique filter « Observed traffic 3 »; zone 3: technique
and algorithm, *Traced from* the calls, decision).

## Unstable and masked fields, in the Microcks v2 shell

Recorded from a local-only browser run against Foundry (a Quarkus test with the shared Microcks container, not
committed): `payments-team`'s Collector exported 40 reads of payment `P-1` of Payments API 1.0, whose `createdAt` and
`requestId` change at every call and whose payer's `email`, `iban` and `holder` arrive masked (`***`, `REDACTED`). The
`/api/*` JSON answers Foundry gave to that browser are replayed as they were received, nothing in them edited; the
English and French screens each replay the run in their language, which opened its own proposal, so the French
*Review* tab counts the pending item of the English run (1). The same rules are asserted by
`UnstableAndMaskedFieldsMicrocksIT`, which also imports the examples file in a real Microcks and reads the mock twice.

| Screen | Shows |
| --- | --- |
| `v2-review-traffic-unstable-masked` | Review of the single candidate (« 40 calls »), origins *dictionary*, *generator* and *Microcks expression*. Preview: `createdAt` is `{{ now(yyyy-MM-dd'T'HH:mm:ssXXX) }}`, `requestId` `{{ uuid() }}`, `status` stays `PAID`, `email` is an `example.com` address (`generators.format v1`), `iban` comes from the team dictionary `iban-fr.csv`, `holder` stays `***`. *Why this example* groups the fields by origin and flags « holder: masked by the sender, no format or dictionary to replace it: to complete ». |
| `v2-review-traffic-unstable-masked-fr` | The same review in French (« expression Microcks », « holder: masqué par l'émetteur… : à compléter »). |

Side by side with the mock-up: `v2-compare-review-traffic-unstable-masked.png`, `docs/ui/Review.png` zones 4 and 5 →
`v2-review-traffic-unstable-masked-light.png` (zone 4: the preview with the expressions in place; zone 5: *Why this
example* with the origin of each value and the field to complete).

## Flow binding, in the Microcks v2 shell

Recorded from a local-only browser run against Foundry (a Quarkus test with the setting of `FlowBindingApiIT`, not
committed): `binding-team`'s Collector exported orders-svc (2 reads), payment-api, checkout-svc, basket-svc, loyalty-svc
on the host `loyalty.preprod.local` (2 reads) and a service whose name is 304 characters long; Microcks holds Order API
1.3 with the label `foundry-service-name: orders-svc` set by its APIMetadata, the common Payment API 2.1 and shop-team's
Shop API 1.0; `binding-team`'s `config.yaml` designates Microcks as primary source and its `mappings.yaml` binds
checkout-svc to Payment API 2.1 and basket-svc to Shop API 1.0 (another team's: it binds nothing). The `/api/*` JSON
answers are replayed as received, except for what was added after the run: `/api/messages` carries the singular and plural label of a bound flow and the unknown-API note, and `/api/traffic/bindings` carries the per-API `unlisted` count and the `unknownApi` of basket-svc, as `FlowBindingApiIT` asserts them. The repository's `openapi.yaml` is the six-operation reference contract, the Microcks copy the
three-operation audit contract, hence « differs on 8 operations ». Each screen exists as `-light.png` and `-dark.png`.

| Screen | Shows |
| --- | --- |
| `v2-sources-contracts` | Sources, zone 2 *Contracts*: Order API 1.3 with its primary source *Microcks · Order API-1.3.yaml*, its secondary *git · openapi.yaml* that differs from it, and the names binding it (`service.name = order-api`, `label foundry-service-name = orders-svc`, then orders-svc with 2 exchanges); Payment API 2.1 with no secondary, bound by its name and by `mappings.yaml: checkout-svc`. |
| `v2-sources-contracts-fr` | The same zone in French. |
| `v2-divergences` | *Contract vs traffic*: the secondary sources, each compared with its primary (zone 4), and the unmatched traffic, basket-svc with no host, whose mapping line names Shop API 1.0, an unknown API for binding-team, and loyalty-svc on `loyalty.preprod.local` (zone 5), the « Add mapping » of loyalty-svc opened on the `traffic` lines to add to `.foundry/mappings.yaml`. |
| `v2-divergences-fr` | The same screen in French. |

| Mock-up zone | Screenshot |
| --- | --- |
| `docs/ui/Sources.png` zone 2 (Contracts: API, PRIMARY, SECONDARY, TRAFFIC MAPPING) | `v2-sources-contracts-light.png`, `v2-sources-contracts-fr-dark.png` |
| `docs/ui/Divergences.png` zone 1 (title, where copies and traffic part ways) | `v2-divergences-light.png` |
| `docs/ui/Divergences.png` zone 4 (Secondary sources: differs from primary on N operations / In sync) | `v2-divergences-light.png`, `v2-divergences-fr-dark.png` |
| `docs/ui/Divergences.png` zone 5 (Unmatched traffic: SERVICE.NAME, HOST, Add mapping) | `v2-divergences-light.png`, `v2-divergences-fr-dark.png` |
