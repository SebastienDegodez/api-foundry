# Algorithm catalogue

A team reads the algorithms Foundry runs for it, each with its version and its state, and switches off the techniques it does not want: the nine algorithms Foundry brings (the eight of PRD §8 and `generators.required`, #615) and those a company adds, and the algorithms the team's own configuration switched off, which Foundry then no longer runs (E1.12, §19 Contexte, zone 2).

Context: [Test design](../design.md), reading [Team context](../teamcontext.md) through its open host service. Tactical design: [design.md](../../../architecture/design.md). PRD: E1.12, §8, §19, §11 Isolation.

```mermaid
timeline
  title Algorithm catalogue
  section Query
    ListAlgorithms : Test design, for a team space
    DisabledAlgorithmsOf : Team context, published
    RetrieveGenerationSettings : carries the algorithms switched off
  section Read Model
    AlgorithmList : each algorithm, its version, its state, the names that switch nothing off
```

## Rules

- **Nine, then the company's.** The list is the eight algorithms of PRD §8 and `generators.required` ([value resolution](../value-resolution/README.md)) in the order of the screen (`equivalence.partitions`, `boundary.values`, `state.transitions`, `generators.format`, `generators.required`, `path.naming`, `schema.inference`, `diff.classifier`, `traffic.dedup`), then those the catalogue loaded at start-up adds, in declaration order ([Boundary values and equivalence partitions](../boundary-values-and-partitions/README.md)); it never changes while Foundry runs.
- **Which can be switched off.** An algorithm is on unless the team's `.foundry/config.yaml` names its identifier under the top-level key `disabledAlgorithms`, a YAML list written in flow style (`[state.transitions]`) or block style, read by the same YAML reader as the rest of the file. Only the algorithms of the techniques a person selects, `equivalence.partitions`, `boundary.values` and `state.transitions`, can be switched off: an identifier switches off every version of the algorithm. The others, which no technique selects (`generators.format`, `generators.required`, `path.naming`, `schema.inference`, `diff.classifier`, `traffic.dedup` and the company's), are always on whatever the team writes.
- **A switched-off technique runs no more.** `GenerateExamples` leaves out every selected technique whose algorithm the team switched off: it designs no example, produces no gap and cites no algorithm. The proposal says so with one note per technique left out. The other techniques of the same generation run as usual.
- **A name that switches nothing off is reported.** A name that is no algorithm of the catalogue (`UNKNOWN`) and one that names an always-on algorithm (`ALWAYS_ON`) are returned beside the list, and the screen warns of each, instead of ignoring it.
- **Nothing written means nothing off.** A configuration without the key, without the file, one that is not YAML or UTF-8 text, a value that is not a list, an item that is not text, or a file linked out of the team space, switches nothing off.
- **Reading, not editing.** The screen shows the state; the team changes it in its configuration by pull request, like the other settings of its folder ([Team folder editing](../team-folder-editing/README.md)).
- **Isolation.** A team space reads only its own configuration: switching an algorithm off in one space leaves it on in the others (§11 Isolation).

## List the algorithms

Trigger: a member of a team space opens the Context screen.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListAlgorithms` | `TeamSpaceId: TeamSpaceId` |
| Prior state | Query | `ITeamSpaceSettings.DisabledAlgorithmsOf` | `TeamSpaceId: TeamSpaceId`; answers `DisabledAlgorithms` (shared kernel: the identifiers as `AlgorithmName`) |
| Outcome | Read Model | `AlgorithmList` | `Algorithms: list of AlgorithmRow (Algorithm: text, Version: number from 1, State: one of On \| Off \| AlwaysOn)`, `Ignored: list of IgnoredSwitch (Name: text, Reason: one of Unknown \| AlwaysOn)` |

It changes no state and raises no event.

Observed: `AlgorithmList.Algorithms` (count, `Algorithm`, `Version`, `State`), in screen order; `AlgorithmList.Ignored`.

## Generate without a switched-off technique

Trigger: a person generates examples with a technique the team switched off.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Query | `RetrieveGenerationSettings` | now also `Disabled: DisabledAlgorithms` |
| Trigger | Command | `GenerateExamples` | unchanged |
| Outcome | Read Model | `ProposalReview` | without the examples of the switched-off techniques, none when only those were selected; `Notes` holds one `DisabledTechnique` per technique left out, in selection order |

Observed: `ProposalReview.Items` (none for a switched-off technique); `ProposalReview.Notes` (`DisabledTechnique`, the code of the technique).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| List the algorithms | #199 AC-01 (E1.12, §19 Contexte zone 2); #615 (`generators.required` listed) |
| Generate without a switched-off technique | #199 AC-01 (E1.12); #1170 AC-01 to AC-03 |
