# Team space

Each team space reads its own `.foundry/` folder: its settings and the seed that makes its generations reproducible. Team context reads; it changes no state and raises no event.

Contexts: [Team context](../teamcontext.md), [Test design](../design.md). Tactical design: [teamcontext.md](../../../architecture/teamcontext.md), [context-map.md](../../../architecture/context-map.md#team-spaces-and-identity). PRD: E1.7, §10, §11 Isolation, §11 Languages.

```mermaid
timeline
  title Team space
  section Command
    RetrieveTeamSettings : Query, raises no event
    ITeamSpaceSettings.GenerationAsync : Query from Test design, raises no event
    GenerateExamples : refused without the team's seed
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    TeamSettings : team space, seed, PR language, examples mode
    GenerationSeed : the seed of a generation
    ProposalReview : the same bytes for the same seed
```

## Read the team settings

Context: Team context. Trigger: a member opening the team space (the header of the web page shows the team space).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveTeamSettings` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `TeamSettings` | `TeamSpace: text`, `Seed: text?`, `PrLanguage: one of fr \| en`, `Examples: one of required-only \| complete` |

`Examples` is the examples mode of the [value resolution](../value-resolution/README.md).

Observed: `TeamSettings.TeamSpace`, `TeamSettings.Seed`, `TeamSettings.PrLanguage`, `TeamSettings.Examples`.

## Give a generation its seed

Context: Team context. Trigger: Test design, through TeamSpace's published `ITeamSpaceSettings`, before it designs examples. `GenerateExamples` now asks for the whole generation settings instead ([Give a generation its settings](../value-resolution/README.md#give-a-generation-its-settings)); the seed alone is read through `ITeamSpaceSettings.GenerationAsync`, which returns the same settings.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ITeamSpaceSettings.GenerationAsync` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `GenerationSettings` | `Seed: Seed` |

Refusal: a configuration without seed returns the error result `SeedMissing` with `File: text` (`.foundry/config.yaml`) and `Key: text` (`seed`); the French message reads « graine manquante dans .foundry/config.yaml (clé « seed ») ». It changes no state and raises no event.

Observed: `GenerationSettings.Seed` (the seed of `.foundry/config.yaml`); the `SeedMissing` error result, its `File` and `Key`.

## Generate with the team's seed

Context: Test design. Same trigger, fields and outcome as [Generate nominal examples](../nominal-examples/README.md#generate-nominal-examples). Before designing, `GenerateExamples` asks Team context for the seed of `TeamSpaceId` (today through `RetrieveGenerationSettings`) (E1.7).

Refusal: a team configuration without seed returns the error result `SeedMissing` (`File: text`, `Key: text`); no proposal is submitted and no event is raised.

Observed: `ProposalReview.Files` of two generations of the same contract in the same team space, identical byte for byte; the `SeedMissing` error result, its `File` and `Key`.

## Rules

- Every query takes the caller's `TeamSpaceId` and reads only that team space's folder; content of another team space is indistinguishable from absent content (§11 Isolation).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Read the team settings | #32 (§10, §11 Languages); `Examples` added by #16 |
| Give a generation its seed | #32 AC-02, AC-03 |
| Generate with the team's seed | #32 AC-02, AC-03 |
