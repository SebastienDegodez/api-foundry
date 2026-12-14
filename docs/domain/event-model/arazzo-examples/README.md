# Examples of an existing Arazzo

A team reuses the Arazzo workflows it already wrote: each step of an existing Arazzo document receives an example of its operation, coherent with the examples of the steps before it (E3.8). The identifier a step creates is the one the next steps read (E3.4): the value an earlier step's example answers where its `outputs` point is the value of the parameter that consumes it. A step an example the contract already holds covers is given that example, never a copy; only the steps no example covers get a new one, proposed for review like any generation (E1.5). A step whose operation the contract does not hold is flagged; nothing is invented for it. The Arazzo document is only read: Foundry neither fetches what it references nor writes it back.

Contexts: [Test design](../design.md) (the reading of the document, the choice or design of each step's example), [Proposal and decision](../proposal.md) (unchanged: the new examples go through `SubmitProposal`, the review, the checks and the delivery). Entry point: `Foundry.Api` (Workflows screen, zones 1, 2 and 3; `POST /api/workflows/arazzo-examples`). Tactical design: [design.md](../../../architecture/design.md) § Examples of an existing Arazzo. PRD: E3.8, E3.2, E3.3, E3.4, E1.5, §9, §11 Données, §14 H8, §19 (Workflows Arazzo, zones 1 to 3).

```mermaid
timeline
  title Examples of an existing Arazzo
  section Command
    GenerateArazzoExamples : Test design, an example for each step of the Arazzo, reused or designed, the identifiers propagated
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision) when at least one example is new
  section Read Model
    ArazzoExamples : each workflow, each step with its operation, its example reused or new, the values it takes from earlier steps, or its flag
    ProposalReview : one item per new example, technique arazzo
```

## Complete the examples of an Arazzo

Context: Test design. Trigger: Claire picks the contract and an existing Arazzo document and clicks « Complete the examples » (Workflows screen, zone 1). Before reading the document, Test design checks that the team may change the API of the contract (API ownership) and asks Team context for the [generation settings](../value-resolution/README.md#give-a-generation-its-settings).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateArazzoExamples` (`Foundry.Application.Design`) | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument`, `Arazzo: ArazzoDocument` (`Name: text` — `place-and-pay-an-order.arazzo.yaml` —, `Content: text`) |
| Reads | Gateway | `IArazzoReaderGateway` | the workflows the document writes, each step with its `stepId`, its `operationId` or `operationPath`, its parameters (name and value as written), its `outputs` (name and runtime expression) and its `successCriteria` conditions, after the `arazzo-1.1` check |
| Reads | Gateway | `IWorkflowContractsGateway`, `IContractReaderGateway` | what the contract offers a workflow (operations, `operationId`, named examples and their scalar values, enumerated fields), and the operations an example is designed from |
| Then | Domain service | `ArazzoExampleDesigner` | per step, a `GivenExample` (reused or designed) or a `FlaggedStep`; the designed examples |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId`, `TeamSpaceId`, only when at least one example is designed: the APIExamples file of the new examples, one review item per example |
| Outcome | Read Model | `ArazzoExamples`, read through the query `ReadArazzoExamples` (`ReadArazzoExamplesQuery`) after the command: a preview, it changes nothing; the command answers nothing | `File: text` (the Arazzo document's name), `Submitted: yes/no` (the endpoint's answer: the proposal the command wrote, looked up under its `ProposalId`, `201`; none, `200`), `Workflows: list of ArazzoWorkflowView` (`WorkflowId: text`, `Steps: list of ArazzoStepView` (`Position`, `StepId`, `Operation: OperationKey` — `GET /orders/{orderId}` —, `Example: text` — `commande-payee` —, `Reuse: one of reused \| designed`, `Values: list of (Parameter, Expression, Value)` — `orderId`, `$steps.createOrder.outputs.orderId`, `ORD-104233` —, `Flag: one of NoOperation \| NoSuccessResponse \| CriterionOutsideContract \| NoExample \| NoCoherentExample \| TooManySteps`, `Detail: text`)), `UnreadWorkflows: count` |

Rules (E3.8, E3.2, E3.4):

- **Each step on an operation of the contract.** A step names its operation by `operationId` (`createOrder`, or `$sourceDescriptions.<name>.createOrder`: the last part is read) or by `operationPath` (`{$sourceDescriptions.order-api.url}#/paths/~1orders~1{orderId}/get`: the JSON pointer after `#`, `~1` and `~0` read as `/` and `~`). The contract stands for the document's only source description; among several, for the one whose qualified steps (`$sourceDescriptions.orders.createOrder`, or an `operationPath` on `{$sourceDescriptions.orders.url}`) it resolves most, ties going to the one whose `url` names the contract's file, then to the first declared. Nothing else is read. An operation the contract does not hold, a step on another source description, a step that calls a workflow (`workflowId`), an `operationPath` without `#/paths/` or a step that names no operation is flagged `NoOperation` (detail: the `operationId` as written, when it is a plain name of at most 64 characters, prefixed by its source description when that is not the contract's: `payments.createOrder`). An operation with no `2xx` response is flagged `NoSuccessResponse`.
- **Identifiers propagated.** A parameter whose value is `$steps.<stepId>.outputs.<name>` takes the value the example of that earlier step answers at its output: the output's expression `$response.body#<pointer>` read in that example's success body (`$response.body#/id` of `commande-creee` is `ORD-104233`). An earlier step that is flagged, an output it does not declare, an expression of another form (`$response.header.…`, `$inputs.…`) or a pointer the example does not hold propagates nothing: the parameter is resolved as in any generation. A path or query parameter the step writes as a plain value (`orderId: ORD-7`, a number or a boolean read as its text) is taken as written, like a propagated value. When the operation's path ends with an identifier (`{orderId}`, `{order_id}`, `{order-id}`; not `{paid}`), the top-level `id` of the new example's body takes that identifier's value, propagated or drawn: the resource answered is the one the request names.
- **Success criteria.** A condition `$response.body#/<field> == '<value>'` on a top-level field asks the example to answer that value (a number however JSON writes it: `42.50` is `42.5`, `1e3` is `1000`; a text no JSON number writes, `007`, `+7`, is compared as written, so a code is never read as a number); when the contract enumerates the field and the value is not one of its values, the step is flagged `CriterionOutsideContract` (detail: the field). A value the field's schema does not accept (`$response.body#/amount == 'abc'` on a number) is never written: the step is flagged `CriterionOutsideContract` (detail: the field); a propagated or literal value a typed parameter does not accept is not written either, and the step is flagged `NoCoherentExample`. The example answers the first success response the contract declares: a condition `$statusCode == <code>` that asks another code flags the step `CriterionOutsideContract` (detail: `$statusCode`). Any other condition asks nothing.
- **An accepted example is reused, never duplicated.** The step takes the first named example of its operation, in contract order, whose parameters hold every propagated value and whose success body holds every criterion: `Reuse` = `reused`, nothing new is designed. A name Foundry may not write (over 64 characters, shaped like a secret, reading as a value) is never reused. An example designed earlier in the same request that agrees is taken again in the same way (`designed`): the same operation, the same identifiers and criteria give one example.
- **Otherwise a new example.** The nominal example of the operation with each propagated value and each criterion set on the field of the same name, at the rank of a technique (origin `arazzo <expression>`, `arazzo <condition>`), the other values resolved as in any generation (§9, the team's seed and dictionaries), technique `arazzo`, named `arazzo <workflowId> <stepId>` (`-2` when the operation already holds that name). `Reuse` = `designed`.
- **Coherent or flagged.** An example that would not answer the propagated values and the criteria is never given: when a named example of the operation already holds the propagated values but answers other criteria (even when a new example could be designed, a value passed in the query string: Foundry does not invent one beside the accepted example), or when the designed example does not hold the values, the step is flagged `NoCoherentExample` (detail: the operation). Before any design, the path values of the named examples are taken: a new example with no identifier required draws another (`ORD-0-2`), or the next value the contract enumerates for a parameter whose enumeration holds one no example took; when the parameter's pattern, enumeration or format admits no other value, a design that would take the path values of a named example or of one designed earlier is flagged `NoCoherentExample` (Microcks dispatches on the path, PRD §5). A path value is held as text: `007` is not `7`. A design takes its path values only once it is given: a flagged one leaves them to the steps after it. An operation the contract reader cannot design an example from is flagged `NoExample`.
- **One flagged step does not stop the others.** The steps after it are completed; a parameter that consumes one of its outputs propagates nothing.
- **The proposal.** The designed examples, valid ones only, are the APIExamples file `examples/<api>-<version>.examples.yaml` of a proposal, one review item each, technique `arazzo` (shown « Arazzo workflow »), the contract attached for the checks of E1.10. No example designed: no proposal is submitted (`Submitted` no). The reused examples are not in it: they are the contract's.

Hostile input (§11 Données: an Arazzo document is untrusted; one bad document never fails the service):

- The document is at most 1 MiB of UTF-8 text, YAML or JSON, a mapping, at most 32 levels deep (an alias is never expanded: it reads as the name of its anchor); it passes the `arazzo-1.1` check (the Arazzo JSON schema, each `workflowId` and `stepId` unique, each `$steps.<id>.outputs.<name>` naming an output of an earlier step) before any step is read. Otherwise it is refused, never a 500.
- Nothing it references is fetched: the `url` of its `sourceDescriptions` is not read, a `$ref` or a `reference` to its `components` is not followed (a parameter given by `reference` is not read).
- At most 20 workflows are read (the others counted in `UnreadWorkflows`), 20 steps a workflow (step 21 flagged `TooManySteps`), 20 parameters, outputs and criteria a step; every source description is read, its name and `url` as written; a parameter value or an expression of more than 300 characters, a criterion value of more than 100 is not read.
- The contract is read as in [scenario workflows](../scenario-workflows/README.md#compose-the-workflows-of-the-scenarios), through `LocalOpenApi`: an external `$ref` of the contract is never fetched either.

Refusals (none submits a proposal):

| Refusal | When | HTTP |
| --- | --- | --- |
| `ArazzoFileMissing` | the request carries no Arazzo document | 400 |
| `ArazzoNotReadable` | the document is larger than 1 MiB, not UTF-8, not YAML or JSON, not a mapping, deeper than 32 levels, or fails the `arazzo-1.1` check (its first findings named) | 422 |
| `ContractNotSupported` | the contract is not OpenAPI 3.x | 422 |
| `ApiOwnedByAnotherTeam` | Microcks holds the contract's API for another team | 403 |
| `SeedMissing` | the team space has no seed | as in any generation |

Observed: `ArazzoExamples.Workflows[].Steps[].Example`, `.Reuse`, `.Values` (the identifier propagated from step to step), `.Flag` and `.Detail`; `ProposalReview.Items` (technique `arazzo`, one per designed example); the APIExamples file (the propagated identifier in each new example's parameters); the Workflows screen, zone 3, each step with « example: … », the chip « Reused » or « New », « orderId = ORD-104233 from createOrder ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Complete the examples of an Arazzo | #52 AC-01 (an Arazzo of 4 steps: one example per step, ORD-104233 propagated from the creation to the reads), AC-02 (a step on `cancelOrder`, absent from Order API 1.3: flagged), AC-03 (a step an accepted example covers: that example reused, not duplicated); zones 1 to 3 of the Workflows mock-up |
