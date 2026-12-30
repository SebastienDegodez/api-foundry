# Points of a contract

Each API of the catalogue shows how easy its contract is to use, for an agent and for a person: two totals of points, counted by one
[grid](grid.md) for the whole instance. The points inform and improve; they block neither a pull request nor a pipeline.

Context: [Contract scores](../contractscores.md), which reads the contracts and the readers of an API from the [Catalogue](../catalogue.md).

```mermaid
timeline
  title Points of a contract
  section Command
    PlanScorings : each pass of the catalogue tells the contracts whose text or whose grid changed
    RunScorings : then, and every minute, scores those that are due
    KeepContributions : each pass then keeps what Foundry and Microcks add, and what moved
    RestartScoring : the owner team has a scoring that failed tried again
  section Query
    ReadContractScore : the « Qualité » tab of the page of an API
    ReadContractScores : the APIs side by side under « Qualité »
    ReadContribution : what Foundry and Microcks add, under these points
    ReadScoring : whether these points are those of the last contract
    ListAgentFindings : what the contracts of a team space lack for an agent, in « Qualité » of the tool
  section Read Model
    ContractScoreViewModel : both totals, the points of each family and why they moved for the company, the criteria and how to earn more for the owner team
    ContractScoresViewModel : both statuses of each API and what is added to it, for the company
    AgentFindingsViewModel : each criterion not met in full for the agents, its places, never its points, for the owner team
    ContributionViewModel : the total and how it moved for the company, the points of each need for the owner team
```

## Three rules

- **One grid, no exception.** No team, no setting changes it. A contract has the same points in every team and on every pass: each criterion is
  a check of the document, without AI and without calling the API.
- **Apart from the audit.** The [audit](../contract-audit/README.md) lists the problems by the rules a team chose; the points follow the grid.
  The points never read the result of the audit, nor the audit the points; both ask an operation for the same errors. Only the
  [list of what lacks for an agent](#list-what-the-contracts-lack-for-an-agent) reads both, to tell a defect once.
- **The status follows the share of the points**, under the [limits](grid.md#status) of the grid; the page says which one keeps it lower.
  A stricter grid takes it only after [thirty days](#when-the-grid-changes).

## Score the contracts

Trigger: the end of each pass of the catalogue, before the SDK repositories follow the contracts, then every minute, for the
[scorings that are due](#score-every-contract-for-sure).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `RunScorings` | `PassId` |
| Reads, State change | Repository | `IScoringTaskRepository` | the `ScoringTask` of each API: its contract, its state, its attempts |
| Reads | Port | `IScorableContracts` | the APIs with an OpenAPI or AsyncAPI contract the last pass kept, and the text of each, from the published `IKeptContracts` of the catalogue |
| Reads | Port | `IScorableContracts` | whether the agent card beside the contract is valid, to correct, or absent, from the published `IAgentCardStates` of the catalogue |
| Reads | Gateway | `IContractReadingsGateway` | the text as `ContractToScore`: for an OpenAPI contract, its words (`ContractWording`), its exchanges (`ContractExchanges`) and its calls (`ContractCalls`); for an AsyncAPI one, its messages (`EventMessages`) and how they travel (`EventExchange`); none when it cannot be read |
| Reads | Port | `IContractExpectations` | the errors each operation is expected to declare and the broken references, published by Contract governance |
| Decides | Domain service | `ScoringGrid.Appraise` | `ContractAppraisal`: the `Improvement`s, and the `ContractScore`: for each audience, the `Points` of each criterion that applies, then the `Readiness`: the level, and the limits that keep it lower |
| Decides | Domain object | `ScoreHistory.After` | the end of a `Grace`, then the `ScoreMove`s between the last score and the new one, each with its one cause; none when no point nor status moved |
| State change | Gateway | `IScoreStoreGateway.Write` | `ScoreHistory`: the last `KeptScore` (the version, the print of the text, the agent card beside it, the version of the grid, the date, the points, the status, its `Grace` and the improvements), and the thirty last moves |

Rules:

- **Only what changed is scored.** A text already scored by the grid in force keeps its points and their date, unless the thirty days of a status
  end: it falls, and the date is that of the pass.
- **The agent card counts beside the contract.** One that appears, breaks, is corrected or goes has the contract scored again, even when its text did not
  change. One rewritten and still valid changes nothing. The contract and its card changed before the same pass give two moves, the contract first.
- **A card to correct earns nothing**, even while the page still shows the last valid one: the points speak of the file in the repository.
- **An unreadable contract keeps the last points**, with their date, but for the same end.
- **Never by a former grid.** While the replicas of an instance are updated, one that knows an older grid leaves the points of the newer one.
- **One API never stops the others.** What fails for one is told in the log with its name (`ContractNotScored`), once the others are scored.
- **An API of events has criteria of its own** ([AsyncAPI](grid.md#counted-for-an-api-of-events)), and the same families, statuses and page.
- **No points** for GraphQL or gRPC, and for a contract only [proposed](../proposed-contracts/README.md) from the traffic,
  even when the API had some before.

### When the grid changes

```mermaid
flowchart LR
  changed[The grid changes] --> asks{Same status<br/>by the new grid?}
  asks -->|yes, or better| confirmed[New status at once]
  asks -->|no| kept[Status kept, to confirm]
  kept -->|the contract is corrected| confirmed
  kept -->|the contract loses points| falls[Status of the points at once]
  kept -->|30 days| falls
```

- **The points move at once, the status waits thirty days** (`Grace`). The page and « Qualité » say « à confirmer »; the page adds the last day
  and what it takes to keep it: the points that lack, the limits to lift, or both.
- **What the contract loses is lost at once**, a point being enough: the delay covers the change of the grid alone.
- **What the agent card takes is lost at once too**: a card that breaks, that goes, or whose first version is to correct, ends the delay.
- **Another change of the grid does not extend the delay** of a status already kept.
- **The contract and the grid changed before the same pass** give two moves: the new contract is scored by the former grid, then by the new one.
  The grid holds what each of its versions added, so that a former one still scores.

## Score every contract for sure

A contract whose points are to count is a task (`ScoringTask`), kept with the state of the instance: one per API, that of its last contract.

```mermaid
stateDiagram-v2
  [*] --> ToDo : a pass sees another contract
  ToDo --> Done : the points are kept
  Done --> Verified : read again, they are those of the last contract
  ToDo --> ToDo : an attempt fails, the next one waits longer
  ToDo --> Failed : the fifth attempt fails
  Failed --> ToDo : the owner team asks again, another contract comes, or a later grid
  Verified --> ToDo : another contract, another agent card, another grid, or points that were lost
```

| Trigger | Command | What it does |
| --- | --- | --- |
| The end of each pass of the catalogue | `PlanScorings` (`PassId`) | gives each API the task of its last contract (`ScoringTask.For`, kept by `IScoringTaskRepository`), by comparing it with the points kept; ends the grace that is over, whatever becomes of the contract |
| Then, and every minute | `RunScorings` (`PassId`) | does the scorings that are due, as [above](#score-the-contracts), and verifies those done |
| `POST /api/portal/apis/{name}/scoring/restart`, « Relancer » | `RestartScoring` (`Id: ScoringId`, `Api`) | gives a failed scoring five attempts again; for a person who may change the API for its owner team, a reader of the team not included; nothing changes otherwise |
| `GET /api/portal/apis/{name}/scoring`, the tab « Qualité » | `ReadScoring` (`Api`), a query | `ScoringViewModel`: `Version`, `State` and `CanRestart`; for the readers of the points, 204 when there is no contract to score. A contract no task knows yet, another text of the same version included, is to do |

- **Nobody has to open a page.** Reading the points counts nothing: it reads what is kept.
- **Five attempts, in an hour**: at once, then 5, 10, 15 and 30 minutes after each failure. A contract that cannot be read fails like any other reason: the
  catalogue goes on showing the operations of the last one it could describe, and keeps apart the text of the other one, for its scoring. So do points kept that
  cannot be read again. An API that had a contract, and whose last version has none in Microcks, fails too; one that never had is left alone.
- **A stop loses nothing.** An attempt is written before it starts: one that a stop interrupts is made again when Foundry starts, and still counts, so that
  a contract that stops Foundry is not tried without end. Made twice, a scoring keeps the same points and one line of the history.
- **What is lost is found again.** Each pass compares the contract with the points kept, not with the task alone: a task or points lost,
  or damaged, are made again.
- **One replica at a time**, under a lock of its own (`ScoringPasses`): a slow pass of the catalogue does not hold the attempts back. The tasks are planned under it too:
  when another replica holds it, the next pass plans them.
- **While an instance is updated, the replica that has the later grid scores.** The other one leaves a new contract to do, and spends no attempt on it. After a
  return to a former version of Foundry, such an API stays to do until the instance is updated again.
- **When the points are not those of the last contract, the page says so**: they are being counted, or every attempt failed. The last ones stay below, with their version and date.

## Read the points

Trigger: `GET /api/portal/apis/{name}/score`, « Points du contrat », first in the tab « Qualité ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadContractScore` | `Api: ApiName` |
| Reads | Port | `IScoreReaders` | what the person reads (`ScoreAccess`), from the published `IApiReaders` of the catalogue |
| Reads | Port | `IScorableContracts` | whether the API still has a contract |
| Reads | Gateway | `IKeptScoresGateway` | the `ScoreHistory` of the API: its last `KeptScore` and its `ScoreMove`s |
| Refusal | Exception | `NotAnInternalUser` (403) | a partner: the points never leave the company |
| Outcome | Read Model | `ContractScoreViewModel` | `Version`, `ScoredAt`, `Agents` and `Humans` (`Earned`, `Possible`, `Percent`, `Status`, `Limits`, `Families` (`Family`, `Earned`, `Possible`), `Criteria`, each with its `Family`, `Grace`: `Until`, `MissingPoints`), `Improvements` (`Criterion`, `Agents`, `Humans`, `Count`, `Places`), `Overloads` (`Correction`, `Count`, `Operations`, each with what is `Sent`: `Fields`, `Levels`, or `Received`: `RowTokens`, `TooManyRows`, `Maximum`, `SuggestedMaximum`), `Moves` (`At`, `Version`, `Cause`, and for each audience `From`, `To` and `Criteria`) |

| Person | What they read |
| --- | --- |
| Member of an owner team | both totals with their status, the points of each family and of each criterion, how to earn more, what is too heavy for an agent, and why the points moved, with the criteria |
| Anyone else in the company | both totals with their status, the points of each family, and why they moved, without the criteria nor what to correct; anyone too while the owner of the API is unknown |
| Someone who does not see the API, an API without owner or a deleted one | nothing (204), as for an API without points |
| Partner, reader signed out | refused |
| Personal token | refused; it reads the statuses of the catalogue alone (`GET /api/portal/scores`), for `foundry apis` |

Rules of the improvements (« À corriger en premier », then on each criterion):

- **Each gain is counted alone**, the rest of the contract unchanged, and never goes beyond the points left to earn.
- **What brings the most comes first**, for both audiences together; for as many points, what has the fewest places to correct.
- **Only what applies is asked**: a criterion with nothing to judge (no list, no write) is not listed.
- **Each one tells where**, by the names of the contract: the first fifty places for an agent, the first five on the page, then how many more.
- **Two of them lead to a screen**: Generate for the examples, and the Audit, on this contract, for the expected errors.

Rules of what is too heavy (« Trop lourd pour un agent », under « À corriger en premier »), whose thresholds and proofs are [with the grid](grid.md#too-heavy-for-an-agent):

- **It changes neither the points nor the status**: an alert, that no contract loses anything to.
- **One line for each correction, whatever the API**: lighten what is sent, write the maximum of the lists, lower the maximum of the pages, with the
  number of operations. Never a sentence of its own for a contract.
- **The heaviest operation comes first**; the first fifty for an agent, the first five on the page and in the terminal, then how many more.
- **Nothing to lighten, nothing shown.** A contract of events is not concerned.

Rules of the detail, on the page of the API:

- **Both audiences are read together**, the agents then the humans, each with its mark and its colour, taken from the theme: the status, what each correction brings, the families
  and the moves tell one beside the other. A colour never tells anything alone.
- **What holds a status is told once**, with the marks of the audiences it holds.
- **One correction comes first**, the one that brings the most to both together; its criterion opens in its family and takes the focus.
- **A family tells what it adds up to**, over one bar for each audience, without opening it; and, to the owner team, what is left to correct in it (« 3 à corriger »): « Acquis » once
  every point of it is.
- **Opened, a family lists its criteria** with their points and their state in words: « Acquis », « Partiel » or « À faire ». What brings the most comes first,
  what is earned last.
- **An open criterion tells why it counts**, then what to do, the points it brings, the places and the screen that helps.
- **Nothing is open at first**, then one family and one criterion at a time: the page stays short on a phone.
- **A move holds on one line**, the share of the points before and after, or the status or the points when they alone moved; the totals and the criteria unfold. The
  moves themselves stay folded until asked for.

Rules of the moves (« Pourquoi la note a bougé »):

- **A rise or a fall is told at the pass that scores it**, never delayed: its date, its cause, the version of the contract, and each total with its status before
  and after.
- **One cause per line**: the contract changed, its agent card did, or the grid did, the end of the thirty days included.
- **What the agent card moved is told to the owner team alone**, as is [what to correct in it](../agent-cards/README.md#read-the-card-of-an-api). Anyone else reads the total
  alone.
- **Nothing moved, nothing told**: neither a contract imported again as it is, nor a change that touches no point.
- **The owner team reads the criteria that moved**, with the points won or lost, and those the contract gives something to judge for from now on, or no more.
- **The thirty last moves are kept**, the last three shown first. A move holds the version and the print of the contract, never its text.

## Read the statuses on the catalogue

Trigger: `GET /api/portal/scores`, read by the page « Catalogue » beside the catalogue itself.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadContractScores` | none |
| Reads | Port | `IScoreReaders` | the APIs whose points the person reads, from the published `IApiReaders` of the catalogue |
| Reads | Port | `IScorableContracts` | the APIs that have a contract now |
| Reads | Gateway | `IKeptScoresGateway` | the last `KeptScore` of every API |
| Reads | Gateway | `IKeptContributionsGateway` | what the last pass kept of each, for what Foundry and Microcks add |
| Refusal | Exception | `NotAnInternalUser` (403) | a partner |
| Outcome | Read Model | `ContractScoresViewModel` | per API: `Agents` and `Humans`, each its `Status`, its `Percent` and `KeptUntil`; never the points; `Contribution` (`Earned`, `Possible`), what Foundry and Microcks add |

- **« Qualité », the page that compares the APIs of the catalogue, shows « Agent-native · 93 % » for the agents and « Prête · 84 % » for the humans**,
  and a dash for an API without points. The cards of the catalogue show no points.
- **The order by points follows the share**, as the points possible differ from a contract to another: the best first, by name for the same
  share, the APIs without points last. The page sorts: the catalogue does not know the points, so that neither context asks the other in return.
- **« Qualité » never waits for them**: without an answer, it shows no status and the order by points is not offered.

## List what the contracts lack for an agent

Trigger: `GET /api/agent-findings`, the type « Agents » of the screen [« Qualité »](../contract-audit/README.md#list-the-audited-contracts) of a team
space, beside the findings of its audit and the divergences of its traffic.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListAgentFindings` | `TeamSpaceId: TeamSpaceId` |
| Reads | Port | `ITeamApis` | the APIs the team space owns that the person sees, from the published `ITeamSpaceApis` of the catalogue |
| Reads | Port | `IScorableContracts` | those that still have a contract |
| Reads | Port | `IAuditedDefects` | the rules the last audit of each contract found broken, from the published `IAuditedRules` of Contract governance |
| Reads | Gateway | `IKeptScoresGateway` | the last `KeptScore` of each API |
| Decides | Domain object | `KeptScore.LackedByAgents` | the `Lack`s: each criterion the agents do not get in full, but those the audit tells |
| Refusal | Exception | `NotATeamSpaceMemberException` (403) | a person who is not a member of the team space |
| Outcome | Read Model | `AgentFindingsViewModel` | `Findings`: `ApiName`, `ApiVersion`, `Criterion`, `Count`, `Places` (the first fifty); by the name of the API, then what counts the most for an agent first |

- **The grid is the only source.** A criterion is never written twice: its words and its reasons are those of the page of the API.
- **Never the points.** The list tells what to correct; the finding leads to the score, on the page of the API.
- **A warning, never an error**: a contract can be right and still hard for an agent.
- **A defect is told once.** A criterion leaves the list when the last audit of the same version found one of its rules broken:

| Criterion | Rules of the audit that tell the same defect |
| --- | --- |
| `conforming-examples` | `audit.examples` |
| `declared-errors` | `audit.expected-errors`, `audit.error-responses`, `security.forbidden-responses` |
| `call-limit` | `security.rate-limits` |
| `declared-access` | `security.authentication` |
| `encrypted-calls` | `security.transport` |

- **`permitted-values` stays beside `security.unbounded-inputs`**: the criterion asks for the values an agent may send, the rule for a bound.
- **The audit ran again, the list is read again**: a rule that finds nothing more, or that the team disables, gives the criterion back.
- **The SARIF report does not hold them**: it is the report of the audit.

## Read the points of a contract before its import

Trigger: an agent gives the text it has just corrected (tool `score_contract`, `POST /api/portal/agents/contract-score`), or a person names a file
(`foundry score <contract>`, without an instance).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `AppraiseContract` | `Content`, the text |
| Reads | Gateway | `IContractReadingsGateway` | what the text declares, as for the contracts of the catalogue; why it cannot be read otherwise |
| Decides | Domain service | `ScoringGrid.Appraise` | the points of the grid in force |
| Refusal | Exception | `NotAnInternalUser` (403) | a partner |
| Refusal | Exception | `ContractNotReadable` (422, with its reason: `NEITHER_OPENAPI_NOR_ASYNCAPI`, `DUPLICATE_KEY`, `ALIASES`, `LONG_KEYS`, `TOO_LARGE`), `ContractNotSelfContained` (422, with the reference to another document), `ContractNotSupported` (422) | a text no score reads: no points are given, never zero |
| Outcome | Read Model | `ContractAppraisalViewModel` | `Agents`, `Humans`, `Improvements` and `Overloads`, those of the [tab « Qualité »](#read-the-points) |

- **Nothing is kept**: neither the text nor the points. The score of the API in the catalogue moves once the contract is imported, and only then.
- **The same text gives the same points** there and in the catalogue: one grid, one reading. The thirty days left by a new grid are for the catalogue alone.
- **Judging the examples is bounded**, there as in the catalogue: 100 000 evaluations of a schema for one example, two million for a contract, none after a
  pattern that ran out of its time. An example beyond proves nothing. Counted, not timed: the points do not depend on the machine. A replica scores two
  contracts at once, the others wait.
- **Who holds the text reads what to correct in it**, whatever their team: it tells nothing of the catalogue.
- **The terminal prints lines, or one document** (`--json`, `schemas/contract-score.v1.json`). Its exit code is 0 however few the points: they inform, they block
  nothing; 1 for a contract that cannot be read, 64 for a command it does not accept.

## Read the points from an agent or a terminal

No query of its own, but for the contract not imported: those of the page and of « Qualité », at other addresses, with the rights of the person each time.

| Who asks | What it calls | What it receives |
| --- | --- | --- |
| Agent, tool `search_apis` | `GET /api/portal/search`: the entry point asks `SearchCatalogue`, then `ReadContractScores` | `score` on each result: `agents` and `humans`, each its `percent`, its `status` and `keptUntil`, and `contribution`, what Foundry and Microcks add (`null` while no pass counted it); `null` for an API without points |
| Agent, tool `get_contract_score` | `GET /api/portal/agents/contract-score?api=…` (`ReadContractScore`, `ReadScoring`, then `ReadContribution`) | `score`: what the tab « Qualité » reads, how to earn points for the agent of a person of the owner team alone; `scoring`: whether these points are those of the last contract; `explained`: its limits and its criteria in the words of the page, in English unless the call accepts French first, what keeps the status lower and, for the owner team alone, each criterion with its name, why it counts, how it is proven and the page that cites it, what to do, what the grid checks and a piece of contract, or a whole agent card, that earns its points (`CorrectionExamples`), then how to lighten what is too heavy for an agent; `contribution`: what Foundry and Microcks add, with its moves, as [on the page](#read-what-foundry-and-microcks-add); each `null` when there is none to read |
| Agent, tool `score_contract` | `POST /api/portal/agents/contract-score` ([`AppraiseContract`](#read-the-points-of-a-contract-before-its-import)) | `score`: `agents`, `humans`, `improvements` and `overloads` of the text given; `explained`, as above, always with the criteria |
| Terminal, `foundry score` | `AppraiseContract`, in the command itself, without an instance | the same points and corrections, in lines or as one JSON document |
| Terminal, [`foundry apis`](../api-discovery/README.md) | `GET /api/portal/scores` (`ReadContractScores`), beside the catalogue | the status for the agents on the line, for both in the JSON document |

- **An agent always receives a document**: `{"score":null,"scoring":null,"explained":null,"contribution":null}` for an API unknown, that the person does not see, or without anything to read, alike.
- **What is added never hides the score**: when it cannot be read, `contribution` is `null` and the log says why.
- **A family may hold one criterion alone** for an audience: its points are then those of that criterion, for any reader. What to correct stays with the owner team.
- **The points never stop a list**: `foundry apis` lists the APIs of an instance that does not give them.

## Keep what Foundry and Microcks add

Trigger: the end of each pass of the catalogue, after the scores, whatever became of them.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `KeepContributions` | `PassId` |
| Reads | Port | `IScorableContracts` | the APIs with an OpenAPI or AsyncAPI contract the last pass kept |
| Reads | Port | `IApisInUse` | `ApiInUse`, as [the page](#read-what-foundry-and-microcks-add); none while a part of it was not read |
| Decides | Domain service, Domain object | `ContributionGrid.Count`, `ContributionHistory.Then` | the `Contribution`, and its `ContributionMove`: the date, the total before and after, and the needs whose points changed; none when no need moved |
| State change | Gateway | `IContributionStoreGateway.Write` | `ContributionHistory`: the last `Contribution` and its thirty last moves |

- **Apart from the moves of the contract**: its points never move this total. An operation added to the contract, or a new version, can: it has no
  example yet, or a change to tell.
- **Two needs that make up for each other are told**, though the total stays the same.
- **What was not read whole moves nothing**: the last contribution stays.
- **The first pass starts the history**: nothing moved yet.
- **One API never stops the others** (`ContributionNotCounted` in the log), as for the scores.

## Read what Foundry and Microcks add

Trigger: `GET /api/portal/apis/{name}/contribution`, « Avec Foundry et Microcks : +5 », under the points of the contract.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadContribution` | `Api: ApiName` |
| Reads | Port | `IScoreReaders` | what the person reads, the same as for the points of the contract |
| Reads | Port | `IApisInUse` | `ApiInUse`: the operations the mock answers, those with a reviewed example, its last traffic compared, whether its last change was told, whether a team owns the API now, from the published `IApiCoverages` of the catalogue; whether it has an SDK, from the published `ISdkLinks` of the client generation |
| Reads | Gateway | `IKeptContributionsGateway` | the moves the passes kept |
| Decides | Domain service | `ContributionGrid.Count` | `Contribution`: the `Points` of each [need](grid.md#what-foundry-and-microcks-add) that applies |
| Refusal | Exception | `NotAnInternalUser` (403) | a partner |
| Outcome | Read Model | `ContributionViewModel` | `Earned`, `Possible`, `TrafficComparedAt`, `Moves` (`At`, `From`, `To`, `Needs`), and `Needs` for the owner team alone, those of the moves too |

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
- **The moves are those of the passes**: an assignment counts at once in the total, and is told as a move at the next pass.
- **No total on a doubt** (204): before the first pass that could read everything, or while an operation added since was never read.

## Storage

| Storage | Points |
| --- | --- |
| Files | `.catalogue/scores/<digest of the name>.json` for the contract, `.catalogue/contributions/<digest of the name>.json` for what is added, `.catalogue/scoring-tasks/<digest of the name>.json` for the scoring to do, one per API, rewritten; `.catalogue/undescribed-contracts/<digest of the name>.json` for a last contract whose operations cannot be described, removed once one can |
| SQLite, PostgreSQL | tables `contract_scores`, `api_contributions`, `scoring_tasks` and `undescribed_contracts`, one row per API |

The points are computed again, from the contract or from what Foundry and Microcks hold: losing them, or finding them damaged, costs one pass and no decision, but the moves before
are lost, and start again from there. A document holds the codes of the
criteria, numbers, and the names of the first places to improve; never a description nor an example of the contract.

## Limits

- The points check that a description is there, not that it is clear.
- Nothing tells Foundry that a contract was imported: the next pass of the catalogue sees it, within ten minutes by default. With the passes disabled
  (`foundry.catalogue.projection-interval` at zero), nothing is scored.
- A page already open does not follow a scoring: it is read again when the page is.
- A line of the journal of the deliveries that cannot be read stays there: until someone repairs or removes it, the reviewed examples keep their last
  known points on every API. Foundry warns of it at each reading; the pages go on showing the examples of the other lines.
- A line of the SDK repositories that cannot be read hides the total of every API without another one, until someone repairs it.
- Counts of the traffic that cannot be read do not say which API they were about: until they are repaired, or replaced, every API without a former
  comparison shows no total. An API only they knew then has 0 out of 10, as one never compared, when they are removed or empty.
- A first traffic read in part, then gone from the window, leaves no total until the next traffic.
- A version that left Microcks before the first pass of Foundry is not a previous version. The comparisons without a breaking change that a former
  version of Foundry dropped are not found again: their change has 0 out of 5, or leaves the total while the next version is compared.
- During a rolling upgrade, or after going back to a former version, a replica of that version forgets the last comparison with the traffic and the
  changes told: the traffic of the window is compared again at the next pass; an older result is lost,
  and the history then tells a fall of what is added.
- The tab « Qualité » does not show the moves of what Foundry and Microcks add yet, nor does « Qualité » show its total beside the APIs: an agent and
  the HTTP API read both, a terminal does not. This total follows a contract just imported at the next pass.
- `GET /api/portal/scores` gives what the last pass counted; the page counts when it is read, and may be ahead of it.
- A need added to its grid later would move the total as if Foundry or Microcks had: it will have to tell its own cause.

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
| « Agent-native » asks for idempotency and stable errors | none | #974 AC-02 |
| A broken reference gives « Human-only » and « Not ready », and the page says why | none | #974 AC-03 |
| A server in clear http gives « Machine-readable » and « Basic » at best, and the page says why | none | #974 AC-04 |
| The agents have their own four statuses, named alike in every language | none | #1055 AC-01 |
| What was kept with the former names is read with the new ones | none | #1055 AC-03 |
| What was a bonus counts in the points a contract could earn, and its absence costs its points | none | #1008 AC-01 |
| OpenAPI 3.1, a summary with a description, the duplicate foreseen and the reversible action are counted | none | #1008 AC-02 |
| What a standard or a measure proves is worth five points at least, a practice two, which hold no status | none | #1008 AC-03 |
| A criterion without object leaves the total | none | #1008 AC-04 |
| A reversible action is recognised by its path or a whole usual name | none | #1008 AC-05 |
| Each criterion keeps its reason, its proof, its check and its example | none | #1008 AC-06 |
| What brings the most points comes first, each with its points and its places | none | #976 AC-01 |
| The examples lead to Generate, and count in what Foundry brings | none | #976 AC-02 |
| An expected error not declared leads to the audit | none | #976 AC-03 |
| Another team does not read how to earn points | A4.2, A5.2 | #976 AC-04 |
| « Qualité » shows both statuses of each API | none | #977 AC-01 |
| The catalogue is sorted by the points, the APIs without points last | none | #977 AC-02 |
| An API without owner shows no status | A4.2 | #977 AC-03 |
| A rise tells its date, its cause and its criteria | none | #978 AC-01 |
| A fall applies at once, and tells the criterion that lost points | none | #978 AC-02 |
| Nothing moved, no line | none | #978 AC-03 |
| Every team reads the cause and the totals, without the criteria | A4.2, A5.2 | #978 AC-04 |
| A stricter grid leaves the status thirty days, with the last day and the points that lack | none | #979 AC-01 |
| After thirty days the status falls, and the history says that the grid changed | none | #979 AC-02 |
| The contract and the grid changed together give two lines, one per cause | none | #979 AC-03 |
| A contract that loses points in the meantime loses its status at once | none | #979 AC-04 |
| An agent reads the status and the percent of each API it finds | none | #982 AC-01 |
| The agent of the owner team reads what earns points, the agent of another person does not | A4.2, A5.2 | #982 AC-02 |
| `foundry apis --json` gives the status of each API for the agents and for the humans | none | #982 AC-03 |
| A lesser version loses its status at once, with its cause | none | #983 AC-02 |
| The next pass adds no second line | none | #983 AC-03 |
| A contract imported is scored though nobody opens the page | none | #1014 AC-01 |
| A stop in the middle of a scoring loses nothing and adds no second line | none | #1014 AC-02 |
| Five attempts, then failed | none | #1014 AC-03 |
| The page says that the points are not up to date, and the owner team has them counted again | A4.2 | #1014 AC-04 |
| A task lost or never made is found again at the next pass | none | #1014 AC-05 |
| Opening the page counts nothing | none | #1014 AC-06 |
| Two replicas do not score at the same time | none | #1014 AC-07 |
| An agent reads the same state | none | #1014 AC-08 |
| A correction tells why it counts, what to do and where | none | #995 AC-03 |
| A move of the points holds on one line | none | #995 AC-05 |
| Everyone who sees the API reads the points of each family, and so does their agent | A4.2, A5.2 | #998 AC-01, #999 AC-01 |
| The points for the agents and for the humans are read side by side, on the screen | none | #998 AC-02 |
| The agent of the owner team reads the name of each criterion, why it counts and what to do | none | #999 AC-02 |
| What keeps the status lower is told in a sentence to any reader | none | #999 AC-03 |
| The agent of another person reads neither criterion nor correction, in words neither | A4.2, A5.2 | #999 AC-04 |
| The tool says where to read the grid and its proofs | none | #999 AC-05 |
| The agent of the owner team reads the places to correct, the first fifty, and how many there are | none | #1006 AC-01 |
| It reads what the grid checks and a piece of contract that earns the points of each criterion to correct | none | #1006 AC-02, #1006 AC-03 |
| The agent of another person reads neither the places, nor the checks, nor the examples | A4.2, A5.2 | #1006 AC-04 |
| A contract corrected and not imported is scored as in the catalogue | none | #1007 AC-01 |
| Neither its text nor its points are kept | none | #1007 AC-02 |
| A contract that cannot be read has no points, and the reason is told | none | #1007 AC-03 |
| `foundry score` gives the points of a file, in lines or as one JSON document | none | #1007 AC-04 |
| The company reads what Foundry and Microcks add, apart from the points of the contract | none | #980 AC-01 |
| Reviewed, delivered and imported examples raise it, not the points of the contract | FR-104 | #980 AC-02 |
| Its rises and falls are kept with their date, on the page of the API and for an agent; its total is with the points of the APIs | none | #980 AC-02 |
| An example the rule of a team accepted is not a reviewed one | FR-104 | #980 AC-03 |
| Observed traffic whose every gap is accepted or corrected gives ten points at the end of the pass | FR-102 | #981 AC-01 |
| An API with one version only is counted out of 40 | FR-301 | #981 AC-02 |
| A linked SDK repository gives five points | none | #981 AC-03 |
| An API of events has its points for the agents and for the humans, on the same page | none | #1013 AC-01 |
| Its sixteen criteria are judged as the grid says; one without object leaves the total | none | #1013 AC-02 |
| The limits of its status apply, each with its reason | none | #1013 AC-03 |
| Its criteria are told as the others: why, what is checked, a piece of contract that earns the points | none | #1013 AC-04 |
| A contract of events is scored before its import, by an agent or in the terminal | none | #1013 AC-05 |
| An AsyncAPI 2 contract is scored, and loses the points of the version alone | none | #1013 AC-06 |
| The points of the other APIs do not move | none | #1013 AC-07 |
| A list without a written maximum is told, with what a row weighs and from how many rows a page is too long | none | #1021 AC-01 |
| Writing the maximum, or lightening the body, ends the alert | none | #1021 AC-02 |
| A full page beyond 10,000 tokens is told | none | #1021 AC-03 |
| A body of more than 100 fields, or than 5 levels, is told | none | #1021 AC-04 |
| One line for each correction, the heaviest operation first | none | #1021 AC-05 |
| Nothing too heavy, no alert | none | #1021 AC-06 |
| The alert changes neither the points nor the status | none | #1021 AC-07 |
| An agent and the terminal read the same alert | none | #1021 AC-08 |
| Anyone but the owner team does not read it | none | #1021 AC-09 |
| An open criterion tells how it is proven, and leads to its source in the language of the person | none | #1020 AC-01 |
| A criterion that rests on a usage says so, without a link | none | #1020 AC-02 |
| An agent reads the same | none | #1020 AC-03 |
| Without an agent card, the criterion leaves the total | none | #1083 AC-01 |
| A valid card gives two points for the agents, and changes nothing for the humans | none | #1083 AC-02 |
| A card to correct earns nothing, and the owner team reads where to look | none | #1083 AC-03 |
| A corrected card has the contract scored again, and the history names the card | none | #1083 AC-04 |
| A criterion the agents do not get in full is a finding of the type « Agents », with why it counts and where | none | #1161 AC-01 |
| The list gives no points, and leads to the score on the page of the API | none | #1161 AC-02 |
| A defect the audit tells is told once, under its type | none | #1161 AC-03 |
| Only a member of the owner team reads them | A4.2, A5.2 | #1161 AC-04 |
