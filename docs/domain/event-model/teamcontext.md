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
| Outcome | Read Model | `TeamSettings` | `TeamSpace: text`, `Seed: text?`, `PrLanguage: one of fr \| en`, `Examples: one of required-only \| complete` (story #16) |

Observed: `TeamSettings.TeamSpace`, `TeamSettings.Seed`, `TeamSettings.PrLanguage`, `TeamSettings.Examples`.

## Story #16 — the settings of a generation

```mermaid
timeline
  title Team context — story #16
  section Command
    RetrieveGenerationSettings : Query from Test design, raises no event
  section Event
    none : Team context records nothing
  section Read Model
    GenerationSettings : seed, examples mode, language of a generation
```

### Slice T4 — Give a generation its settings (AC-03, AC-04; E1.7, E1.16)

Trigger: Test design, through the open host service `application.teamcontext.api`, before it designs examples.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveGenerationSettings` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `GenerationSettings` | `Seed: Seed`, `Examples: ExamplesMode`, `Language: one of fr \| en` |

`Examples` is the key `examples` of `.foundry/config.yaml`, `complete` when absent. Refusals: `SeedMissing` as in T2; a value of `examples` other than `required-only` or `complete` returns the error result `ExamplesModeNotSupported` (`Value: text`). Neither changes state or raises an event.

Observed: `GenerationSettings.Seed` (AC-04: the values drawn from seed 4211), `GenerationSettings.Examples` (AC-03).

## Story #18 — the Gherkin mappings of a team

```mermaid
timeline
  title Team context — story #18
  section Command
    RetrieveGherkinMappings : Query from Test design, raises no event
  section Event
    none : Team context records nothing
  section Read Model
    MappedScenarios : scenario references and step patterns of .foundry/mappings.yaml
```

### Slice T5 — Give a Gherkin generation the team's mappings (AC-01, AC-02, AC-05; E1.3, §14)

Trigger: Test design, through the open host service `application.teamcontext.api`, before it links scenarios.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveGherkinMappings` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `MappedScenarios` | `References: list of (Source: text, Operation: OperationKey)`, `Patterns: list of (Source: text, Operation: OperationKey)` |

A team space without `.foundry/mappings.yaml`, or without its section `gherkin`, has no mapping: its scenarios link by tag only.

Observed: through Test design's `ProposalReview.Items[].Scenario` and `ScenarioCoverage` (slices D4, D5).

## Story #55 — the team's dictionaries

```mermaid
timeline
  title Team context — story #55
  section Command
    RetrieveGenerationSettings : Query from Test design, raises no event
  section Event
    none : Team context records nothing
  section Read Model
    GenerationSettings : with the content of the team's dictionaries
```

### Slice T4 (extended) — Give a generation its dictionaries (AC-01, AC-02; E1.1)

Same trigger as T4. `RetrieveGenerationSettings` reads the `.csv`, `.yaml` and `.yml` files of `.foundry/dictionaries/` of the caller's team space, in file-name order, every time it is asked: a dictionary changed in the repository is read by the next generation.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveGenerationSettings` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `GenerationSettings` | `Seed: Seed`, `Examples: ExamplesMode`, `Language: one of fr \| en`, `Dictionaries: list of DictionaryValues (Name: text, Field: text, Values: list of text)` |

Refusals: as T4, plus `DictionaryNotReadable` (`Name: text`) for a dictionary without targeted field, without value, or of another shape than one CSV column or one YAML key holding a list. None changes state or raises an event.

Observed: `GenerationSettings.Dictionaries` (AC-01: `pastry-names.csv`, field `name`, Millefeuille, Eclair, Paris-Brest; AC-02: the values of the file as it is now); the `DictionaryNotReadable` error result and its `Name`.
