# Event model — Team context

Context: Team context (`teamcontext`, Supporting). Tactical design: [docs/architecture/teamcontext.md](../../architecture/teamcontext.md).
Team context reads the `.foundry/` folder of one team space; it changes no state and raises no event.

## Story #32 — the team space's configuration and dictionaries

```mermaid
timeline
  title Team context — story #32
  section Command
    ListDictionaries : Query, raises no event
    RetrieveTeamSettings : Query, raises no event
    RetrieveGenerationSeed : Query from Test design, raises no event
  section Event
    none : Team context records nothing
  section Read Model
    DictionaryList : the dictionaries of the caller's team space
    TeamSettings : team space, seed, PR language
    GenerationSeed : the seed of a generation
```

### Slice T1 — List the dictionaries of a team space (AC-01; §11 Isolation)

Trigger: a member of a team space opens its dictionaries.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListDictionaries` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `DictionaryList` | `Names: list of text` |

Only the dictionaries of that team space are listed; a dictionary of another team space never appears.

Observed: `DictionaryList.Names`.

### Slice T2 — Give a generation its seed (AC-02, AC-03; E1.7)

Trigger: Test design, through the open host service `application.teamcontext.api`, before it designs examples.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveGenerationSeed` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `GenerationSeed` | `Seed: Seed` |

Refusal: a configuration without seed returns the error result `SeedMissing` with `File: text` (`.foundry/config.yaml`) and `Key: text` (`seed`); its French message reads « graine manquante dans .foundry/config.yaml (clé « seed ») ». It changes no state and raises no event.

Observed: `GenerationSeed.Seed` (AC-02: the seed of `.foundry/config.yaml`); the `SeedMissing` error result, its `File` and `Key` (AC-03).

### Slice T3 — Read the team settings (§10, §11 Languages)

Trigger: a member opening the team space (the header of the web page shows the team space).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveTeamSettings` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `TeamSettings` | `TeamSpace: text`, `Seed: text?`, `PrLanguage: one of fr \| en` |

Observed: `TeamSettings.TeamSpace`, `TeamSettings.Seed`, `TeamSettings.PrLanguage`.
