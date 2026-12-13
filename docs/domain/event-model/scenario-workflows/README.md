# Workflows from Gherkin scenarios

A team describes a business journey end to end as an Arazzo 1.1 workflow built from one of its Gherkin scenarios (E3.1): each step of the scenario becomes a step of the workflow on an operation of the contract and one of its named examples (E3.2), the identifier a step creates is the one the next steps consume, through the `links` the contract declares, a link the team declares in its dictionary or one deduced from the `Location` header observed in its traffic (E3.4), and Foundry validates the structure of the document itself, since Microcks does not import Arazzo (E3.3, §14 H8). The document is previewed with the checks of E1.10 before it can be downloaded (principle 1 of the PRD). A scenario with a step Foundry cannot ground in the contract gives no workflow: the step is flagged, nothing is invented. A link deduced from the traffic is proposed as an addition of `links` to the contract, a minimal patch the person previews before the contract changes (E3.7).

Contexts: [Test design](../design.md) (the composition, the links deduced from the `Location` header), [Team context](../teamcontext.md) (the step patterns of `.foundry/mappings.yaml`, unchanged; the links of `.foundry/dictionaries/links.yaml`), [Traffic observation](../traffic.md) (the exchanges kept, unchanged), [Contract governance](../contract.md) (the minimal patch that adds the links), [Proposal and decision](../proposal.md) (the preview, the checks, the downloads). Tactical design: [design.md](../../../architecture/design.md) § Workflows from Gherkin scenarios, [proposal.md](../../../architecture/proposal.md) § Workflows from Gherkin scenarios, [teamcontext.md](../../../architecture/teamcontext.md) § Gateway, [contract.md](../../../architecture/contract.md) § Corrections. PRD: E3.1, E3.2, E3.3, E3.4, E3.7, E1.10, E1.15, §10 (`arazzo/<workflow>.arazzo.yaml`), §11 Isolation and Données, §14 (H8, Gherkin → opérations), §19 (Workflows Arazzo, zones 2 and 3).

```mermaid
timeline
  title Workflows from Gherkin scenarios
  section Query
    ITeamSpaceLinks : Team context, the links of .foundry/dictionaries/links.yaml
    ScenarioWorkflowsOf : Test design, one Arazzo workflow per scenario whose every step is grounded in the contract, its links from the contract, the dictionary or the observed Location header
    ProposeContractLinks : Contract governance, the minimal patch that adds the links deduced from traffic
    PreviewScenarioWorkflows : Proposal and decision, each workflow with its file, its digest and the checks of E1.10, and the links proposed to the contract
    DownloadScenarioWorkflow : Proposal and decision, the file of one workflow, only as previewed and checked
    DownloadContractLinks : Proposal and decision, the contract with its links, only as previewed
  section Event
    none : nothing is written, nothing is recorded
  section Read Model
    TeamLinks : the links the team declares between its operations
    ScenarioWorkflows : each scenario, built or not, its steps with operation, example, chained inputs and the origin of their link, outputs, criteria or flag; the links deduced from traffic that a built workflow chains
    ContractLinksProposal : the contract with the links added, the links refused
    ScenarioWorkflowsPreview : the workflows, for each built one its file, digest and checks, and the links proposal with its diff and digest
```

## Compose the workflows of the scenarios

Context: Test design. Trigger: Proposal and decision, through its port `IScenarioWorkflowComposition`, answered by the published query of Test design (`Foundry.Application.Design.Published`), when a person builds the workflows of a contract from the team's feature files (Workflows screen, zone 1, « Build from Gherkin »). Before composing, Test design checks that the team may change the API of the contract (API ownership) and asks Team context for the Gherkin mappings ([Gherkin scenarios](../gherkin-scenarios/README.md#give-a-gherkin-generation-the-teams-mappings)).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ScenarioWorkflowsOf` (`Foundry.Application.Design.Published`, `IDesignScenarioWorkflows`) | `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Features: list of FeatureDocument` |
| Reads | Query | `ITeamSpaceMappings.GherkinOf` (Team context) | the step patterns of `.foundry/mappings.yaml`, in file order |
| Reads | Gateway | `IScenarioReaderGateway` | the scenarios of each feature, in file order |
| Reads | Gateway | `IWorkflowContractsGateway` | what the contract offers a workflow: per operation its `operationId`, its parameters, its first success status, the enumerated fields of its success body, its named examples and the `links` of its success response |
| Reads | Query | `ITeamSpaceLinks` (Team context) | the links the team declares in `.foundry/dictionaries/links.yaml` ([below](#read-the-links-the-team-declares)) |
| Reads | Query | `ListObservedExchanges` (Traffic observation) | the exchanges the team space keeps, with their response headers and bodies |
| Then | Domain service | `LocationLinks` | the links deduced from the `Location` headers of those exchanges: `DeducedLinks` |
| Then | Domain service | `WorkflowComposer` | one `ScenarioWorkflow` per scenario, its links from the contract, then the team's, then those deduced (`LinkedContract`) |
| Then | Gateway | `IGeneratedDocumentWriterGateway` | the document of each built workflow as YAML text |
| Outcome | Read Model | `ScenarioWorkflows` | `Workflows: list of ScenarioWorkflowView` (`Scenario: ScenarioReference`, `Name: text`, `Feature: text`, `WorkflowId: text`, `Built: yes/no`, `File: text` — `arazzo/payer-une-commande.arazzo.yaml`, none when not built —, `Steps: list of WorkflowStepView` (`Position`, `Text`, `StepId`, `Operation: OperationKey`, `Example: text`, `Inputs: list of (Parameter, In, FromStep, Output, Origin: one of contract \| dictionary \| location)`, `Outputs: list of (Name, Expression, Origin)`, `Criteria: list of text`, `Flag: one of NoOperation \| NoSuccessResponse \| UnchainedParameter \| CriterionOutsideContract \| NoExample \| NoCoherentExample \| StepTooLong \| TooManySteps`, `Detail: text`), `Document: text`, none when not built), `Unread: list of (Kind, Count)` (`feature`, `scenario`, `pattern`, `match`), `DeducedLinks: list of DeducedLinkView` (`Operation: OperationKey` — `POST /orders` —, `Status: text` — `201` —, `Target: OperationKey` — `GET /orders/{orderId}` —, `TargetId: text` — `getOrder`, none when the target has no plain `operationId` —, `Parameters: list of (Name, Expression)` — `orderId`, `$response.body#/id` —, `Calls: count` — 18 —): the links deduced from the traffic that a built workflow chains |

After the workflows of the scenarios, the composition adds one workflow per path of transitions of each lifecycle of the contract, built from `state-transitions` ([resource lifecycle](../resource-lifecycle/README.md#compose-a-workflow-per-path)); the feature files may then be none.

Rules of the composition (E3.1, E3.2, E3.4):

- **One scenario, one workflow.** Each scenario of the feature files gives one workflow, its steps the scenario's steps in their order (Given, When, Then alike; a `Background` is not a step of it). Its `workflowId` is the scenario's reference name in ASCII (`payer-une-commande`), a second workflow of the same id taking `-2`; its file `arazzo/<workflowId>.arazzo.yaml` (§10).
- **Each step on an operation.** A step takes the operation of the first step pattern of `.foundry/mappings.yaml` it matches whole ([Gherkin scenarios](../gherkin-scenarios/README.md)); a step no pattern matches, or whose pattern names an operation the contract does not hold, is flagged `NoOperation` (detail: the operation named, if any). An operation with no `2xx` response is flagged `NoSuccessResponse`.
- **Success criteria.** Every step requires the status of the first success response the contract declares (`$statusCode == 201`). A `{field}` the pattern captures that names a property of that success body, enumerated by the contract, adds `$response.body#/<field> == '<value>'` when the step's value is one of the enumerated values (`la commande est au statut PAID` → `$response.body#/status == 'PAID'`); a value outside the enumeration, or a property the contract does not enumerate, is flagged `CriterionOutsideContract` (detail: the field): Foundry writes no value the contract does not declare. A capture that names no property of the success body is an input of the example, never written.
- **Identifiers chained by the links.** A step's operation is the target of a link of an earlier step's success response (its `operationId`, or its local `operationRef`) whose parameter names one of the step's declared parameters (`orderId`, or `path.orderId`): the step takes `$steps.<earlier step>.outputs.<parameter>` and the earlier step outputs `<parameter>: <the link's expression>` (`orderId: $response.body#/id`); the closest earlier step wins. Only `$response.body#<pointer>` and `$response.header.<name>` expressions are followed; a parameter name Arazzo cannot hold as an output name is not. A path parameter of the step that no link feeds is flagged `UnchainedParameter` (detail: the parameter): no step consumes an identifier no earlier step produced.
- **Links of three sources (E3.4).** The links of an earlier step's operation are, in this order: the `links` of its success response in the contract (origin `contract`), the links the team declares for that operation (`dictionary`), then those deduced from the `Location` headers observed on it (`location`). The first that feeds the parameter wins, the closest earlier step first, as for the contract's: a declared link never replaces one the contract writes, a deduced one never replaces a declared one. Each chained input and each output shows the origin of its link.
- **Links the team declares.** An entry of `.foundry/dictionaries/links.yaml` names its `operation` (`POST /orders/{orderId}/payments`), its `target` (`GET /payments/{paymentId}`) and its `parameters`, each a name and a runtime expression (`paymentId: $response.body#/paymentId`): a link of the operation to the target, as the contract would write it. An entry whose operation or target the contract does not hold links nothing.
- **Links deduced from the `Location` header (E3.4).** For each exchange the team space keeps whose status is `2xx`, whose method and path match an operation of the contract (`OperationTemplate`, the fewest path parameters first) and whose response carries a `Location` header naming a resource of the host it reached (a path, or an absolute URL on that host; a URL of another host, or any absolute URL when the host is unknown, is not read): the path of that header (a path, or the path of an absolute URL, without its query and fragment, at most 2 048 characters) matched against the paths of the contract's `GET` operations names the operation it leads to (another operation than the one called); each path parameter of that target takes the identifier the `Location` names at its place (`ORD-104233` in `/orders/ORD-104233` for `/orders/{orderId}`), and its expression is the member of the observed response body that holds that same identifier, top level only (`$response.body#/id`): Arazzo and OpenAPI runtime expressions cannot cut a header, so `$response.header.Location` would hand the next step the whole path, never the identifier. A parameter whose identifier no member of the body holds, or whose member name is not plain (letters, digits, `_`, `-`, at most 64 characters) or reads as a value, is not deduced. One link per operation and target, its expression the one most calls agree on (the first observed on a tie), counted by the calls whose `Location` named that target and whose body fed at least one of its parameters (`Calls`, 18). Only names leave the deduction: no identifier, no header and no body value is written (§11 Données).
- **Each step on an existing example.** The step names one named example of its operation's success response (`x-foundry-example`), in contract order: the first whose success body holds the value of each criterion and, for each identifier the step consumes from a body, the same value at the earlier step's example as in the parameter of its own (the order created as `ORD-104233` is the one read: `ORD-104233`). No named example: `NoExample`; none coherent: `NoCoherentExample`. An example name longer than 64 characters, with the shape of a secret or reading as a value is never a candidate.
- **No incomplete workflow.** A scenario with a flagged step gives no document: it is listed `Built` no, every step shown, the flagged ones with their flag. A scenario of more than 20 steps is flagged `TooManySteps` and not read further; a step longer than 300 characters is flagged `StepTooLong`.
- **The document.** `arazzo: 1.1.0`; `info` (`title`: the scenario's name, its reference when the name holds the shape of a secret or exceeds 120 characters; `version: 1.0.0`); one `sourceDescriptions` entry of type `openapi`, named after the API (`order-api`), its `url` the contract's file name beside the `arazzo/` folder (`../order-api-1.3.yaml`); one workflow with `x-foundry-scenario` (the scenario's reference) and its steps: `stepId` (the `operationId` when it is a plain name, else the operation in lower case), `operationId` (or `operationPath` `{$sourceDescriptions.<name>.url}#/paths/<path>/<method>` when the contract gives none or one that is not a plain name), `x-foundry-example`, `parameters` (`name`, `in`, `value`), `successCriteria` (`condition`) and `outputs`. No value of an example and no text of a step enters it: only names, runtime expressions and the enumerated values of criteria (§11 Données). The same contract, features and mappings give the same bytes.

Hostile input (§11 Données: feature files, contracts and team files are untrusted; one bad input never fails the others):

- Feature files: at most 20 per request and 256 Ki characters each; at most 100 scenarios in all; the others are not read and are counted (`feature`, `scenario`). A file Gherkin cannot parse holds no scenario.
- Step patterns: at most 200, each at most 200 characters with at most 6 parameters; the others are ignored and counted (`pattern`). Matching a step against a pattern reads at most 20 000 characters: a match that would read more is abandoned, counted (`match`), and the step tries the next pattern. No pattern of the contract ever runs.
- Traffic: the exchanges Traffic observation keeps for the team space; of those with a `2xx` status and a `Location` on their host, the 1 000 most recent are read; only those with a `Location` header have their body read, its top-level members only, a body longer than 64 Ki characters not read; a `Location` longer than 2 048 characters, a body that is not a JSON object or an exchange that matches no operation is ignored, never an error: one exchange never fails the composition. Another team space's traffic is never read (§11 Isolation).
- `.foundry/dictionaries/links.yaml`: read only when it is a regular file (never a named pipe, a folder or a link), within 2 seconds; a file larger than 1 MiB, outside the team space's folder or unreadable reads as no link, logged; at most 200 entries, 20 parameters an entry, an operation, a target or an expression of at most 300 characters; an entry missing its operation, target or parameters is skipped alone. It is not a value dictionary: generations never read it as one.
- Contract: read once by Microsoft.OpenApi; at most 500 operations, 50 named examples an operation, 200 scalar values an example (16 levels), 20 links a response and 20 parameters a link, 200 enumerated fields of 100 values; what goes beyond is not read. A contract that is not OpenAPI 3.x is `ContractNotSupported`.
- `.foundry/mappings.yaml`: a file larger than 1 MiB, outside the team space's folder or unreadable reads as no mapping, logged; an entry without pattern or operation is skipped alone.
- Every text written in the document is quoted unless plain-safe (`PlainSafeQuoting`).

Refusals (none changes state):

| Refusal | When | HTTP |
| --- | --- | --- |
| `ContractNotSupported` | the contract is not OpenAPI 3.x | 422 |
| `ApiOwnedByAnotherTeam` | Microcks holds the contract's API for another team | 403 |

Observed: `ScenarioWorkflows.Workflows[].Built`, `.Steps[].Operation`, `.Steps[].Example`, `.Steps[].Inputs` (with their `Origin`), `.Steps[].Outputs`, `.Steps[].Criteria`, `.Steps[].Flag`; `.Document` validated by the `arazzo-1.1` check; `ScenarioWorkflows.DeducedLinks`.

## Read the links the team declares

Context: Team context. Trigger: Test design, through the open host service `Foundry.Application.Shared.TeamContext`, when it composes the workflows of a team space.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ITeamSpaceLinks` | `TeamSpaceId: TeamSpaceId` |
| Reads | Gateway | `ITeamLinkFilesGateway` | `.foundry/dictionaries/links.yaml` of that team space only |
| Outcome | Read Model | `TeamLinks` | `Links: list of TeamLinkView` (`Operation: text`, `Target: text`, `Parameters: list of (Name: text, Expression: text)`), in file order |

Rules: the file is read again on every request, so that a link merged in the repository chains the next build; its bounds are those of the composition above. `RetrieveGenerationSettings` and `RetrieveTeamDictionaries` leave `links.yaml` out: it holds links, not values. `links.yaml` is a reserved name of `.foundry/dictionaries/`: `ListDictionaries` does not list it and the Context screen does not edit it as a dictionary (`DictionaryNotFound`); the team changes it in its repository. A symbolic link named `links.yaml` is not followed.

Observed: `TeamLinks.Links`, through `ScenarioWorkflows.Workflows[].Steps[].Inputs[].Origin` = `dictionary`.

## Propose the links deduced from traffic

Context: Contract governance. Trigger: Proposal and decision, through the open host service `Foundry.Application.Shared.ContractAudits`, when it previews workflows that chain a link deduced from the traffic.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ProposeContractLinks` | `Contract: text` (the uploaded contract), `Links: list of ProposedLinkView` (`Operation`, `Status`, `Name`, `TargetId`, `Parameters: list of (Name, Expression)`, `Calls: count`) |
| Then | Gateway | `IContractEditor` | one `LinkAddition` per link: under the `links` of the success response of the operation, the link named after its target's `operationId`, that `operationId`, its parameters and a description « Deduced by Foundry from 18 observed Location headers » |
| Outcome | Read Model | `ContractLinksProposal` | `Revised: text`, `Refused: list of ProposedLinkView` |

Rules (E3.7, E1.15):

- The minimal patch of [contract correction](../contract-correction/README.md#correct-an-audited-contract): new lines inserted after the last line of the response, with the indentation of its keys, its own `links:` key when it has none (6 lines for one link of one parameter), or after the last line of its `links` (5 lines), with their indentation; the links of one response under one `links:` key, however many; every other line byte for byte, comments, `$ref` and `x-*` included.
- A response whose `links` already hold that name, a place not written in block YAML (a JSON contract, a flow mapping), a response written as a `$ref` (its links would be a sibling of `$ref`, ignored, and the shared component is not patched), an operation or status the contract no longer holds, or a link whose target has no plain `operationId` is refused, the contract left as it is for that link.
- Nothing is written, nothing is recorded: the contract changes only when the person takes the patched file after previewing it.

Observed: `ContractLinksProposal.Revised` against the contract, line by line; `.Refused`.

## Preview the workflows

Context: Proposal and decision. Trigger: the person picks the contract and the feature files and clicks « Build from Gherkin » (Workflows screen, zone 1).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PreviewScenarioWorkflows` (`Foundry.Application.Proposal`) | `TeamSpaceId`, `Contract: ContractDocument`, `Features: list of FeatureDocument` |
| Then | Query | `ScenarioWorkflowsOf` | to Test design |
| Then | Gateway | `IDeliveryChecks` | per built workflow, `Candidate: DeliveryCandidate` (its file `arazzo/<workflowId>.arazzo.yaml`, the contract it is built from, a title naming the file) |
| Then | Query | `ProposeContractLinks` | to Contract governance, only when `ScenarioWorkflows.DeducedLinks` holds a link |
| Outcome | Read Model | `ScenarioWorkflowsPreview` | `Workflows: ScenarioWorkflows`, `Deliveries: list of (Scenario, File, Digest: SHA-256 of the document, Checks: DeliveryVerdict)`, `Links: ContractLinksPreview?` (`File: text` — the contract's file name —, `Links: list of DeducedLinkView`, `Refused: list of DeducedLinkView`, `AddedLines: count`, `RemovedLines: count`, `Diff: list of (Kind: added \| removed \| unchanged, Text)`, `Digest: text` — the SHA-256 of the patched contract —), none when no link deduced from traffic is chained |

Rules:

- The checks of E1.10 run as before any delivery. The new format check `arazzo-1.1` validates each Arazzo file (`*.arazzo.yaml`): against the Arazzo JSON schema published by the OpenAPI Initiative, its version pattern opened to 1.1 (Foundry writes none of what 1.1 adds), then each `stepId` and `workflowId` unique and each `$steps.<id>.outputs.<name>` naming an output of an earlier step of its workflow. The contract the workflow is built from is read by `openapi-valid`; the document's text by `no-secret`. The checks that read only APIExamples files have nothing to read. The APIExamples check no longer fails an Arazzo file as unrecognised: the `arazzo-1.1` check reads it.
- « Structure validated by Foundry » is the `arazzo-1.1` check passed.
- Nothing is kept: the download builds again from the same inputs.
- **Links proposed (E3.7).** When a built workflow chains a link deduced from the `Location` header, the preview proposes its addition to the contract: the patch of Contract governance, its line diff and the SHA-256 of the patched contract. A link from the contract or from the team's dictionary is never proposed: the contract or the team already says it. The workflow itself is built and downloaded whether or not the person takes the patch.

## Download a workflow

Context: Proposal and decision. Trigger: the person clicks « Download .arazzo.yaml » on the workflow shown in zone 3.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `DownloadScenarioWorkflow` (`Foundry.Application.Proposal`) | `TeamSpaceId`, `Contract`, `Features`, `Scenario: ScenarioReference` (text), `Previewed: text` (the `Digest` the person read) |
| Then | Query, Gateway | `ScenarioWorkflowsOf`, `IDeliveryChecks` | the same composition, then the checks |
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

## Download the contract with its links

Context: Proposal and decision. Trigger: the person clicks « Download the contract with its links » in the preview of zone 3.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `DownloadContractLinks` (`Foundry.Application.Proposal`) | `TeamSpaceId`, `Contract`, `Features`, `Previewed: text` (the `Links.Digest` the person read) |
| Then | Query | `ScenarioWorkflowsOf`, `ProposeContractLinks` | the same composition, then the same patch |
| Outcome | Read Model | `ContractLinksFile` | `Name: text` (the contract's file name, `order-api-1.3.yaml`), `Content: text` (the patched contract) |

Rules: the file is the patched contract the person previewed; when no link is proposed any more, or the patched contract's digest is not the one previewed (the traffic, the dictionary, the features or the contract changed), `ContractLinksOutdated`: the person previews again. Foundry writes the contract nowhere: the person commits the file she downloaded (the pull request of an uploaded contract is not offered).

Refusals (none writes anything):

| Refusal | When | HTTP |
| --- | --- | --- |
| `ContractLinksOutdated` | no link proposed, or not the patch previewed | 409, « preview it again » |

Observed: `ContractLinksFile.Content` equal to the patched contract whose digest was previewed; the refusal before any preview.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Compose the workflows of the scenarios | #50 AC-01 (a scenario of 4 steps covered by the contract gives a workflow of 4 steps), AC-02 (each step on an operation of the contract and an existing example), AC-03 (the identifier created is the one the next step consumes, through the contract's `links`; the success criterion taken over), AC-04 (a step without operation: no workflow, the step flagged); zones 2 and 3 of the Workflows mock-up |
| Preview the workflows | #50 AC-01 (its structure validated by Foundry: the `arazzo-1.1` check) |
| Download a workflow | #50 AC-01 (the document leaves only as previewed and checked) |
| Compose the workflows of the scenarios (links of three sources) | #49 AC-01 (a link deduced from the observed `Location` header, the next step consuming its identifier), AC-02 (a link declared in the team's dictionary used); zone 3 of the Workflows mock-up |
| Read the links the team declares | #49 AC-02 |
| Propose the links deduced from traffic | #49 AC-03 (the addition of `links` proposed, a minimal patch) |
| Preview the workflows (links proposed) | #49 AC-03 (proposed when the workflow is validated) |
| Download the contract with its links | #49 AC-03 (the contract changes only after its preview) |
