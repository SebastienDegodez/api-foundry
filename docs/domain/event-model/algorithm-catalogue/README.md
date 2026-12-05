# Algorithm catalogue

A team reads the algorithms Foundry runs for it, each with its version and whether it keeps it on: the catalogue Foundry loaded at start-up, and the algorithms the team's own configuration switched off (E1.12, §19 Contexte, zone 2).

Context: [Test design](../design.md), reading [Team context](../teamcontext.md) through its open host service. Tactical design: [design.md](../../../architecture/design.md). PRD: E1.12, §8, §19, §11 Isolation.

```mermaid
timeline
  title Algorithm catalogue
  section Query
    ListAlgorithms : Test design, for a team space
    RetrieveDisabledAlgorithms : Team context, published
  section Read Model
    AlgorithmList : each algorithm, its version, on or off
```

## Rules

- **The catalogue is Foundry's, the state is the team's.** The list is the catalogue loaded when Foundry starts, in declaration order, built-in and company algorithms alike ([Boundary values and equivalence partitions](../boundary-values-and-partitions/README.md)); it never changes while Foundry runs. An algorithm is on unless the team's `.foundry/config.yaml` names its identifier under the top-level key `disabledAlgorithms`, a list written in flow style (`disabledAlgorithms: [state.transitions]`); the identifier switches off every version of the algorithm.
- **Nothing written means nothing off.** A configuration without the key, an empty file or one that cannot be read (not UTF-8 text, a link out of the team space) switches nothing off.
- **Reading, not editing.** The screen shows the state; the team changes it in its configuration by pull request, like the other settings of its folder ([Team folder editing](../team-folder-editing/README.md)).
- **Isolation.** A team space reads only its own configuration: switching an algorithm off in one space leaves it on in the others (§11 Isolation).

## List the algorithms

Trigger: a member of a team space opens the Context screen.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListAlgorithms` | `TeamSpaceId: TeamSpaceId` |
| Prior state | Query | `RetrieveDisabledAlgorithms` | `TeamSpaceId: TeamSpaceId`; answers the identifiers the team switched off, as text |
| Outcome | Read Model | `AlgorithmList` | `Algorithms: list of AlgorithmRow (Algorithm: text, Version: number from 1, Enabled: yes or no)` |

It changes no state and raises no event.

Observed: `AlgorithmList.Algorithms` (count, `Algorithm`, `Version`, `Enabled`), in declaration order.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| List the algorithms | #199 AC-01 (E1.12, §19 Contexte zone 2) |
