# Event model — Team context

Context: Team context (`teamcontext`, Supporting). Tactical design: [docs/architecture/teamcontext.md](../../architecture/teamcontext.md).
Team context reads the `.foundry/` folder of one team space; it changes no state and raises no event. Every query takes the caller's `TeamSpaceId` and reads only that team space's folder (§11 Isolation).

The detailed behaviour lives in one folder per feature:

| Feature | Queries of this context | Read Models | PRD |
| --- | --- | --- | --- |
| [Team space](team-space/README.md) | `RetrieveTeamSettings`, `RetrieveGenerationSeed` (from Test design) | `TeamSettings`, `GenerationSeed` | E1.7, §10, §11 Languages |
| [Value resolution](value-resolution/README.md) | `RetrieveGenerationSettings` (from Test design) | `GenerationSettings` (seed, examples mode, language) | E1.7, E1.16 |
| [Team dictionaries](team-dictionaries/README.md) | `ListDictionaries`, `RetrieveGenerationSettings` (with the dictionaries) | `DictionaryList`, `GenerationSettings.Dictionaries` | E1.1, §11 Isolation |
| [Gherkin scenarios](gherkin-scenarios/README.md) | `RetrieveGherkinMappings` (from Test design) | `MappedScenarios` | E1.3, §14 |

Refusals: `SeedMissing`, `ExamplesModeNotSupported`, `DictionaryNotReadable`; none changes state or raises an event.
