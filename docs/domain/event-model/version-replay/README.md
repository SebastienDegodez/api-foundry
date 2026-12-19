# Replay of a proposed version

As soon as a pull request proposes a new version of a contract, Foundry writes in git the verified examples of the
version in force as examples of the new version, and proposes them in a replay pull request in the repository of the
owner team; once that pull request is merged, the importer of Microcks imports them. The « Changements » page of the API
shows the replay pull request, dated, with the number of examples it carries, imported or not, and the date of its last
verification, « ancienne » beyond the staleness threshold of the instance (FR-302, NFR-03). Foundry writes nothing in
Microcks and replays nothing itself: Microcks replays, the team's CI launches the test, Foundry prepares the inputs and
reads (decisions of 2026-12-08 and 2026-12-09).

Contexts: [Catalogue](../catalogue.md), which reads the comparisons of the proposed versions it keeps
([API catalogue](../api-catalogue/README.md)) and the verified examples of each API ([Reviewed and delivered
examples](../reviewed-examples/README.md)); it reads Microcks through its port `IReplayExamplesGateway` (new) and opens
the replay pull request through its port `IReplayPullRequestsGateway` (new), whose adapter translates it into the
delivery of a pull request the forges of [Pull request delivery](../pull-request-delivery/README.md) already open (GitHub,
Azure DevOps), in the language of the owner team (Team context's published `ITeamSpaceSettings`). PRD: FR-301, FR-302,
NFR-02, NFR-03.

```mermaid
timeline
  title Replay of a proposed version
  section Command
    PrepareVersionReplays : in each pass of the projection, after ProjectApiExamples, the replay of each version proposed
  section Query
    ReadApiChanges : the « Changements » page, each comparison with its replay, dated by the last pass, stale beyond the threshold
  section Read Model
    VersionReplays : on the internal view of the catalogue, one replay per version proposed, its pull request, its examples and their import
    ApiChangesViewModel : the comparisons with their replay, VerifiedAt, Stale
  section Command
    ProjectReplayTests : in each pass, after PrepareVersionReplays, the last replay test the team's CI launched in Microcks, read only
  section Read Model
    ReplayTest : on each replay, the date of the test and, by operation, the examples that fail and the samples refused out of those replayed
```

## Prepare the replay of a proposed version

Context: Catalogue. Trigger: each pass of the projection of the catalogue, under its lock, after `ProjectCatalogue` and
`ProjectApiExamples`, so that it reads the comparisons and the verified examples of the same pass. The versions to open
(`InternalCatalogue.ReplaysToOpen`) and the replays to rewrite (`InternalCatalogue.ReplaysToRewrite`, `ReplayToRewrite`)
come from one `ReplaySource` per version proposed: its most recent comparison, its pull request still open, and the entry
in force.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `PrepareVersionReplays` (new) | `Pass: PassId` |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` the pass just wrote: its comparisons, the examples of each entry with their last test, and the replays kept (`VersionReplays`); none before the first pass |
| Reads | Gateway | `IReplayExamplesGateway.ExamplesOf` (new) | for a version of an API (`ApiIdentity`), the examples Microcks imported for it, each `ReplayableExample` (operation, name, request — parameters, headers, body —, response — status, media type, headers, body); none when Microcks holds no such version; read only, with Foundry's read-only service account (`GET /api/services/{name}:{version}?messages=true`) |
| Reads | Clock | `TimeProvider` | the date of the opening, and of the import seen |
| Writes | Gateway | `IReplayPullRequestsGateway.Open` (new) | `ReplayDelivery` (new): the pull request that proposes the version (`PullRequestKey`), the version replayed (`ApiIdentity`, the version proposed), the version in force, the owner of the API, and `ReplayedExamples` (new): the examples to write (`ReplayableExample`, the verified ones only, read in the version in force) and how many were left out because their operation is removed; answers the address of the replay pull request |
| Writes | Gateway | `IReplayPullRequestsGateway.Update` (new) | the same `ReplayDelivery`, for a version proposed again before its merge (Q2): the replay pull request open from its branch rewritten; answers its address, none when none is open from that branch |
| State change | Read Model | `InternalCatalogue` | `VersionReplays` (new, first-class collection, beside the comparisons of the pass) of `VersionReplay` (new): its `ReplayedProposal` (the version replayed, `ApiIdentity`, and the `ComparisonPrint` of the comparison it last wrote its examples for, Q2), its `ReplayOpening` (address, opened at) and its `ReplayImport`: the `ReplaySelection` (the examples written, by operation and name, and the number left out) and when they were seen available on the mock of the version replayed (`ImportedAt?`) |
| Writes | Gateway | `ICatalogueStoreGateway.Write` | `.catalogue/internal.json`, or the row of `catalogue` in SQLite or PostgreSQL: the same document, `replays` beside `comparisons`, absent when none |

Rules:

- **Triggered by the proposal.** A comparison kept by the pass, its pull request still open, whose version has no replay
  yet, gets one: Inès asks nothing. A version that the comparison says has the shape and the version in force proposes
  nothing, as before.
- **Verified examples only (FR-302).** The examples of the version in force a person reviewed and whose last test in
  Microcks passed (`DeliveredApiExample.Verified`); an example « relu et livré » never replayed, one whose last test
  failed, one the team's rule accepted, never.
- **Removed operations (Q1, reversible).** A verified example of an operation the comparison says is removed in the new
  version (a change `operation`, `removed`) is not written; the replay counts it apart, « N exemples d'opérations
  retirées, non rejoués », in its pull request and on the page.
- **Nothing to replay.** A version in force without a verified example of a kept operation opens no replay pull request.
- **One replay per version proposed, rewritten when proposed again (Q2, reversible).** The replay is keyed by the API and
  the version proposed: the same version proposed again opens no other pull request; the replay found on its branch
  (`foundry/replay/<api>-<version>`) is kept. When the most recent comparison of that version, its pull request still
  open, compared other shapes than the one the replay last wrote for (a new proposal of the same version before its
  merge), and the examples are not imported yet, the replay pull request open from that branch is rewritten: one more
  commit writes the examples file again on the branch, and its description counts the examples written and those left
  out (Q1) anew; the page shows the new numbers, the pull request keeps its address and its opening date. The same
  examples rewrite nothing on the forge; no pull request open from that branch any more (merged or closed), the replay
  keeps the examples it wrote. A pull request that proposes another version gets another replay.
- **In git, the format of phase 1.** One APIExamples `mocks.microcks.io/v1alpha1` file, `metadata.version` the version
  replayed, at `examples/<api>-<version>.examples.yaml`, as the delivered examples of phase 1; the examples keep their
  operation, their request and their response as Microcks imported them for the version in force, and their name
  behind the prefix `ex-` (`ex-remboursement-01`), so that the result of the replay test tells them from the traffic
  samples (Q5 of the replayed impact).
- **Where.** In the repository of the proposing pull request (the bound repository of the API, its owner team's), from
  the branch that pull request targets, by the forge of that repository (GitHub, Azure DevOps), with the rights the
  delivery of a proposal already needs. Title « Rejeu acme-payments 3.0.0 » (« Replay acme-payments 3.0.0 » in English),
  in the language of the pull requests of the owner team.
- **Imported only once on the mock (AC-03).** The merge of the replay pull request is never read as an import: at each
  pass, Foundry reads in Microcks the examples of the version replayed, and the replay is « disponible sur le mock »
  only once every example it wrote is there, dated by the pass that saw it; before, « pas encore importés », whatever the
  pull request became.
- **Never in Microcks.** No request of Foundry writes in Microcks or launches a test, before or after the merge.
- **Failures.** A forge or a Microcks out of reach leaves the replay as it was, the next pass tries again; it never stops
  the other replays nor the pass.
- **Kept with its comparison.** A replay is kept as long as the comparison of its version is kept (proposed, or merged
  until the next version); a comparison withdrawn withdraws it from the page.
- **Names and numbers only** on the internal view: never a value of an example (NFR-02); the values travel from Microcks
  to the forge only.

Observed: the replay pull request on the forge, « Rejeu acme-payments 3.0.0 », from the branch
`foundry/replay/acme-payments-3.0.0`, writing `examples/acme-payments-3.0.0.examples.yaml` with the 61 verified examples
of v2.4.1, its description counting them and, when there are, the examples of removed operations left out; the version
proposed again with other operations, one more commit on that branch and its description counted anew; no request of
Foundry to Microcks but `GET`.

## Add traffic samples to the replay

Context: Catalogue, reading Test design's published `IDesignTrafficSamples` (new) and `IDesignOperationTraffic` through its
port `IReplayTraffic` (new). Trigger: the opening or the rewrite of a replay, in the same pass (above). The traffic comes
from the reception of phase 1 (masked by the sender, kept in memory for the team's retention) and from the counts every
replica keeps in the shared store ([Traffic counts](../traffic-counts/README.md)).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Port | `IReplayTraffic.ObservedAsync` (new) | for the version in force (`ApiIdentity`) and its owner, the window of the staleness threshold ending at the pass: `ReplayTraffic` (new), for each operation the calls counted by every replica, and the samples of its equivalence classes (`TrafficSample`: a `ReplayableExample`, the calls of its class, the algorithm `traffic.dedup` and its version) |
| Reads | Query | `IDesignTrafficSamples.SampledSinceAsync` (new, Test design) | the classes of the calls the team space received since the start of the window ([Traffic deduplication](../traffic-deduplication/README.md)), one sample each, each body value the sender masked replaced ([Unstable and masked fields](../unstable-and-masked-fields/README.md)) |
| Writes | Gateway | `IReplayPullRequestsGateway.Open`, `Update` | `ReplayedExamples` with its `Samples` beside the verified examples |
| State change | Read Model | `InternalCatalogue` | `ReplaySelection.Traffic` (new): `SampledAt` and, per operation touched, its samples by name and the calls they represent |

Rules:

- **Touched operations only.** Each operation the comparison changes and does not remove gets the samples of its
  classes; an operation not touched gets none.
- **One sample per class, at most 5 (Q3).** The classes of the most calls first, ties by the content of their sample
  (never by the order the log kept them in), named after their rank and the calls of their class, `trafic-1-400-appels`,
  `trafic-2-300-appels`… under their operation (Q5 of the replayed impact: the prefix `trafic-` tells them from the
  verified examples, the calls let the result of the replay test count the calls a refused sample represents); over the staleness window of the instance
  (`foundry.catalogue.stale-after`, 7 days by default).
- **Calls represented (Q2).** The calls of the operation every replica counted in the shared store over the window,
  never fewer than the calls of the classes sampled. The samples come from the traffic the replica that runs the pass
  still keeps: the shared store keeps no value. The count stands for the traffic of the operation, not for the classes
  written alone.
- **No traffic observed.** An operation of no call counted gets no sample: « pas de trafic observé ».
- **Masked values replaced (E2.15).** A body value the sender masked takes a synthetic value of the same format, as for
  the traffic candidates; a sample that still holds a masked value (no seed, no rank resolves it, a masked path or query
  parameter) is never written: no mark of masking reaches git.
- **Nothing in clear that may be personal or secret (NFR-02).** A sample whose call shows, unmasked, a value shaped as
  personal data (an e-mail, a phone, a card or an IBAN number), a secret or a field named as a credential is never
  written; no request header of the traffic is written but `Content-Type` and `Accept`.
- **One team space.** The samples come from the traffic of the first team of the owner, by name: an API of several teams
  is sampled from one.
- **Cited.** The body of the replay pull request lists each sample with its operation, the calls of its class and the
  algorithm that produced it, `traffic.dedup` and its version.
- **Never in Microcks, reviewed in the pull request (Q1).** The samples travel to the forge only; the review of the replay
  pull request by the owner team is the review.
- **Counts only** on the internal view: names, numbers and a date, never a value (NFR-02).

Observed: the replay pull request of the proposed version writes, under `POST /refunds`, `trafic-1-400-appels` to
`trafic-5-100-appels` beside the verified examples, `iban` a French IBAN whose key is valid written by groups of four,
`amount` 2500; its body lists each sample with its operation, the calls of its class and the algorithm.

## Read the replay on the « Changements » page

Context: Catalogue. Trigger: `GET /api/portal/apis/{name}/changes` (`ReadApiChanges`, unchanged entry point).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiChanges` | `Api: ApiName` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the internal view of the last pass |
| Reads | Setting | `StalenessThreshold` | `foundry.catalogue.stale-after` (`P7D` by default, Q3), the threshold of the catalogue |
| Reads | Clock | `TimeProvider` | the moment of the reading |
| Outcome | Read Model | `ApiChangesViewModel` | each `OperationChangesViewModel` with `Samples: TrafficSamplesViewModel?` (new: `Samples: int`, `Calls: int`, `SampledAt: date`), none for an operation the replay did not sample; as before, plus `VerifiedAt: date?` (the date of the last pass) and `Stale: bool`; each `VersionComparisonViewModel` with `Replay: VersionReplayViewModel?` (new: `Address: url`, `OpenedAt: date`, `Examples: int`, `Withdrawn: int`, `ImportedAt: date?`), none while no replay was opened |

Rules:

- **Dated.** The page shows the date of the last pass, « vérifiée le 2026-12-20 », and, strictly beyond the threshold,
  « ancienne », as the catalogue does (NFR-03).
- **The replay as kept.** « PR de rejeu ouverte le 2026-12-10 · 61 exemples, pas encore importés », linked to its
  pull request; once imported, « 61 exemples disponibles sur le mock de la v3.0.0 depuis le 2026-12-10 à 11:20 » (Q4,
  reversible); « 3 exemples d'opérations retirées, non rejoués » when some were left out (Q1).
- **Traffic samples, counts only.** Under each operation sampled, « 5 échantillons de trafic · 1 240 appels
  représentés · le 2026-12-09 », or « pas de trafic observé »; the same in the Markdown of the page; never a body nor a
  value (NFR-02).
- Reading never reads Microcks nor the forge.

Observed: `verifiedAt`, `stale`, and on each comparison `replay` (`url`, `openedAt`, `examples`, `withdrawn`,
`importedAt`), `null` while none was opened (`GET /api/portal/apis/{name}/changes`). The page shows, under « v2.4.1 →
v3.0.0 », « PR de rejeu ouverte le 2026-12-10 · 61 exemples, pas encore importés » linked to the replay pull request,
then « 61 exemples disponibles sur le mock de la v3.0.0 depuis le 2026-12-10 à 11:20 »; and under the title « vérifiée
le 2026-12-20 », with « ancienne » beyond the threshold.

## Read what the replay breaks

Context: Catalogue. Trigger: each pass of the projection of the catalogue, under its lock, after `PrepareVersionReplays`.
The team's CI launches, in Microcks, the test of the version proposed against its mock, once the replay pull request is
merged and imported; Foundry launches nothing and only reads the result (FR-302, decisions of 2026-12-08 and 2026-12-09).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ProjectReplayTests` (new) | `Pass: PassId` |
| Reads | Gateway | `ICatalogueStoreGateway.Read` | the `InternalCatalogue` of the pass: each replay kept, with the most recent comparison of its version, which names the version in force |
| Reads | Gateway | `IReplayTestsGateway.LastAsync` (new) | for the version replayed (`ApiIdentity`) and the name of its test, `rejeu-<version in force>` (`rejeu-2.3.0`, Q4): the most recent finished test of that name Microcks holds for the service of that version, as `ReplayTest` (new); none when it holds none; read only, with Foundry's read-only service account (`GET /api/services/{name}:{version}`, `GET /api/tests/service/{id}`) |
| State change | Read Model | `InternalCatalogue` | on each `VersionReplay`, its `ReplayTest` (new): `TestedAt` (the launch of the test) and, per operation, `ReplayTally` (new) of the examples (replayed, failing) and of the samples (replayed, refused, calls the refused ones represent) |
| Writes | Gateway | `ICatalogueStoreGateway.Write` | the same document, `test` on the replay, absent before any; nothing when no replay changed |

Rules:

- **Bound to the version by its name (Q4).** A test is read for the replay of a version when Microcks holds it for the
  service of that version (`acme-payments:3.0.0`) and its name is `rejeu-<version in force>`. Microcks keeps no name of
  its own on a test: the name is the value of the header `X-Foundry-Test-Name` that the CI sets for every operation
  (`operationsHeaders.globals`) when it launches the test. A test of another name, or of none, is never read; a test still
  running is not read.
- **Told apart by their prefix (Q5).** Each request the test replayed counts by its name: `ex-` an example, `trafic-` a
  traffic sample, whose name carries the calls of its class (`trafic-1-400-appels`); another name counts for nothing.
- **Failing, out of those replayed (Q3).** By operation: the examples that fail out of the examples replayed, the samples
  refused out of the samples replayed and the calls the refused samples represent.
- **Kept until another test.** A Microcks out of reach, or holding no such test any more, leaves the replay with the test
  it read last; a replay rewritten for a new proposal of its version (Q2 of the replay) starts with none.
- **Never in Microcks.** No request of Foundry writes in Microcks or launches a test.
- **Counts only (NFR-02).** The internal view keeps the date and the counts, never the name of a request, a message of
  Microcks nor a value of an example or a sample.

Observed: on the replay of acme-payments v3.0.0, the test `rejeu-2.3.0` launched on 2026-12-11 at 10:42: for
`POST /refunds`, 61 examples replayed of which 17 fail, 12 samples replayed of which 4 are refused, representing 1 530
calls; for `GET /refunds/{refundId}`, 23 examples and 6 samples, none failing; no request of Foundry to Microcks but `GET`.

## Show the replayed impact on the « Changements » page

Context: Catalogue. Trigger: `GET /api/portal/apis/{name}/changes` (`ReadApiChanges`, unchanged entry point).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadApiChanges` | `Api: ApiName` |
| Reads | Gateway | `IKeptCatalogueGateway.Read` | the internal view of the last pass, its replays and their test |
| Reads | Setting | `StalenessThreshold` | `foundry.catalogue.stale-after` (`P7D` by default, Q6) |
| Reads | Clock | `TimeProvider` | the moment of the reading |
| Outcome | Read Model | `ApiChangesViewModel` | on each `VersionReplayViewModel`, `TestedAt: date?` (new), none while no test was read; on each `OperationChangesViewModel`, `Replayed: ReplayedImpactViewModel?` (new: `Examples`, `FailedExamples`, `Samples`, `RefusedSamples`, `RefusedCalls`), none when the test replayed nothing of it; `Stale` also true when a test shown is older than the threshold |

Rules:

- **The column « Impact rejoué »**, beside each operation: « 17 exemples sur 61 échouent », « 4 échantillons de trafic
  sur 12 refusés (400), représentant 1 530 appels », both when both, or « compatible » when every example and sample
  replayed passed, followed by the date of the test, « · 2026-12-11 10:42 ».
- **Never « compatible » without a replay (Q2).** While no test was read for the replay, or the test replayed nothing of
  the operation, « pas encore rejoué », with the date of the replay pull request when there is one, « pas encore rejoué ·
  PR de rejeu du 2026-12-10 ».
- **Dated, « ancienne » beyond the threshold (NFR-03, Q6).** The column keeps the result and the date of the test it was
  read from; when that date is older than the threshold of the instance, strictly, the page is « ancienne ».
- **Counts only (NFR-02).** Never the name of an example, a value of an example or of a sample.
- Reading never reads Microcks nor the forge.

Observed: `replay.testedAt` and, on each operation, `replayed` (`examples`, `failedExamples`, `samples`,
`refusedSamples`, `refusedCalls`), `null` before any test (`GET /api/portal/apis/{name}/changes`); the page shows, beside
refunds.create, « 17 exemples sur 61 échouent · 4 échantillons de trafic sur 12 refusés (400), représentant 1 530 appels ·
2026-12-11 10:42 », beside refunds.get « compatible · 2026-12-11 10:42 », and « ancienne » once the test is older than the
threshold.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Prepare the replay of a proposed version | #555 AC-01 (a replay pull request with the verified examples), AC-02 (only the verified ones), AC-03 (imported only once on the mock, nothing written in Microcks); Q1, Q2 |
| Add traffic samples to the replay | #558 AC-01 (a sample per class of the touched operation, cited), AC-02 (masked values replaced), AC-04 (no traffic, no sample); Q1, Q2, Q3 |
| Read the replay on the « Changements » page | #558 AC-03, AC-04, AC-05 (counts, dated, never a value); #555 AC-03, AC-04 (dated, its number of examples, its address), AC-05 (« vérifiée le », « ancienne » beyond the threshold); Q3, Q4 |
| Read what the replay breaks | #559 AC-01 (examples failing, dated), AC-02 (samples refused, calls represented), AC-03 (« compatible »), AC-04 (counts only, nothing written in Microcks); Q1, Q3, Q4, Q5 |
| Show the replayed impact on the « Changements » page | #559 AC-01, AC-02, AC-03, AC-04, AC-05 (« ancienne » beyond the threshold); Q2, Q6 |
