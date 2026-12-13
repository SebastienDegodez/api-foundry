# Workflows from correlated traffic

A team describes the journeys its users really follow as Arazzo 1.1 workflows built from the calls its traffic correlates (E3.1): the calls that share a business correlation header, configurable, or the same `trace_id` when the header is missing (§14 H9), form a session; the sessions that start with the same operation form a journey, whose sequence most sessions follow is proposed as a workflow and whose other sequences are listed as variants. Each step is grounded in the contract as a Gherkin step is (E3.2, E3.4): an operation of the contract, a named example, the identifiers chained by the links of the contract, of the team's dictionary or of the observed `Location` header. A journey only `trace_id` correlated is marked « Needs review »: a trace covers one call and its sub-calls, never a whole journey. The raw traffic never leaves: the document and the read model hold operations, names, runtime expressions and counts, never a correlation id, a trace id, a header or a body value (§11 Données). The document is previewed with the checks of E1.10 before it can be downloaded (principle 1 of the PRD).

Contexts: [Test design](../design.md) (the sessions, the journeys, the composition), [Traffic observation](../traffic.md) (the exchanges kept, unchanged), [Team context](../teamcontext.md) (the links of `.foundry/dictionaries/links.yaml`, unchanged), [Proposal and decision](../proposal.md) (the preview, the checks, the download). Tactical design: [design.md](../../../architecture/design.md) § Workflows from correlated traffic, [proposal.md](../../../architecture/proposal.md) § Workflows from correlated traffic. PRD: E3.1, E3.2, E3.3, E3.4, E1.10, §10 (`arazzo/<workflow>.arazzo.yaml`), §11 Isolation and Données, §14 (H8, H9), §19 (Workflows Arazzo, zones 1 to 4).

```mermaid
timeline
  title Workflows from correlated traffic
  section Query
    TrafficWorkflowsOf : Test design, the sessions of the correlated calls, one journey per first operation, its majority sequence as a workflow grounded in the contract, its variants
    PreviewTrafficWorkflows : Proposal and decision, each workflow with its file, its digest and the checks of E1.10
    DownloadTrafficWorkflow : Proposal and decision, the file of one workflow, only as previewed and checked
  section Event
    none : nothing is written, nothing is recorded
  section Read Model
    TrafficWorkflows : each journey, its workflow built or not, its correlation, its sessions, needs review or not, its variants; what was not read
    TrafficWorkflowsPreview : the workflows, for each built one its file, digest and checks
```

## Compose the workflows of the correlated traffic

Context: Test design. Trigger: Proposal and decision, through its port `ITrafficWorkflowComposition`, answered by the published query of Test design (`Foundry.Application.Design.Published`), when a person builds the workflows of a contract from the team's traffic (Workflows screen, zone 1, « Build from traffic », with the correlation of zone 4). Before composing, Test design checks that the team may change the API of the contract (API ownership).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `TrafficWorkflowsOf` (`Foundry.Application.Design.Published`, `IDesignTrafficWorkflows`) | `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Correlation: CorrelationView` (`Header: text` — `x-correlation-id`, the default when blank —, `TraceFallback: yes/no`) |
| Reads | Gateway | `IWorkflowContractsGateway` | what the contract offers a workflow (unchanged) |
| Reads | Query | `ListObservedExchanges` (Traffic observation) | the exchanges the team space keeps, in the order they were kept, with their request and response headers and their trace id |
| Reads | Query | `ITeamSpaceLinks` (Team context) | the links the team declares (unchanged) |
| Then | Domain service | `LocationLinks` | the links the `Location` header shows (unchanged) |
| Then | Domain service | `JourneyFinder` | the sessions of the correlated calls, then the journeys: `Journeys` |
| Then | Domain service | `WorkflowComposer` | one `JourneyWorkflow` per journey, its steps grounded as a scenario's |
| Then | Gateway | `IGeneratedDocumentWriterGateway` | the document of each built workflow as YAML text |
| Outcome | Read Model | `TrafficWorkflows` | `Workflows: list of TrafficWorkflowView` (`Workflow: ScenarioWorkflowView` — its `Scenario` and `WorkflowId` the workflow's id `traffic-createorder`, its `Name` the operations of its steps, `createOrder → payOrder → getOrder → getPayment`, its `Feature` empty, its `BuiltFrom` `traffic`, its steps with their `Text` the operation, `POST /orders` —, `Journey: JourneyView` (`Correlation: text` — `x-correlation-id`, or `trace_id` —, `Review: yes/no`, `Sessions: count` — 18 —, `TraceSessions: count` — those of them only `trace_id` correlates —, `Variants: list of (Operations: list of OperationKey, Sessions: count, TraceSessions: count)`)), `Unread: list of (Kind, Count)` (`call`, `uncorrelated`, `single`, `session`, `variant`) |

Rules of the composition (E3.1, §14 H9):

- **The calls read.** The exchanges the team space keeps whose status is `2xx` and whose method and path match an operation of the contract (`OperationTemplate`, the fewest path parameters first), the 10 000 most recent (the older ones counted `call`), in the order Foundry kept them: Foundry keeps no time of a call, so the order of a session is the order of its reception. A failed call is not a step of a journey; a call of another API is not read.
- **Sessions (§14 H9).** A call belongs to the session of the value of the correlation header its request carries, else its response; when the call carries none (or a value blank or longer than 256 characters) and `TraceFallback` is yes, to the session of its `trace_id`; else it is counted `uncorrelated`. A session correlated by the header and one by a trace are never the same session. At most 1 000 sessions, the others counted `session`. The steps of a session are its calls' operations, in order, consecutive calls of one operation one step (a retry, or one call seen by two services).
- **Journeys.** A session of one step is no journey (`single`). The sessions that start with the same operation are one journey; its proposed sequence is the one most of its header-correlated sessions follow, then most of all its sessions, the first observed on a tie (`Sessions`: the sessions that follow it, `TraceSessions`: those of them only `trace_id` correlates); its other sequences are its `Variants`, most sessions first, then the first observed, at most 10 (the others counted `variant`). Journeys in the order their first session was observed.
- **Correlation and review.** A journey is correlated by the header (`Correlation` the header's name) when at least one session that follows its proposed sequence carries the header; else, no session of its proposed sequence carrying the header, by `trace_id` only, and it is marked `Review` yes, « Needs review »: a trace covers one call and its sub-calls, its workflow is shorter than the journey.
- **The workflow.** The proposed sequence becomes a workflow as a scenario does ([Workflows from Gherkin scenarios](../scenario-workflows/README.md#compose-the-workflows-of-the-scenarios)): each step on its operation, its success criterion the contract's first success status (`$statusCode == 201`), its parameters chained by the links of three sources, its named example coherent with the earlier steps; a step that cannot be grounded is flagged (`NoSuccessResponse`, `UnchainedParameter`, `NoExample`, `NoCoherentExample`) and the workflow is not built; more than 20 steps is `TooManySteps`. Its id is `traffic-` followed by its first operation's `operationId` (else the operation) in ASCII (`traffic-createorder`), cut to 64 characters before `-2` for a second of the same id; a scenario or lifecycle workflow never takes an id that starts with `traffic-` (it starts with `traffic_`), so no two workflows share a file; its file `arazzo/<id>.arazzo.yaml`; its title the `operationId` (else the operation) of each step joined by ` → `, the id when that is longer than 120 characters.
- **The document.** As a scenario's, with `x-foundry-correlation` (the header's name, or `trace_id`) in place of `x-foundry-scenario`. Only operations, names, runtime expressions and the contract's own statuses are written: no correlation id, trace id, header, path or body value of the traffic (§11 Données). The same contract, traffic, correlation and links give the same bytes.

Hostile input (§11 Données: the traffic, the contract and the team files are untrusted; one bad input never fails the others): the header's name is lower-cased and must be 1 to 64 letters, digits, `-`, `_` or `.` (`CorrelationHeaderInvalid`); a header value is compared as sent, never written; the bounds above (10 000 calls, 1 000 sessions, 20 steps, 10 variants a journey) and those of the contract and of the links of [Workflows from Gherkin scenarios](../scenario-workflows/README.md#compose-the-workflows-of-the-scenarios) apply. Another team space's traffic is never read (§11 Isolation).

Refusals (none changes state):

| Refusal | When | HTTP |
| --- | --- | --- |
| `CorrelationHeaderInvalid` | the header's name is not 1 to 64 letters, digits, `-`, `_` or `.` | 400 |
| `ContractNotSupported` | the contract is not OpenAPI 3.x | 422 |
| `ApiOwnedByAnotherTeam` | Microcks holds the contract's API for another team | 403 |

Observed: `TrafficWorkflows.Workflows[].Workflow.Built`, `.Workflow.Steps[].Operation`, `.Journey.Correlation`, `.Journey.Review`, `.Journey.Sessions`, `.Journey.Variants`; `.Workflow.Document` without any value of the traffic.

## Preview the workflows from traffic

Context: Proposal and decision. Trigger: the person picks the contract, sets the correlation of zone 4 and clicks « Build the workflows » under « Build from traffic » (Workflows screen, zone 1).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PreviewTrafficWorkflows` (`Foundry.Application.Proposal`) | `TeamSpaceId`, `Contract: ContractDocument`, `Correlation: CorrelationView` |
| Then | Query | `TrafficWorkflowsOf` | to Test design |
| Then | Gateway | `IDeliveryChecks` | per built workflow, its `DeliveryCandidate` (its file, the contract it is built from), as for a scenario's |
| Outcome | Read Model | `TrafficWorkflowsPreview` | `Workflows: TrafficWorkflows`, `Deliveries: list of (Scenario, WorkflowId, File, Digest: SHA-256 of the document, Checks: DeliveryVerdict)` |

Rules: the checks of E1.10 run as before any delivery, the `arazzo-1.1` check among them (« Structure validated by Foundry »). Nothing is kept: the download builds again from the same inputs. The links a workflow from traffic chains through the `Location` header are not proposed to the contract here: [Workflows from Gherkin scenarios](../scenario-workflows/README.md#propose-the-links-deduced-from-traffic) proposes them.

Observed: `TrafficWorkflowsPreview.Deliveries[].Checks` (`arazzo-1.1` passed), `.Digest`.

## Download a workflow from traffic

Context: Proposal and decision. Trigger: the person clicks « Download .arazzo.yaml » on the workflow from traffic shown in zone 3.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `DownloadTrafficWorkflow` (`Foundry.Application.Proposal`) | `TeamSpaceId`, `Contract`, `Correlation`, `WorkflowId: text`, `Previewed: text` (the `Digest` the person read) |
| Then | Query, Gateway | `TrafficWorkflowsOf`, `IDeliveryChecks` | the same composition, then the checks |
| Outcome | Read Model | `ScenarioWorkflowFile` | `Name: text` (`traffic-createorder.arazzo.yaml`), `Content: text` (YAML) |

Rules: the file is the document the person previewed; when the journey no longer gives that workflow or its document's digest is not the one previewed (new traffic, another correlation, the contract or the links changed), `ScenarioWorkflowOutdated`: the person previews again. A document a check fails on is `DeliveryBlocked`.

Refusals (none writes anything):

| Refusal | When | HTTP |
| --- | --- | --- |
| `ScenarioWorkflowOutdated` | no built workflow of that id, or not the one previewed | 409, « preview it again » |
| `DeliveryBlocked` | a check of E1.10 fails | 409 |

Observed: `ScenarioWorkflowFile.Content` equal to the previewed document.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Compose the workflows of the correlated traffic | #51 AC-01 (18 sessions sharing the correlation header give the workflow of their sequence), AC-02 (sessions correlated by `trace_id` only: the workflow marked « Needs review »), AC-03 (divergent sequences: the majority proposed, the variants listed, no raw exchange in the proposed file); zones 2 to 4 of the Workflows mock-up |
| Preview the workflows from traffic | #51 AC-01 (the workflow proposed, its structure validated by Foundry) |
| Download a workflow from traffic | #51 AC-03 (only the previewed document leaves, without raw exchange) |
