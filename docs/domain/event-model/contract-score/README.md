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
    ReadContractScores : the cards of the catalogue
  section Read Model
    ContractScoreViewModel : both totals for the company, the points of each criterion and how to earn more for the owner team
    ContractScoresViewModel : both statuses of each API, for the company
```

## Three rules

- **One grid, no exception.** No team, no setting changes it. A contract has the same points in every team and on every pass: each criterion is
  a check of the document, without AI and without calling the API.
- **Apart from the audit.** The [audit](../contract-audit/README.md) lists the problems by the rules a team chose; the points follow the grid.
  Neither reads the result of the other; both ask an operation for the same errors.
- **The status follows the share of the points**, under the [limits](grid.md#status) of the grid; the page says which one keeps it lower.

## Score the contracts

Trigger: the end of each pass of the catalogue, before the SDK repositories follow the contracts.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ScoreContracts` | `PassId` |
| Reads | Port | `IScorableContracts` | the APIs with an OpenAPI contract the last pass kept, and the text of each, from the published `IKeptContracts` of the catalogue |
| Reads | Gateway | `IContractReadingsGateway` | the text as `ContractToScore`: its words (`ContractWording`), its exchanges (`ContractExchanges`) and its calls (`ContractCalls`); none when it cannot be read |
| Reads | Port | `IContractExpectations` | the errors each operation is expected to declare and the broken references, published by Contract governance |
| Decides | Domain service | `ScoringGrid.Appraise` | `ContractAppraisal`: the `Improvement`s, and the `ContractScore`: for each audience, the `Points` of each criterion that applies, then the `Readiness`: the level, and the limits that keep it lower |
| State change | Gateway | `IScoreStoreGateway.Write` | `KeptScore`: the version, the print of the text, the version of the grid, the date, the points, the status and the improvements |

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
| Outcome | Read Model | `ContractScoreViewModel` | `Version`, `ScoredAt`, `Agents` and `Humans` (`Earned`, `Possible`, `Percent`, `Status`, `Limits`, `Criteria`, each with its `Family`), `Improvements` (`Criterion`, `Agents`, `Humans`, `Count`, `Places`) |

| Person | What they read |
| --- | --- |
| Member of an owner team | both totals with their status, the points of each criterion and how to earn more |
| Anyone else in the company | both totals with their status; anyone too while the owner of the API is unknown |
| Someone who does not see the API, an API without owner or a deleted one | nothing (204), as for an API without points |
| Partner, reader signed out, personal token | refused |

Rules of the improvements (« Comment gagner des points »):

- **Each gain is counted alone**, the rest of the contract unchanged, and never goes beyond the points left to earn.
- **What brings the most comes first**, for both audiences together; for as many points, what has the fewest places to correct.
- **What the status waits for stays listed**, even when the bonuses leave it no point to bring.
- **Only what applies is asked**: a criterion or a bonus with nothing to judge (no list, no write) is not listed.
- **Each one tells where**, by the names of the contract: five places, then how many more.
- **Two of them lead to a screen**: Generate for the examples, and the Audit, on this contract, for the expected errors.

## Read the statuses on the catalogue

Trigger: `GET /api/portal/scores`, read by the page « Catalogue » beside the catalogue itself.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadContractScores` | none |
| Reads | Port | `IScoreReaders` | the APIs whose points the person reads, from the published `IApiReaders` of the catalogue |
| Reads | Port | `IScorableContracts` | the APIs that have an OpenAPI contract now |
| Reads | Gateway | `IKeptScoresGateway` | the last `KeptScore` of every API |
| Refusal | Exception | `NotAnInternalUser` (403) | a partner |
| Outcome | Read Model | `ContractScoresViewModel` | per API: `Agents` and `Humans`, each its `Status` and its `Percent`; never the points |

- **A card shows « Agentic native · 93 % » for the agents and « Prête · 84 % » for the humans**, and nothing for an API without points.
- **The order by points follows the share**, as the points possible differ from a contract to another: the best first, by name for the same
  share, the APIs without points last. The page sorts: the catalogue does not know the points, so that neither context asks the other in return.
- **The catalogue never waits for them**: without an answer, the cards show no status and the order by points is not offered.

## Storage

| Storage | Points |
| --- | --- |
| Files | `.catalogue/scores/<digest of the name>.json`, one per API, rewritten |
| SQLite, PostgreSQL | table `contract_scores`, one row per API |

A score is computed again from its contract: losing it, or finding it damaged, costs one pass and no decision. It holds the codes of the
criteria, numbers, and the names of the first places to improve; never a description nor an example of the contract.

## Limits

- The points check that a description is there, not that it is clear.
- They wait for the next pass of the catalogue: a contract just imported shows its former points until then.
- Only the last points are kept: why they rose or fell is not told yet.

## Traceability

The PRD does not hold these points: the maintainer decided them on 2026-12-27, and they complete it. They judge the quality of a contract,
never the conformity of an implementation (principle 7).

| Criterion | PRD | Story |
| --- | --- | --- |
| The company reads the points for the agents and for the humans | none | #971 AC-01 |
| The owner team alone reads the points of each criterion | A4.2, A5.2 | #971 AC-02 |
| Examples added to the contract give their points at the next pass | none | #971 AC-03 |
| An API of events has no points | none | #971 AC-04 |
| An unreadable contract keeps the last points and their date | none | #971 AC-05 |
| Errors of one shared schema earn half of the points of the stable errors | none | #972 AC-01 |
| A creation without idempotency key earns nothing on it | none | #972 AC-02 |
| A read-only API is not judged on its creations, its writes nor its long work | none | #972 AC-03 |
| A contract without any security earns nothing on the access, and its safety leaves the total | none | #973 AC-01 |
| A key in the address earns nothing on the safe authentication | none | #973 AC-02 |
| A deprecated operation that announces no end earns nothing on it | none | #973 AC-03 |
| The status follows the share of the points | none | #974 AC-01 |
| « Agentic native » asks for idempotency and stable errors | none | #974 AC-02 |
| A broken reference gives « Not ready », and the page says why | none | #974 AC-03 |
| A server in clear http gives « Basic » at best, and the page says why | none | #974 AC-04 |
| A bonus given adds its points | none | #975 AC-01 |
| The absence of a bonus costs nothing | none | #975 AC-02 |
| The bonuses never go beyond the points possible | none | #975 AC-03 |
| What brings the most points comes first, each with its points and its places | none | #976 AC-01 |
| The examples lead to Generate, and count in what Foundry brings | none | #976 AC-02 |
| An expected error not declared leads to the audit | none | #976 AC-03 |
| Another team does not read how to earn points | A4.2, A5.2 | #976 AC-04 |
| Each card of the catalogue shows both statuses | none | #977 AC-01 |
| The catalogue is sorted by the points, the APIs without points last | none | #977 AC-02 |
| An API without owner shows no status | A4.2 | #977 AC-03 |
