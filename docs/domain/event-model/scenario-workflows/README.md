# Workflows from Gherkin scenarios

A team describes a business journey end to end as an Arazzo 1.1 workflow built from one of its Gherkin scenarios (E3.1): each step of the scenario becomes a step of the workflow on an operation of the contract and one of its named examples (E3.2), the identifier a step creates is the one the next steps consume, through the `links` the contract declares (E3.4), and Foundry validates the structure of the document itself, since Microcks does not import Arazzo (E3.3, §14 H8). The document is previewed with the checks of E1.10 before it can be downloaded (principle 1 of the PRD). A scenario with a step Foundry cannot ground in the contract gives no workflow: the step is flagged, nothing is invented.

Contexts: [Test design](../design.md) (the composition), [Team context](../teamcontext.md) (the step patterns of `.foundry/mappings.yaml`, unchanged), [Proposal and decision](../proposal.md) (the preview, the checks, the download). Tactical design: [design.md](../../../architecture/design.md) § Workflows from Gherkin scenarios, [proposal.md](../../../architecture/proposal.md) § Workflows from Gherkin scenarios. PRD: E3.1, E3.2, E3.3, E3.4, E1.10, §10 (`arazzo/<workflow>.arazzo.yaml`), §11 Isolation and Données, §14 (H8, Gherkin → opérations), §19 (Workflows Arazzo, zones 2 and 3).

```mermaid
timeline
  title Workflows from Gherkin scenarios
  section Query
    ComposeScenarioWorkflows : Test design, one Arazzo workflow per scenario whose every step is grounded in the contract
    PreviewScenarioWorkflows : Proposal and decision, each workflow with its file, its digest and the checks of E1.10
    DownloadScenarioWorkflow : Proposal and decision, the file of one workflow, only as previewed and checked
  section Event
    none : nothing is written, nothing is recorded
  section Read Model
    ScenarioWorkflows : each scenario, built or not, its steps with operation, example, chained inputs, outputs, criteria or flag
    ScenarioWorkflowsPreview : the workflows, and for each built one its file, digest and checks
```

## Compose the workflows of the scenarios

Context: Test design. Trigger: Proposal and decision, through the open host service `application.design.api`, when a person builds the workflows of a contract from the team's feature files (Workflows screen, zone 1, « Build from Gherkin »). Before composing, Test design checks that the team may change the API of the contract (API ownership) and asks Team context for the Gherkin mappings ([Gherkin scenarios](../gherkin-scenarios/README.md#give-a-gherkin-generation-the-teams-mappings)).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ComposeScenarioWorkflows` (`application.design.api`) | `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Features: list of FeatureDocument` |
| Reads | Query | `RetrieveGherkinMappings` (Team context) | the step patterns of `.foundry/mappings.yaml`, in file order |
| Reads | Gateway | `ScenarioReader` | the scenarios of each feature, in file order |
| Reads | Gateway | `WorkflowContracts` | what the contract offers a workflow: per operation its `operationId`, its parameters, its first success status, the enumerated fields of its success body, its named examples and the `links` of its success response |
| Then | Domain service | `WorkflowComposer` | one `ScenarioWorkflow` per scenario |
| Then | Gateway | `GeneratedDocumentWriter` | the document of each built workflow as YAML text |
| Outcome | Read Model | `ScenarioWorkflows` | `Workflows: list of ScenarioWorkflowView` (`Scenario: ScenarioReference`, `Name: text`, `Feature: text`, `WorkflowId: text`, `Built: yes/no`, `File: text` — `arazzo/payer-une-commande.arazzo.yaml`, none when not built —, `Steps: list of WorkflowStepView` (`Position`, `Text`, `StepId`, `Operation: OperationKey`, `Example: text`, `Inputs: list of (Parameter, In, FromStep, Output)`, `Outputs: list of (Name, Expression)`, `Criteria: list of text`, `Flag: one of NoOperation \| NoSuccessResponse \| UnchainedParameter \| CriterionOutsideContract \| NoExample \| NoCoherentExample \| StepTooLong \| TooManySteps`, `Detail: text`), `Document: text`, none when not built), `Unread: list of (Kind, Count)` (`feature`, `scenario`, `pattern`, `match`) |

Rules of the composition (E3.1, E3.2, E3.4):

- **One scenario, one workflow.** Each scenario of the feature files gives one workflow, its steps the scenario's steps in their order (Given, When, Then alike; a `Background` is not a step of it). Its `workflowId` is the scenario's reference name in ASCII (`payer-une-commande`), a second workflow of the same id taking `-2`; its file `arazzo/<workflowId>.arazzo.yaml` (§10).
- **Each step on an operation.** A step takes the operation of the first step pattern of `.foundry/mappings.yaml` it matches whole ([Gherkin scenarios](../gherkin-scenarios/README.md)); a step no pattern matches, or whose pattern names an operation the contract does not hold, is flagged `NoOperation` (detail: the operation named, if any). An operation with no `2xx` response is flagged `NoSuccessResponse`.
- **Success criteria.** Every step requires the status of the first success response the contract declares (`$statusCode == 201`). A `{field}` the pattern captures that names a property of that success body, enumerated by the contract, adds `$response.body#/<field> == '<value>'` when the step's value is one of the enumerated values (`la commande est au statut PAID` → `$response.body#/status == 'PAID'`); a value outside the enumeration, or a property the contract does not enumerate, is flagged `CriterionOutsideContract` (detail: the field): Foundry writes no value the contract does not declare. A capture that names no property of the success body is an input of the example, never written.
- **Identifiers chained by the links.** A step's operation is the target of a link of an earlier step's success response (its `operationId`, or its local `operationRef`) whose parameter names one of the step's declared parameters (`orderId`, or `path.orderId`): the step takes `$steps.<earlier step>.outputs.<parameter>` and the earlier step outputs `<parameter>: <the link's expression>` (`orderId: $response.body#/id`); the closest earlier step wins. Only `$response.body#<pointer>` and `$response.header.<name>` expressions are followed; a parameter name Arazzo cannot hold as an output name is not. A path parameter of the step that no link feeds is flagged `UnchainedParameter` (detail: the parameter): no step consumes an identifier no earlier step produced.
- **Each step on an existing example.** The step names one named example of its operation's success response (`x-foundry-example`), in contract order: the first whose success body holds the value of each criterion and, for each identifier the step consumes from a body, the same value at the earlier step's example as in the parameter of its own (the order created as `ORD-104233` is the one read: `ORD-104233`). No named example: `NoExample`; none coherent: `NoCoherentExample`. An example name longer than 64 characters, with the shape of a secret or reading as a value is never a candidate.
- **No incomplete workflow.** A scenario with a flagged step gives no document: it is listed `Built` no, every step shown, the flagged ones with their flag. A scenario of more than 20 steps is flagged `TooManySteps` and not read further; a step longer than 300 characters is flagged `StepTooLong`.
- **The document.** `arazzo: 1.1.0`; `info` (`title`: the scenario's name, its reference when the name holds the shape of a secret or exceeds 120 characters; `version: 1.0.0`); one `sourceDescriptions` entry of type `openapi`, named after the API (`order-api`), its `url` the contract's file name beside the `arazzo/` folder (`../order-api-1.3.yaml`); one workflow with `x-foundry-scenario` (the scenario's reference) and its steps: `stepId` (the `operationId` when it is a plain name, else the operation in lower case), `operationId` (or `operationPath` `{$sourceDescriptions.<name>.url}#/paths/<path>/<method>` when the contract gives none or one that is not a plain name), `x-foundry-example`, `parameters` (`name`, `in`, `value`), `successCriteria` (`condition`) and `outputs`. No value of an example and no text of a step enters it: only names, runtime expressions and the enumerated values of criteria (§11 Données). The same contract, features and mappings give the same bytes.

Hostile input (§11 Données: feature files, contracts and team files are untrusted; one bad input never fails the others):

- Feature files: at most 20 per request and 256 Ki characters each; at most 100 scenarios in all; the others are not read and are counted (`feature`, `scenario`). A file Gherkin cannot parse holds no scenario.
- Step patterns: at most 200, each at most 200 characters with at most 6 parameters; the others are ignored and counted (`pattern`). Matching a step against a pattern reads at most 20 000 characters: a match that would read more is abandoned, counted (`match`), and the step tries the next pattern. No pattern of the contract ever runs.
- Contract: read once by swagger-parser; at most 500 operations, 50 named examples an operation, 200 scalar values an example (16 levels), 20 links a response and 20 parameters a link, 200 enumerated fields of 100 values; what goes beyond is not read. A contract that is not OpenAPI 3.x is `ContractNotSupported`.
- `.foundry/mappings.yaml`: a file larger than 1 MiB, outside the team space's folder or unreadable reads as no mapping, logged; an entry without pattern or operation is skipped alone.
- Every text written in the document is quoted unless plain-safe (`PlainSafeQuoting`).

Refusals (none changes state):

| Refusal | When | HTTP |
| --- | --- | --- |
| `ContractNotSupported` | the contract is not OpenAPI 3.x | 422 |
| `ApiOwnedByAnotherTeam` | Microcks holds the contract's API for another team | 403 |

Observed: `ScenarioWorkflows.Workflows[].Built`, `.Steps[].Operation`, `.Steps[].Example`, `.Steps[].Inputs`, `.Steps[].Outputs`, `.Steps[].Criteria`, `.Steps[].Flag`; `.Document` validated by the `arazzo-1.1` check.

## Preview the workflows

Context: Proposal and decision. Trigger: the person picks the contract and the feature files and clicks « Build from Gherkin » (Workflows screen, zone 1).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PreviewScenarioWorkflows` (`application.proposal.query`) | `TeamSpaceId`, `Contract: ContractDocument`, `Features: list of FeatureDocument` |
| Then | Query | `ComposeScenarioWorkflows` | to Test design |
| Then | Gateway | `DeliveryChecks` | per built workflow, `Candidate: DeliveryCandidate` (its file `arazzo/<workflowId>.arazzo.yaml`, the contract it is built from, a title naming the file) |
| Outcome | Read Model | `ScenarioWorkflowsPreview` | `Workflows: ScenarioWorkflows`, `Deliveries: list of (Scenario, File, Digest: SHA-256 of the document, Checks: DeliveryVerdict)` |

Rules:

- The checks of E1.10 run as before any delivery. The new format check `arazzo-1.1` validates each Arazzo file (`*.arazzo.yaml`): against the Arazzo JSON schema published by the OpenAPI Initiative, its version pattern opened to 1.1 (Foundry writes none of what 1.1 adds), then each `stepId` and `workflowId` unique and each `$steps.<id>.outputs.<name>` naming an output of an earlier step of its workflow. The contract the workflow is built from is read by `openapi-valid`; the document's text by `no-secret`. The checks that read only APIExamples files have nothing to read. The APIExamples check no longer fails an Arazzo file as unrecognised: the `arazzo-1.1` check reads it.
- « Structure validated by Foundry » is the `arazzo-1.1` check passed.
- Nothing is kept: the download builds again from the same inputs.

## Download a workflow

Context: Proposal and decision. Trigger: the person clicks « Download .arazzo.yaml » on the workflow shown in zone 3.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `DownloadScenarioWorkflow` (`application.proposal.query`) | `TeamSpaceId`, `Contract`, `Features`, `Scenario: ScenarioReference` (text), `Previewed: text` (the `Digest` the person read) |
| Then | Query, Gateway | `ComposeScenarioWorkflows`, `DeliveryChecks` | the same composition, then the checks |
| Outcome | Read Model | `ScenarioWorkflowFile` | `Name: text` (`payer-une-commande.arazzo.yaml`), `Content: text` (YAML) |

Rules:

- The file is the document the person previewed: when the scenario no longer gives a workflow or its document's digest is not the one previewed (the features, the contract or the team's mappings changed), `ScenarioWorkflowOutdated`; the person previews again.
- A document a check fails on is `DeliveryBlocked`: Foundry never lets an invalid Arazzo document out.
- The pull request of the `arazzo/` file is not offered yet.

Refusals (none writes anything):

| Refusal | When | HTTP |
| --- | --- | --- |
| `ScenarioWorkflowOutdated` | the scenario gives no workflow, or not the one previewed | 409, « preview it again » |
| `DeliveryBlocked` | a check of E1.10 fails | 409 |

Observed: `ScenarioWorkflowsPreview.Deliveries[].Checks` (`arazzo-1.1` passed), `.Digest`; `ScenarioWorkflowFile.Content` equal to the previewed `Document`.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Compose the workflows of the scenarios | #50 AC-01 (a scenario of 4 steps covered by the contract gives a workflow of 4 steps), AC-02 (each step on an operation of the contract and an existing example), AC-03 (the identifier created is the one the next step consumes, through the contract's `links`; the success criterion taken over), AC-04 (a step without operation: no workflow, the step flagged); zones 2 and 3 of the Workflows mock-up |
| Preview the workflows | #50 AC-01 (its structure validated by Foundry: the `arazzo-1.1` check) |
| Download a workflow | #50 AC-01 (the document leaves only as previewed and checked) |
