# Value resolution

Every value of an example is resolved in the order of PRD §9 and traced to its origin; the same seed gives the same values.

Contexts: [Team context](../teamcontext.md), [Test design](../design.md), [Proposal and decision](../proposal.md). Tactical design: [design.md](../../../architecture/design.md) § Domain services (`ValueResolution`), [teamcontext.md](../../../architecture/teamcontext.md) § Published contract. PRD: E1.7, E1.8, E1.16, §9, §11 Reproductibilité.

```mermaid
timeline
  title Value resolution
  section Command
    RetrieveGenerationSettings : Query from Test design, raises no event
    GenerateExamples : resolves each value through the chain of §9 and submits the examples
  section Event
    ProposalSubmitted : raised by Proposal (Proposal and decision)
  section Read Model
    GenerationSettings : seed, examples mode, language of a generation
    ProposalReview : each item's values with their origin, and its notes
```

## Give a generation its settings

Context: Team context. Trigger: Test design, through the open host service `Foundry.Application.Shared.TeamContext`, before it designs examples.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveGenerationSettings` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `GenerationSettings` | `Seed: Seed`, `Examples: ExamplesMode`, `Language: one of fr \| en`; `Dictionaries` added by [team dictionaries](../team-dictionaries/README.md#give-a-generation-the-teams-dictionaries) |

`Examples` is the key `examples` of `.foundry/config.yaml`, `complete` when absent.

Refusals (neither changes state or raises an event):

- `SeedMissing`, as in [Give a generation its seed](../team-space/README.md#give-a-generation-its-seed).
- `ExamplesModeNotSupported` (`Value: text`): `examples` is neither `required-only` nor `complete`.

Observed: `GenerationSettings.Seed` (the values drawn from seed 4211), `GenerationSettings.Examples`.

## Generate examples whose values are traced

Context: Test design. Same trigger and fields as every `GenerateExamples` ([nominal](../nominal-examples/README.md), [declared errors](../declared-errors/README.md), [boundary values and partitions](../boundary-values-and-partitions/README.md), [LLM simulation](../llm-simulation/README.md)). `GenerateExamples` asks Team context for the generation settings, builds the `ValueResolution` of the team space (rank 1 contract, rank 5 `generators.format` v1 from the `Seed`, the `ExamplesMode`, the `ValueLanguage`) and designs the examples with it. Each example carries its `ValueTraces`, submitted with its `ReviewItemDraft`. Error, boundary and partition examples carry their values the same way; the value a technique sets on the field it varies is traced to that technique, `Origin` = `technique boundary.values v1`, in place of the value the field resolved.

Rules that keep the values of one example, and the examples of one operation, together:

- A response field reuses the value its request gave the field of the same name, with that value's origin, before any rank of §9, when its own schema accepts that value (type, enumeration, range, known format, pattern, length); otherwise the chain of §9 resolves it: `response.body.<path>` takes `request.body.<path>`, else, for a property of the response body itself, the request parameter of that name. `GET /pastry/{name}` asked with `name` = `Millefeuille` answers `name: Millefeuille`; `PATCH /pastry/{name}` sending `name: Paris-Brest` answers `Paris-Brest`; a boundary value `price` = 0.01 is answered 0.01.
- Each example of an operation takes its own path parameters, the key Microcks dispatches on (URI_PARTS): within one generation, a path parameter takes the first value no earlier example of its operation took, first the resolved one, then the other values of the team dictionaries that target it, in the order their draws give (`IDrawSource`), then, for a parameter whose schema enumerates its values, the next value the contract enumerates, `Origin` = `contract`; otherwise a numbered one, `Origin` = `dispatch key`: `Millefeuille-2` after the resolved text, a number from the parameter's minimum (else 1). Where the schema accepts no such number (a declared pattern, a UUID), the example keeps the value of the others when something else of its request tells it apart (a body field, a query parameter), so it answers whatever that identifier; when nothing else does, `generators.format v1` draws again from the same seed, at most 200 times: `CL-91` after `CL-40365` for `^CL-[0-9]{1,6}$`. A value the team gives is never replaced by a numbered or drawn one: a scenario's row keeps its identifier, a dictionary (or the promoted memory) gives way to its other values only; when nothing else tells the example apart from an earlier one, the value is kept and noted `SharedIdentifier`, since the mock serves only one of the two. Only a value the parameter's schema accepts is taken besides the resolved one (no `uuid-2`, no `A-2` outside `enum [A]`, no 3 above a maximum of 2); with none left, the parameter keeps its resolved value and that example shares its key. The value a technique sets on a path parameter (`boundary.values id 1`) is the case itself: it is taken as it is, so no later example takes it. A required path parameter no rank resolves is numbered after itself (`name-1`). A parameter of another type (a boolean) keeps its value. The values the contract's own named `examples` give a path parameter are taken before the first example: Microcks already serves each of them, so no generated example takes one (`GET /pastry/{name}` whose examples take `Eclair Cafe` and `Millefeuille` gets `Eclair Cafe-2`); a query parameter's named examples are not dispatch keys and reserve nothing. The same seed gives the same keys.
- A required property no rank of §9 resolves is never left out in silence. After the whole chain (a dictionary, the memory or the AI still win), it takes what its contract alone gives, `Origin` = `generators.required v1`: a boolean one of its two values, drawn from the seed; the `code` of a response whose status has a standard reason, that reason in upper snake case (`404` gives `NOT_FOUND`, `409` `CONFLICT`), both noted `DeducedValueToReview` (« valeur déduite du contrat, à relire ») so that nobody running after Foundry, a person or an AI agent, takes them for final values and leaves them unreviewed; an identifier (`id`, `claimId`, `claim_id`, `claim-id`) numbered after its name like a path parameter, `claimId-1`, noted `GenericPlaceholder` so that a person replaces it. Each is taken only when the property's schema accepts it. Anything else stays out and is noted `RequiredValueToComplete`: Foundry invents no business value. So is a required name the object does not declare under its properties (unless the contract's example gives it a value, kept as declared), and each element of a required array that no rank resolves (the array is written empty). An optional property no rank resolves stays out, unnoted, as before. `generators.required` v1 is listed among the algorithms Foundry brings, always on ([algorithm catalogue](../algorithm-catalogue/README.md)).
- An example whose response declares its content in several media types (`application/json` beside `text/xml`) asks for the one it answers by an `Accept` request header, so that Microcks serves that one; an example of a response in one media type sends no header.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `ProposalReview` | `Items[].Values: list of (Path: text, Value: text, Origin: text)`, `Items[].Notes: list of (Path: text, Reason: one of NoRequiredField, RequiredValueToComplete, DeducedValueToReview, GenericPlaceholder, SharedIdentifier)`; the rest as in [Read a proposal for review](../proposal-review/README.md#read-a-proposal-for-review) |

Refusals: those of [Generate nominal examples](../nominal-examples/README.md#generate-nominal-examples), plus `ExamplesModeNotSupported` from Team context; no proposal is submitted.

Observed in `ProposalReview.Items[].Values`:

- a field the contract declares: its value and `Origin` = `contract`;
- a generated field: `Origin` = `generators.format v1`, an `example.com` email, an IBAN with a valid key;
- the field a technique varies: `Origin` = `technique boundary.values v1` (or `equivalence.partitions v1`);
- a response field named like a request field: the request's value and origin;
- a path parameter no other example of its operation has: `Origin` = `contract` when it is another value the contract enumerates, `dispatch key` when numbered, `generators.format v1` when drawn again;
- a required property only its contract resolves: `Origin` = `generators.required v1` (`true` or `false`, `NOT_FOUND`, `claimId-1`);
- only the required fields in required-only mode, every field in complete mode;
- the same generated values for the same seed.

Observed in `ProposalReview.Items[].Notes`: `NoRequiredField` for an object that requires nothing; `RequiredValueToComplete` for a required property or header left out; `SharedIdentifier` for an identifier the team gives that another example already takes, nothing else telling them apart; `DeducedValueToReview` for a required boolean or error code only the contract gives; `GenericPlaceholder` for a numbered identifier.

Later ranks plug into the same chain: rank 2 [Gherkin scenarios](../gherkin-scenarios/README.md), rank 3 [team dictionaries](../team-dictionaries/README.md), rank 4 [team memory](../team-memory/README.md), rank 6 [AI gap filling](../ai-gap-filling/README.md).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Give a generation its settings | #16 AC-03, AC-04 (E1.7, E1.16) |
| Generate examples whose values are traced | #16 AC-01 (contract value), AC-02 (generators), AC-03 (mode, example 3 for `NoRequiredField`), AC-04 (same seed) (E1.8, E1.16, §11 Reproductibilité); #9 review fixes: value set by the technique, response reusing the request's value, one dispatch key per example (E1.2, E1.8, E1.12, PRD §5) |
| Generate examples whose values are traced | #615 AC-01 (`RequiredValueToComplete`), AC-03 (`Accept`), AC-05 (booleans, `DeducedValueToReview`), AC-06 (`claimId-1`, `GenericPlaceholder`), AC-07 (code of a status, `DeducedValueToReview`), AC-08 (named examples of a path parameter reserved) (E1.8, E1.12, PRD §5, §9) |
