# Migration guides

For each breaking change of a version proposed before its merge, Foundry proposes a migration guide in the review of the owner team: what changes and how to adapt a call, with the call before and after in C#, written with the public names of the .NET client Kiota generates, the language of the first generated client (FR-304, FR-410). The guide is drawn from the comparison of the version proposed with the version in force and from the verified examples of the operation alone (reviewed by a person, their last test in Microcks passed), never from a value of the traffic (NFR-02). A person of the owner team corrects its explanation and accepts it, which publishes it dated by the review, or rejects it: nothing is published without that agreement, and another team sees no guide until one is accepted. A compatible change gets no guide. The guide proposed is deterministic: no AI writes it.

Contexts: Catalogue only; reads the comparisons the last pass of the projection kept ([API catalogue](../api-catalogue/README.md)), the delivered examples of the entry and their last test ([reviewed and delivered examples](../reviewed-examples/README.md)) and the requests of the reviewed examples kept beside the operations ([operation page](../operation-page/README.md)), and keeps the reviews of the guides through its port `IMigrationGuideJournalGateway` (new). PRD: FR-304, FR-301, FR-410, NFR-02.

```mermaid
timeline
  title Migration guides
  section Command
    AcceptMigrationGuide : the owner team accepts a guide proposed, its explanation as corrected, which publishes it
    RejectMigrationGuide : the owner team rejects a guide proposed, which publishes nothing
  section Query
    ReviewMigrationGuides : the guides proposed for each breaking change of an API, in the review of its owner team
    ReadMigrationGuides : the guides published of an API, for every signed-in person
  section Read Model
    MigrationGuidesReviewViewModel : the team reviewing, each guide proposed, accepted or rejected
    PublishedMigrationGuidesViewModel : each guide published, its explanation, its calls and its review
```

## Propose the guides of the breaking changes

Context: Catalogue. A rule of the domain (`MigrationGuides`, `KiotaCalls`), applied by each slice below to what the last pass kept; nothing is stored until a review.

- **One guide per breaking change.** Each change of a comparison kept, proposed or merged, whose verdict of `diff.classifier v1` is breaking gets one guide; a compatible or risky change gets none. The classification is the comparison's, never redone.
- **Its identifier.** `MigrationGuideId` (new): the first 16 hexadecimal digits of the SHA-256 of the API, the repository and number of the pull request, the print of the shape proposed, the operation and the change (part, location, kind, value, sign). A new head that changes the shape proposed gives new guides, to review again; one that does not keeps them.
- **The call before and after (Q2).** From the first verified example of the operation that illustrates the change, in the order the pass kept them: an example a person reviewed and whose last test in Microcks passed, its request kept beside the operations. The call is written as the .NET client of Kiota names it: each segment of the path a property in Pascal case, a segment that is only a path parameter an indexer holding the example's value, then the HTTP method followed by `Async`, the body a target-typed object initializer of the example's members (`await client.Payments["pay-7731"].Refunds.PostAsync(new() { … });`), the query parameters set in the request configuration. The template does not depend on the generator of EP-004 and is not compiled.
  - a request property added or now required: the call before without it, after with the example's value; an example without that property does not illustrate the change;
  - a request property removed: before with it, after without it;
  - a query parameter added or now required: the same, on the query of the example;
  - an operation removed: the call before, and no call after;
  - any other breaking change (a response, a type, a value): the call is the same before and after, the explanation says what to adapt.
- **No verified example (Q3).** A breaking change no verified example illustrates still gets its guide, without call, marked « aucun exemple vérifié pour illustrer ce changement ».
- **Never a value of the traffic (NFR-02).** Only the requests of verified examples are read; an example the team's rule accepted, one never replayed or whose last test failed, an example drawn from traffic that no test verified, are never read, whatever they hold.
- **Deterministic (Q1).** No AI writes a guide; the explanation proposed is written by the page from the change (« champ obligatoire reason ajouté à la requête »). Should an AI ever draft one, its text goes in a block of its own marked « rédigé par l'IA », published only with the review, as in phase 1.

## Review the guides of an API

Context: Catalogue. Trigger: a signed-in person opens the « Changements » page of an API (`GET /api/portal/apis/{name}/migration-guides/review`); the teams of their identity are read, no team space is asked.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReviewMigrationGuides` (new) | `Api: ApiName`, `Teams: list of TeamSpaceId` (the caller's) |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the comparisons of the API, its owner and its delivered examples, as the last pass kept them |
| Reads | Gateway | `IKeptApiOperationsGateway.ExampleRequestsOf` | the requests of the reviewed examples of its version in force |
| Reads | Gateway | `IKeptMigrationGuideReviewsGateway.Read` (new) | the reviews of the guides of the API |
| Outcome | Read Model | `MigrationGuidesReviewViewModel` (new) | `Team: TeamSpaceId?` (the owner team of the caller reviewing; none when the caller belongs to no owner team), `Guides: list of MigrationGuideViewModel` (`Id`, `CurrentVersion`, `ProposedVersion`, `Operation` (its `operationId` or `VERB /path`), `Key` (`VERB /path`), `Change: ApiChangeViewModel`, `Calls: MigrationCallsViewModel?` (`Example`, `Before`, `After?`), `State: proposed \| accepted \| rejected`, `Explanation: text?` (accepted only), `ReviewedBy: TeamSpaceId?`, `ReviewedAt: date?`), the most recent comparison first, in the order of its changes |

Rules:

- **Owner team only.** The guides proposed are read by a member of a team that owns the API; any other caller, a common API or one of an unknown owner gets none (`Team` none, no guide): another team's review is indistinguishable from none.
- An accepted guide shows what was accepted (explanation and calls), « relu par payments-team le 2026-12-10 »; a rejected one « guide de migration non publié », like a guide still proposed.

## Accept or reject a guide

Context: Catalogue. Trigger: a member of the owner team accepts (`POST /api/portal/apis/{name}/migration-guides/{guide}/accept`, body `{ "explanation": "…" }`) or rejects (`POST …/{guide}/reject`) a guide of the review.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AcceptMigrationGuide` (new) | `Api: ApiName`, `Guide: MigrationGuideId`, `Teams: list of TeamSpaceId`, `Explanation: GuideExplanation` (the text accepted, as corrected) |
| Trigger | Command | `RejectMigrationGuide` (new) | `Api: ApiName`, `Guide: MigrationGuideId`, `Teams: list of TeamSpaceId` |
| Reads | Gateway | as `ReviewMigrationGuides` | the guide proposed, computed again, and whether it was already reviewed |
| Reads | Clock | `TimeProvider` | the date of the review |
| State change | Journal | `IMigrationGuideJournalGateway.Record` (new) | `MigrationGuideReview` (new): the guide, its reviewer `GuideReviewer` (the owner team, the date) and, once accepted, its `PublishedGuide` (the explanation and the calls accepted); none once rejected. `<foundry.decisions.directory>/.catalogue/migration-guides.jsonl`, one line per review, appended; or one row of `migration_guide_reviews` in the database of the state (SQLite or PostgreSQL), the same line; never rewritten |
| Refusal | Exception | `MigrationGuideNotFound` (404) | `[api, guide]`: no guide of that identifier proposed now, or the caller in no owner team |
| Refusal | Exception | `MigrationGuideAlreadyReviewed` (409) | `[api, guide]`: a review is final |
| Refusal | Exception | `MalformedRequest` (400) | `explanation`: missing, blank or beyond 4000 characters |

Rules:

- **Nothing published without the owner team.** Only an accepted guide is published, as it was accepted: its explanation as corrected and its calls; the examples changing later change it no more. A rejected guide publishes nothing.
- The reviewer is the first owner team of the API the caller belongs to; the date is the clock's.

## Read the published guides of an API

Context: Catalogue. Trigger: a signed-in person reads the guides of an API (`GET /api/portal/apis/{name}/migration-guides`), whatever their team; the page « Changements » shows them with EP-003-S09.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadMigrationGuides` (new) | `Api: ApiName` |
| Reads | Gateway | `IKeptCatalogueGateway.Read`, `IKeptMigrationGuideReviewsGateway.Read` | the comparisons kept and the reviews |
| Outcome | Read Model | `PublishedMigrationGuidesViewModel` (new) | `Guides: list of MigrationGuideViewModel`, each `accepted`, of a comparison still kept |

Observed: per guide, `id`, `currentVersion`, `proposedVersion`, `operation`, `key`, `change` (`part`, `location`, `kind`, `value`, `sign`, `verdict`), `calls` (`example`, `before`, `after`) or `null`, `state`, `explanation`, `reviewedBy`, `reviewedAt`; the review adds `team`. The « Changements » page of acme-payments, opened by Inès of payments-team, shows under the comparisons « Guides de migration à relire », per guide « refunds.create · champ obligatoire reason ajouté à la requête », « Avant (v2.4.1) » `await client.Payments["pay-7731"].Refunds.PostAsync(new() { Amount = 1250, MerchantReference = "CHK-20931" });`, « Après (v3.0.0) » the same with `Reason = "duplicate"`, « tiré de l'exemple vérifié « remboursement partiel » », the explanation to correct, « Accepter et publier » and « Rejeter »; then « relu par payments-team le 2026-12-10 » or « guide de migration non publié ». Karim of checkout-team sees no guide to review.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Propose the guides of the breaking changes, Review the guides of an API | #556 AC-01 (a guide before / after in C#, the values of the verified example), AC-02 (no guide for a compatible change), AC-05 (no value of the traffic); decisions Q1 (deterministic), Q2 (the template of the Kiota names), Q3 (a guide without call when no verified example) |
| Accept or reject a guide, Read the published guides of an API | #556 AC-03 (published as corrected, « relu par payments-team le 2026-12-10 »), AC-04 (rejected: nothing published, « guide de migration non publié », nothing for checkout-team), AC-05 (the published guide holds no value of the traffic) |
