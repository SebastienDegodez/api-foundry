# Resource lifecycle

A team covers every state of a resource and knows which transitions are left to describe (E3.5, §8 `state.transitions`): the technique « transitions d'états » gives one example per state of the resource, a workflow is built for each path of transitions, and the coverage counts the transitions the contract describes on those possible. The transitions are deduced from the request and response examples of the contract, and the team may declare more in its dictionary (§14 « Transitions d'états »): a transition the team declares and no example describes is the one left to describe. Nothing is invented: a state the contract does not enumerate gets no example, a transition no example describes gets no workflow step.

Contexts: [Test design](../design.md) (the examples per state, the lifecycles, their workflows and their coverage), [Team context](../teamcontext.md) (the transitions of `.foundry/dictionaries/transitions.yaml`), [Proposal and decision](../proposal.md) (unchanged: the preview, checks and download of the workflows; the coverage of a proposal). Entry point: `Foundry.Api` (Generate screen zone 6, Workflows screen zones 2 and 3, Overview zone 7 through `GET /api/proposals/{id}/coverage`). Tactical design: [design.md](../../../architecture/design.md) § Resource lifecycle, [teamcontext.md](../../../architecture/teamcontext.md) § Gateway. PRD: E3.5, E1.2, E1.12, §8, §14, E5.2, §19 (Revue des exemples zone 3, Vue d'ensemble zone 7, Workflows Arazzo zones 2 and 3).

```mermaid
timeline
  title Resource lifecycle
  section Command
    GenerateExamples : with the technique state-transitions
  section Query
    ITeamSpaceTransitions : Team context, the transitions of .foundry/dictionaries/transitions.yaml
    ScenarioWorkflowsOf : Test design, the workflows of the scenarios, then one per path of transitions
    ReportTransitionCoverage : Test design, transitions covered on transitions possible
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision), unchanged
  section Read Model
    ProposalReview : one item per state, technique state-transitions, algorithm state.transitions v1
    TeamTransitions : the transitions the team declares
    ScenarioWorkflows : a workflow per path, built from state-transitions
    TransitionCoverage : covered, possible, the transitions left to describe
```

## Lifecycle of a resource

What `state.transitions v1` reads, in the contract as `IWorkflowContractsGateway` gives it ([scenario workflows](../scenario-workflows/README.md#compose-the-workflows-of-the-scenarios)):

- **State field.** A top-level property of a success body that the contract enumerates and whose name is `status` or `state`, or ends with it, letters and digits only, case ignored (`status`, `orderStatus`, `state`). One lifecycle per field name and enumerated values, in contract order, at most 5 (the others counted `lifecycle`). Its states are the enumerated values, in contract order.
- **Starts.** An operation other than `GET`, without path parameter, whose success body holds the state field (`POST /orders`): each of its named examples answers a start state (`PENDING`). The first example of each start state wins, in contract order.
- **Transitions described by the examples.** An operation P whose success body holds the state field has a link (the contract's `links`, then the team's [links](../scenario-workflows/README.md#read-the-links-the-team-declares), in that order) to an operation T other than `GET` whose success body holds it too: an example of T describes the transition from the state an example of P answers to the state its own answer holds when, for every parameter of the link written `$response.body#<pointer>`, T's example takes as that parameter the value P's example answers at the pointer, and the two states differ (`payOrder` takes `ORD-104233`, which `createOrder` answers at `PENDING`, and answers `PAID`: PENDING → PAID by `POST /orders/{orderId}/payments`). A link without such a parameter describes nothing. One transition per pair of states, the first found in contract order. At most 50 operations a lifecycle and 10 000 pairs of examples examined a lifecycle; each lifecycle stopped on that bound is counted `pair`.
- **Transitions the team declares.** Each entry of `.foundry/dictionaries/transitions.yaml` (`field`, `from`, `to`) belongs to the first lifecycle of that field name that enumerates its `from` state, else its `to` state; an entry no lifecycle takes counts in no figure. One of its two states may be one the contract does not enumerate yet: the team declares what the contract does not describe (`PENDING → CANCELLED` on a `status` enumerating `PENDING`, `PAID`, `SHIPPED`, E3.5), so such a transition is possible and named missing; it is the team's file that says it, not a deduction. A declared transition is possible; it is described only when an example describes it.
- **Paths.** From each start state, the described transitions are followed in their order, a state never visited twice, until no transition leads to a state not yet visited: each path of at least one transition is one path of the lifecycle (PENDING → PAID → SHIPPED). At most 20 paths a lifecycle, 19 transitions a path and 1 000 steps of the search a lifecycle (each transition tried from a partial path is one); each lifecycle whose search stops on a bound with paths left is counted `path`.

## Generate one example per state

Context: Test design. Trigger: a person asks for the examples of the loaded contract with the technique « transitions d'états » (`state-transitions`), on the Generate screen (zone 6) or with `foundry generate --technique state-transitions`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | as in [boundary values](../boundary-values-and-partitions/README.md#generate-boundary-values), `Techniques` holding `state-transitions` |
| State change | Domain Event | `ProposalSubmitted` | unchanged |
| Outcome | Read Model | `ProposalReview` | one item per state, `Technique` = `state-transitions`, `Algorithm` = `state.transitions v1` |

Rules:

- Each `GET` operation whose first success response body has a state field (the first in declaration order) gives one example per enumerated value, in contract order, at most 100: the nominal example, its state field set to that value and traced `technique state.transitions v1`, its path parameters its own, the key Microcks dispatches on (PRD §5), even when the contract gives the response an example. That identifier is numbered, or, when the schema accepts no number (a pattern, a UUID), drawn again, at most 200 times: states still share one when Foundry finds no other value the schema accepts — an `enum` with fewer values than states, a pattern of nearly as few values as states, a pattern Foundry cannot write (look-ahead, `\b`) or whose texts it writes shorter than `minLength`, a text already at its `maxLength`, a format it does not generate (`ulid`) — or when a team's dictionary gives no other value; the generation of a pipeline names each such example. The body answers the resource the request names: its property named as a path parameter, else, for the identifier the path ends with (`claimId`), its `id`, takes the value of the path when its schema accepts it; the rest is what the contract declares, and the `nominal` example is left as the contract declares it. The example is named `state.transitions <field> <state>` (`state.transitions status PAID`).
- Any other operation gives no example and no coverage gap: the technique designs states, not fields.

Observed: `ProposalReview.Items` (`Technique` = `state-transitions`, `Algorithm` = `state.transitions v1`, one per state of `status`), the APIExamples file (the value of `status` in each response); the Review screen (zone 3) shows « State transitions, state.transitions v1 ».

## Read the transitions the team declares

Context: Team context. Trigger: Test design, through the open host service `Foundry.Application.Shared.TeamContext`, when it reports the transition coverage of a team space; the composition of the workflows does not read it: a declared transition gives no workflow step.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ITeamSpaceTransitions` | `TeamSpaceId: TeamSpaceId` |
| Reads | Gateway | `ITeamTransitionFilesGateway` | `.foundry/dictionaries/transitions.yaml` of that team space only |
| Outcome | Read Model | `TeamTransitions` | `Transitions: list of TeamTransitionView` (`Field: text`, `From: text`, `To: text`), in file order |

Rules: the file is read again on every request; a file larger than 1 MiB, that is not a regular file (a symbolic link, a folder), outside the team space's folder or unreadable reads as no transition, logged without its content; at most 200 entries kept, those skipped not counted; an entry missing its field, its from or its to state, one of them over 100 characters, or from and to the same, is skipped alone. `transitions.yaml` is a reserved name of `.foundry/dictionaries/`, like `links.yaml`: it holds transitions, not values; generations never read it as a dictionary and the Context screen does not list it.

Observed: `TeamTransitions.Transitions`, through `TransitionCoverage.Missing`.

## Compose a workflow per path

Context: Test design. Trigger: [Compose the workflows of the scenarios](../scenario-workflows/README.md#compose-the-workflows-of-the-scenarios): the person builds the workflows of a contract on the Workflows screen (« Build from Gherkin », the feature files optional). After the workflows of the scenarios, the composition adds one workflow per path of each lifecycle of the contract.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ScenarioWorkflowsOf` (`Foundry.Application.Design.Published`, `IDesignScenarioWorkflows`) | unchanged; `Features` may be empty |
| Reads | Query | `ITeamSpaceLinks`, `ListObservedExchanges` | unchanged |
| Then | Domain service | `StateTransitionsV1` | the lifecycles of the contract, their transitions described along the contract's and the team's links, their paths |
| Then | Domain service | `LifecycleComposer` | one `ScenarioWorkflow` per path, each step grounded as a step of a scenario |
| Outcome | Read Model | `ScenarioWorkflows` | each workflow gains `BuiltFrom: one of gherkin \| state-transitions`; `Unread` gains the kinds `lifecycle`, `pair`, `path` |

Rules:

- A path gives the steps: its start's operation, then the operation of each transition, each with the criterion `$response.body#/<field> == '<state>'` of the state it leads to; the steps are grounded as the steps of a scenario (links of three sources, a coherent named example, nothing invented): a step that cannot be grounded is flagged and the workflow not built.
- Its `workflowId` is `<field>-<state>-<state>…` in ASCII (`status-pending-paid-shipped`), at most 64 characters, `-2` when already taken by a workflow of the request; its title `status: PENDING → PAID → SHIPPED`; its reference (`x-foundry-scenario`) `state-transitions#<workflowId>`. Each step's text is its state (`PENDING`) or its transition (`PENDING → PAID`).
- Preview, checks (`arazzo-1.1`), digest and download are those of the scenario workflows, by `workflowId`; the Workflows screen shows « State transitions · status » in the column « Built from », and builds from the contract alone, the feature files optional.

Observed: `ScenarioWorkflows.Workflows[]` with `BuiltFrom` = `state-transitions`, `.Steps[].Operation` (`POST /orders`, `POST /orders/{orderId}/payments`, `POST /orders/{orderId}/shipment`), `.Steps[].Criteria`, `.Built`; the document validated by the `arazzo-1.1` check.

## Report the transition coverage

Context: Test design, through `ReportTransitionCoverage` of `Foundry.Application.Design` (a use case that the entry point calls). Trigger: a person opens the coverage of a proposal (Overview, zone 7); the entry point asks it with the proposal's source contract, beside the queries of [coverage](../coverage/README.md#report-the-coverage-of-a-proposal).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReportTransitionCoverage` | `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| Reads | Gateway, Query | `IWorkflowContractsGateway`, `ITeamSpaceLinks`, `ITeamSpaceTransitions` | the contract's lifecycles, the team's links and transitions |
| Outcome | Read Model | `TransitionCoverage` | `Covered: count`, `Possible: count`, `Missing: list of (Field: text, From: text, To: text)` |

Rules:

- The possible transitions of a lifecycle are those its examples describe and those the team declares, each pair of states once; the covered ones are those the examples describe. `Missing` lists the declared transitions no example describes, in file order (`status`, `PENDING`, `CANCELLED`).
- The figures add up the lifecycles of the contract; a contract without lifecycle, or a proposal without source contract, reports `0` on `0`.
- A contract that is not OpenAPI 3.x reports `0` on `0`: the coverage never fails on it.

Observed: `GET /api/proposals/{id}/coverage` answers `transitions` (`covered`, `possible`, `missing[]` with `field`, `from`, `to`); zone 7 of the Overview shows « State transitions covered / possible transitions » and names each missing transition (« Not covered: status PENDING → CANCELLED »).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Generate one example per state | #53 AC-01 (3 states, 3 examples, each citing `state.transitions v1`); zone 3 of the Review mock-up |
| Compose a workflow per path | #53 AC-02 (the path « créer, payer, expédier »); zones 2 and 3 of the Workflows mock-up |
| Read the transitions the team declares | #53 AC-03 (PO answer of 2026-11-15: deduced and declared) |
| Report the transition coverage | #53 AC-03 (2 on 3, PENDING → CANCELLED named); zone 7 of the Overview mock-up |
