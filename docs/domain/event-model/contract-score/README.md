# Points of a contract

Each API of the catalogue shows how easy its contract is to use, for an agent and for a person: two totals of points, counted by one
[grid](grid.md) for the whole instance. The points inform and improve; they block neither a pull request nor a pipeline.

Context: [Contract scores](../contractscores.md), which reads the contracts and the readers of an API from the [Catalogue](../catalogue.md).

```mermaid
timeline
  title Points of a contract
  section Command
    ScoreContracts : each pass of the catalogue scores the contracts whose text or whose grid changed
  section Query
    ReadContractScore : the « Qualité » tab of the page of an API
    ReadContribution : what Foundry and Microcks add, under these points
  section Read Model
    ContractScoreViewModel : both totals for the company, the points of each criterion for the owner team
    ContributionViewModel : the total for the company, the points of each need for the owner team
```

## Three rules

- **One grid, no exception.** No team, no setting changes it. A contract has the same points in every team and on every pass: each criterion is
  a check of the document, without AI and without calling the API.
- **Apart from the audit.** The [audit](../contract-audit/README.md) lists the problems by the rules a team chose; the points follow the grid.
  Neither reads the other.
- **No status while the grid is incomplete.** The page says so: only the family « Understand » is counted.

## Score the contracts

Trigger: the end of each pass of the catalogue, before the SDK repositories follow the contracts.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ScoreContracts` | `PassId` |
| Reads | Port | `IScorableContracts` | the APIs with an OpenAPI contract the last pass kept, and the text of each, from the published `IKeptContracts` of the catalogue |
| Reads | Gateway | `IContractReadingsGateway` | the text as `ContractToScore`: its words (`ContractWording`) and its exchanges (`ContractExchanges`); none when it cannot be read |
| Decides | Domain service | `ScoringGrid.Score` | `ContractScore`: for each audience, the `Points` of each criterion that applies |
| State change | Gateway | `IScoreStoreGateway.Write` | `KeptScore`: the version, the print of the text, the version of the grid, the date and the points |

Rules:

- **Only what changed is scored.** A text already scored by the grid in force keeps its points and their date.
- **An unreadable contract keeps the last points**, with their date.
- **One API never stops the others.** What fails for one is told in the log with its name (`ContractNotScored`), once the others are scored.
- **No points** for an API of events, for GraphQL or gRPC, and for a contract only [proposed](../proposed-contracts/README.md) from the traffic,
  even when the API had some before.

## Read the points

Trigger: `GET /api/portal/apis/{name}/score`, « Points du contrat », first in the tab « Qualité ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadContractScore` | `Api: ApiName` |
| Reads | Port | `IScoreReaders` | what the person reads (`ScoreAccess`), from the published `IApiReaders` of the catalogue |
| Reads | Port | `IScorableContracts` | whether the API still has an OpenAPI contract |
| Reads | Gateway | `IKeptScoresGateway` | the last `KeptScore` of the API |
| Refusal | Exception | `NotAnInternalUser` (403) | a partner: the points never leave the company |
| Outcome | Read Model | `ContractScoreViewModel` | `Version`, `ScoredAt`, `Agents` and `Humans` (`Earned`, `Possible`, `Criteria`) |

| Person | What they read |
| --- | --- |
| Member of an owner team | both totals and the points of each criterion |
| Anyone else in the company | both totals; anyone too while the owner of the API is unknown |
| Someone who does not see the API, an API without owner or a deleted one | nothing (204), as for an API without points |
| Partner, reader signed out, personal token | refused |

## Read what Foundry and Microcks add

Trigger: `GET /api/portal/apis/{name}/contribution`, « Avec Foundry et Microcks : +5 », under the points of the contract.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadContribution` | `Api: ApiName` |
| Reads | Port | `IScoreReaders` | what the person reads, the same as for the points of the contract |
| Reads | Port | `IApisInUse` | `ApiInUse`: the operations the mock answers, those with a reviewed example, its last traffic compared, whether its last change was told, whether a team owns the API now, from the published `IApiCoverages` of the catalogue; whether it has an SDK, from the published `ISdkLinks` of the client generation |
| Decides | Domain service | `ContributionGrid.Count` | `Contribution`: the `Points` of each [need](grid.md#what-foundry-and-microcks-add) that applies |
| Refusal | Exception | `NotAnInternalUser` (403) | a partner |
| Outcome | Read Model | `ContributionViewModel` | `Earned`, `Possible`, `TrafficComparedAt`, `Needs` for the owner team alone |

Rules:

- **Apart from the score.** It is read by itself: neither changes nor hides the other.
- **Counted when read**, from what the passes of the catalogue kept beside each operation: whether Microcks held an example of it, and whether it held
  one a person reviewed and a merged pull request delivered; and, for the version, its last comparison with its traffic and whether the change from the
  version before was told.
- **The last comparison with the traffic outlives the window**: a pass without traffic, or that could not read every count and every decision, keeps
  the one before, with its date. Without one before, there is no total: until traffic is read whole when some was seen, else until a pass reads
  everything.
- **A pass that cannot read leaves what the last one told**: Microcks does not answer, a journal of the deliveries does not open, or one of its lines
  cannot be read. The operations are kept by version: an API that leaves the catalogue and comes back in the same version finds them again.
- **The owner and the SDK repositories are read when asked**: an assignment, a repository given or revoked counts at once. While nobody can tell one of
  them, there is no total, even after a good pass; a store out of reach answers an error, never 0.
- **No total on a doubt** (204): before the first pass that could read everything, or while an operation added since was never read.

## Storage

| Storage | Points |
| --- | --- |
| Files | `.catalogue/scores/<digest of the name>.json`, one per API, rewritten |
| SQLite, PostgreSQL | table `contract_scores`, one row per API |

A score is computed again from its contract: losing it, or finding it damaged, costs one pass and no decision. It holds the codes of the
criteria and numbers, never a text of the contract.

## Limits

- The points check that a description is there, not that it is clear.
- They wait for the next pass of the catalogue: a contract just imported shows its former points until then.
- Only the last points are kept: why they rose or fell is not told yet.
- A line of the journal of the deliveries that cannot be read stays there: until someone repairs or removes it, the reviewed examples keep their last
  known points on every API. Foundry warns of it at each reading; the pages go on showing the examples of the other lines.
- A line of the SDK repositories that cannot be read hides the total of every API without another one, until someone repairs it.
- Counts of the traffic that cannot be read do not say which API they were about: until they are repaired, or replaced, every API without a former
  comparison shows no total. An API only they knew then has 0 out of 10, as one never compared, when they are removed or empty.
- A first traffic read in part, then gone from the window, leaves no total until the next traffic.
- A version that left Microcks before the first pass of Foundry is not a previous version. The comparisons without a breaking change that a former
  version of Foundry dropped are not found again: their change has 0 out of 5, or leaves the total while the next version is compared.
- During a rolling upgrade, or after going back to a former version, a replica of that version forgets the last comparison with the traffic and the
  changes told: the traffic of the window is compared again at the next pass; an older result is lost.
- What Foundry and Microcks add has no history of its own, and is not on the card of the catalogue yet.

## Traceability

The PRD does not hold these points: the maintainer decided them on 2026-12-27, and they complete it. They judge the quality of a contract,
never the conformity of an implementation (principle 7).

| Criterion | PRD | Story |
| --- | --- | --- |
| The company reads the points for the agents and for the humans, and that the grid is under construction | none | #971 AC-01 |
| The owner team alone reads the points of each criterion | A4.2, A5.2 | #971 AC-02 |
| Examples added to the contract give their points at the next pass | none | #971 AC-03 |
| An API of events has no points | none | #971 AC-04 |
| An unreadable contract keeps the last points and their date | none | #971 AC-05 |
| The company reads what Foundry and Microcks add, apart from the points of the contract | none | #980 AC-01 |
| Reviewed, delivered and imported examples raise it, not the points of the contract | FR-104 | #980 AC-02 |
| An example the rule of a team accepted is not a reviewed one | FR-104 | #980 AC-03 |
| Observed traffic whose every gap is accepted or corrected gives ten points at the end of the pass | FR-102 | #981 AC-01 |
| An API with one version only is counted out of 40 | FR-301 | #981 AC-02 |
| A linked SDK repository gives five points | none | #981 AC-03 |
