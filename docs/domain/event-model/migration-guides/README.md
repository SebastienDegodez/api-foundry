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
    ReadApiChanges : the « Changements » page, each breaking change with its guide published or not (changed)
    WriteChangesContext : that page, or what came into force since a version, written in Markdown for an agent, in a language
  section Read Model
    MigrationGuidesReviewViewModel : the team reviewing, each guide proposed, accepted or rejected
    PublishedMigrationGuidesViewModel : each guide published, its explanation, its calls and its review
    ChangeGuideViewModel : the guide under one breaking change, published and dated, or not published
    Markdown : text/markdown, the « Changements » page for an agent
```

## Propose the guides of the breaking changes

Context: Catalogue. A rule of the domain (`MigrationGuides`, `KiotaCalls`), applied by each slice below to what the last pass kept; nothing is stored until a review.

- **One guide per breaking change.** Each change of a comparison kept, proposed or merged, whose verdict of `diff.classifier v1` is breaking gets one guide; a compatible or risky change gets none. The classification is the comparison's, never redone.
- **No code for a channel.** The guide of a breaking change of an Events API has no call before nor after: Foundry generates no client of a channel. The owner team says in the explanation what to change; its page, its acceptance and its publication are those of a REST API.
- **No code for a GraphQL API.** Alike, the guide of a breaking change of a schema, on an operation or on a type, has no call: the owner team writes its explanation, and its page, its acceptance and its publication are those of a REST API.
- **No code for a gRPC service.** Alike, for a method, a message or an enumeration.
- **Its identifier.** `MigrationGuideId` (new): the first 16 hexadecimal digits of the SHA-256 of the API, the repository and number of the pull request, the print of the shape proposed, the operation and the change (part, location, kind, value, sign). A new head that changes the shape proposed gives new guides, to review again; one that does not keeps them.
- **The call before and after (Q2).** From the first verified example of the operation that illustrates the change, in the order the pass kept them: an example a person reviewed and whose last test in Microcks passed, its request kept beside the operations. The call is written as the .NET client of Kiota names it: each segment of the path a property in Pascal case, a segment that is only a path parameter an indexer holding the example's value written as the contract in force types the parameter (`[42]` for an integer, `[Guid.Parse("…")]` for a UUID, `["pay-7731"]` for a text, and for every case where the type Kiota takes is not known for sure: a type the contract does not say or combines from others (`allOf`, `anyOf`, `oneOf`, several types), a `date-time`, a `duration`, bytes, a value that is not written as the client sends it, such as a UUID in capitals), then the HTTP method followed by `Async`, the body a target-typed object initializer of the example's members (`await client.Payments["pay-7731"].Refunds.PostAsync(new() { … });`), the query parameters set in the request configuration; a query parameter and a member of the body are written as the type the contract declares too (`Guid.Parse("…")`, `DateTimeOffset.Parse("…")`, a `Date`, `450.25M`), but a query parameter of a combined type, a `duration`, bytes, the plain items of a list and the members of a body that is itself a list are written as the example holds them, and an enumeration is not written as the type Kiota names for it. The template does not depend on the generator of EP-004 and is not compiled.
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
| Reads | Gateway | `IKeptApiOperationsGateway.ExampleRequestsOf`, `IKeptApiOperationsGateway.Read` | the requests of the reviewed examples of its version in force, and the types its contract gives the fields of the requests |
| Reads | Gateway | `IKeptMigrationGuideReviewsGateway.Read` (new) | the reviews of the guides of the API |
| Outcome | Read Model | `MigrationGuidesReviewViewModel` (new) | `Team: TeamSpaceId?` (the owner team of the caller reviewing; none when the caller belongs to no owner team), `Guides: list of MigrationGuideViewModel` (`Id`, `CurrentVersion`, `ProposedVersion`, `Operation` (its `operationId` or `VERB /path`), `Key` (`VERB /path`), `Change: ApiChangeViewModel`, `Calls: MigrationCallsViewModel?` (`Example`, `Before`, `After?`), `State: proposed \| accepted \| rejected`, `Explanation: text?` (accepted only), `ReviewedBy: TeamSpaceId?`, `ReviewedAt: date?`), the most recent comparison first, in the order of its changes |

Rules:

- **Owner team only.** The guides proposed are read by a member of a team that owns the API; any other caller, an API without owner or one of an unknown owner gets none (`Team` none, no guide): another team's review is indistinguishable from none.
- An accepted guide shows what was accepted (explanation and calls), « relu par payments-team le 2026-12-10 »; a rejected one « guide de migration non publié », like a guide still proposed.

## Accept or reject a guide

Context: Catalogue. Trigger: a member of the owner team accepts (`POST /api/portal/apis/{name}/migration-guides/{guide}/accept`, body `{ "explanation": "…" }`) or rejects (`POST …/{guide}/reject`) a guide of the review.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AcceptMigrationGuide` (new) | `Api: ApiName`, `Guide: MigrationGuideId`, `Teams: list of TeamSpaceId`, `Explanation: GuideExplanation` (the text accepted, as corrected) |
| Trigger | Command | `RejectMigrationGuide` (new) | `Api: ApiName`, `Guide: MigrationGuideId`, `Teams: list of TeamSpaceId` |
| Reads | Gateway | as `ReviewMigrationGuides` | the guide proposed, computed again, and whether it was already reviewed |
| Reads | Clock | `TimeProvider` | the date of the review |
| State change | Journal | `IMigrationGuideJournalGateway.Record` (new) | `MigrationGuideReview` (new): the guide, its reviewer `GuideReviewer` (the owner team, the date) and, once accepted, its `PublishedGuide` (the explanation, the calls accepted and the kinds of origin of their values, `origins`, never a value); none once rejected. `<foundry.decisions.directory>/.catalogue/migration-guides.jsonl`, one line per review, appended; or one row of `migration_guide_reviews` in the database of the state (SQLite or PostgreSQL), the same line; never rewritten |
| Refusal | Exception | `MigrationGuideNotFound` (404) | `[api, guide]`: no guide of that identifier proposed now, or the caller in no owner team |
| Refusal | Exception | `MigrationGuideAlreadyReviewed` (409) | `[api, guide]`: a review is final |
| Refusal | Exception | `MalformedRequest` (400) | `explanation`: missing, blank or beyond 4000 characters |

Rules:

- **Nothing published without the owner team.** Only an accepted guide is published, as it was accepted: its explanation as corrected and its calls; the examples changing later change it no more. A rejected guide publishes nothing.
- The reviewer is the first owner team of the API the caller belongs to; the date is the clock's.

## Read the published guides of an API

Context: Catalogue. Trigger: a signed-in person reads the guides of an API (`GET /api/portal/apis/{name}/migration-guides`), whatever their team; the page « Changements » shows them under their change (below).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadMigrationGuides` (new) | `Api: ApiName` |
| Reads | Gateway | `IKeptCatalogueGateway.Read`, `IKeptMigrationGuideReviewsGateway.Read` | the comparisons kept and the reviews |
| Outcome | Read Model | `PublishedMigrationGuidesViewModel` (new) | `Guides: list of MigrationGuideViewModel`, each `accepted`, of a comparison still kept |

Observed: per guide, `id`, `currentVersion`, `proposedVersion`, `operation`, `key`, `change` (`part`, `location`, `kind`, `value`, `sign`, `verdict`), `calls` (`example`, `before`, `after`) or `null`, `state`, `explanation`, `reviewedBy`, `reviewedAt`; the review adds `team`. The « Changements » page of acme-payments, opened by Inès of payments-team, shows under the comparisons « Guides de migration à relire », per guide « refunds.create · champ obligatoire reason ajouté à la requête », « Avant (v2.4.1) » `await client.Payments["pay-7731"].Refunds.PostAsync(new() { Amount = 1250, MerchantReference = "CHK-20931" });`, « Après (v3.0.0) » the same with `Reason = "duplicate"`, « tiré de l'exemple vérifié « remboursement partiel » », the explanation to correct, « Accepter et publier » and « Rejeter »; then « relu par payments-team le 2026-12-10 » or « guide de migration non publié ». Karim of checkout-team sees no guide to review.

## Read the guide under each breaking change of the « Changements » page

Context: Catalogue. Trigger: a signed-in person opens the « Changements » page of an API (`GET /api/portal/apis/{name}/changes`), whatever their team; no team space is asked.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiChanges` (changed) | `Api: ApiName` |
| Reads | Gateway | `IKeptCatalogueGateway.Read`, `IKeptApiOperationsGateway` (unchanged) | the comparisons kept, the services calling each operation |
| Reads | Gateway | `IKeptMigrationGuideReviewsGateway.Read` (unchanged) | the reviews of the guides of the API |
| Reads | Clock, setting | `TimeProvider`, `StalenessThreshold` (`foundry.catalogue.stale-after`, 7 days by default) | the moment the page is read, the threshold of the instance |
| Outcome | Read Model | `ApiChangeViewModel.Guide: ChangeGuideViewModel?` (new) | per breaking change: `Published: bool`, and once published `Explanation`, `Calls: MigrationCallsViewModel` (`Example`, `Before`, `After?`), `ReviewedBy`, `ReviewedAt`, `Stale`; none for a compatible or risky change |

Rules:

- **Only a published guide is shown.** The guide of a breaking change is the one Foundry names for that change of that comparison (`MigrationGuideId`); once its owner team accepted it, the page shows it as accepted: its explanation, its calls before and after and the example they are drawn from, « relu par orders-team le 2026-12-08 ». A guide still in review or rejected shows « guide de migration non publié » and nothing else: never a call, never « relu » (principle « rien de non vérifié »).
- **A compatible change calls for no guide.** A change `diff.classifier v1` classes compatible or risky carries neither a guide nor « guide de migration non publié ».
- **Dated and « ancien » (NFR-03).** The guide is dated by its review and is « ancien » once that review is older, strictly, than the staleness threshold of the instance, the one of every page of the portal (Q1): no threshold of its own.
- The section of the published guides apart, under the page, is the owner team's review only: a person of no owner team reads each guide under its change.

Observed: the « Changements » page of acme-orders v2.4.1 → v3.0.0, read by Karim of checkout-team on 2026-12-09, shows under « PENDING retirée de l'énumération status de la réponse » (cassant) « Guide de migration : status sans PENDING », « Avant (v2.4.1) » `if (order.Status == OrderStatus.PENDING) ShowSpinner();`, « Après (v3.0.0) » `if (order.Status is OrderStatus.CREATED or OrderStatus.AWAITING_PAYMENT) ShowSpinner();` and « relu par orders-team le 2026-12-08 »; under « body.customerId devient requis » (cassant) « guide de migration non publié »; under « opération ajoutée » of `GET /orders/{id}/tracking` (compatible) nothing. Reviewed on 2026-10-01 with a threshold of 30 days, the guide reads « relu par orders-team le 2026-10-01 · ancien ».

## Write the « Changements » page for an agent

Context: Catalogue. Trigger: a signed-in person or their agent reads `GET /api/portal/apis/{name}/changes.md`, linked from the page « Changements »; no team space is asked. The entry point reads the page (`ReadApiChanges`), then hands it to `WriteChangesContext`: no use case calls another, and the Markdown never reads anything the page did not. With `?since=`, the same address answers only what came into force since that version, the slice [Read the changes since a version](../agent-context/README.md#read-the-changes-since-a-version-through-api-foundry-mcp).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ReadApiChanges` (as above) | `Api: ApiName` |
| Trigger | Query | `WriteChangesContext` (new) | `Api: ApiName`, `Page: ApiChangesViewModel`, `Language: Language` (from `Accept-Language`) |
| Reads | Port | `IOperationContextWording` (unchanged) | the labels of the page (`ui.changes.*`, `ui.compatibility.change.*`, `ui.migrationGuides.*`) and those of the Markdown alone (`changes.context.*`) |
| Outcome | Read Model | Markdown (`text/markdown; charset=utf-8`) | the title and preamble; « API »: the name in a block, « vérifiée le 2026-12-09 à 08:00 UTC » (« · ancienne » once stale); per comparison « v2.4.1 → v3.0.0 », its pull request or its merge, « comparée le … UTC »; per operation its name and key in a block and its consumers; per change « Changement : … » in a block, then « Classement : cassant »; under a breaking change its guide (« Guide de migration : » and the explanation in a block, « Avant (v2.4.1) : » and « Après (v3.0.0) : » each in a `csharp` block, the example, « relu par orders-team le 2026-12-08 », « · ancien » once stale) or « guide de migration non publié » |

Rules:

- **One source.** The Markdown writes the document the page reads, at the same instant: the same changes, the same classification and the same guides; a test of coherence compares the page and the Markdown of one document of reference and fails as soon as a change, a classification or a guide differs.
- **The words of the page.** The same labels and the same choices (a change written as the page writes it from its verdict); only the hours differ: the page writes the person's time, the Markdown UTC, said so.
- **A text of a contract or of a team stays in its block.** Names, keys, change sentences, explanations and calls are in fenced blocks whose fence outlasts any run of backticks they hold; a version, which its contract also writes, is inline in a heading or a sentence with every mark of Markdown escaped.
- **Only the calls an agent may read.** The calls before and after repeat the values of a verified example: they are written for an agent under the rule of the examples of an operation (`ExampleMaking`), every value from an open origin. The review keeps the kinds of origin of these values (`origins`), and the rule decides at each reading: made stricter, it also closes the guides already accepted. The origins are those of the delivery of the example, while the values are those Microcks holds: they are kept only when one merged pull request alone ever delivered an example of that name and a test replayed it since; otherwise Microcks may still hold the values of another delivery. A review kept without origins, one accepted before Foundry recorded them included, gives its explanation and one sentence instead of the calls, which sends to the page. The page a person reads shows them in every case.
- **A guide whole or not at all.** The changes and their classification are always given. The published guides follow the order of the answer while the whole Markdown stays within 40,000 characters (`AgentAnswerCap`); one that would pass it is replaced by « Guide de migration publié, non donné ici », never confused with « guide de migration non publié », and a last sentence says how many are left out and where they are read. The page shows everything.

Observed: `GET /api/portal/apis/acme-orders/changes.md` in French gives the three changes of acme-orders v2.4.1 → v3.0.0, two « Classement : cassant » and one « Classement : compatible », the guide « status sans PENDING » with its two calls and « relu par orders-team le 2026-12-08 », and « guide de migration non publié » under « body.customerId devient requis ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Propose the guide of a channel | #1135 AC-03 (the owner team writes the guide of a breaking change of an Events API) |
| Propose the guide of an operation or a type of a GraphQL API | #1149 AC-02 (the owner team writes the guide of a breaking change of a schema) |
| Propose the guide of a method or a message of a gRPC service | #1154 AC-03 (the owner team writes the guide of a breaking change of a service) |
| Propose the guides of the breaking changes, Review the guides of an API | #556 AC-01 (a guide before / after in C#, the values of the verified example), AC-02 (no guide for a compatible change), AC-05 (no value of the traffic); decisions Q1 (deterministic), Q2 (the template of the Kiota names), Q3 (a guide without call when no verified example) |
| Accept or reject a guide, Read the published guides of an API | #556 AC-03 (published as corrected, « relu par payments-team le 2026-12-10 »), AC-04 (rejected: nothing published, « guide de migration non publié », nothing for checkout-team), AC-05 (the published guide holds no value of the traffic) |
| Read the guide under each breaking change of the « Changements » page | #557 AC-01 (the guide published, before / after, « relu par orders-team le 2026-12-08 »), AC-02 (« guide de migration non publié », no call, no « relu »), AC-03 (nothing under a compatible change), AC-04 (« ancien » beyond the threshold of the instance); decisions Q1 (the threshold of the portal), Q3 (the calls as accepted) |
| Write the « Changements » page for an agent | #557 AC-05 (the same changes, classification and guides as the page, test of coherence); decision Q2; #927 (the calls an agent may read, a guide never cut) |
