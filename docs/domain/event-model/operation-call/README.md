# Call of an operation from the command line

One command, `foundry call <api> <operation> [values] [--field value]`, calls an operation of any API of the catalogue on its mock, without a client, a binary per API or an address to give. The page « La CLI de vos API » of the portal gives the command ready to paste.

Contexts: Catalogue (a query of its own), entry points (`Foundry.Cli`, the page of the portal). PRD: P5.1, P5.2, FR-501, FR-502, FR-503, A4.2.

```mermaid
timeline
  title Call of an operation from the command line
  section Query
    CallOperation : an API, an operation by its operationId, the arguments typed : the answer of the mock, and what it is for the contract
  section Display
    Terminal : the answer on one line, which names the mock, or as a JSON document, and an exit code
    « La CLI de vos API » : the command of a reviewed example, to copy
```

## Call an operation on the mock of its API

Context: Catalogue. Trigger: a person, or their agent, runs `foundry call acme-payments refunds.create pay_31Fz9c --amount 2500 --currency EUR --reason CUSTOMER_REQUEST`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `CallOperation` | `ApiName`, `OperationId`, `CallArguments` (the values of the path in order, the named fields) |
| Reads | Gateway | `ICallableOperationsGateway`: the page of the operation, asked of the Foundry instance with the person's identity (`GET /api/portal/apis/{name}/operations/{operation}`) | `CallableApi` (owner, mock), `CallableOperation` (key, `CallableContract`: fields with their type and rules, `DeclaredStatuses`) |
| Asks | Gateway | `IMicrocksMocksGateway`: the mock of the API, the body written by `ICallBodies` | `MockCall`, `MockRequest`; no identity |
| Outcome | View model | `CalledOperationViewModel` | `CallOutcome` (`Success`, `DeclaredError`, `Undeclared`), the answer (status, media type, body), the code and the message of a declared error |

Rules:

- **The mock is the one target.** The address is the one the catalogue serves, and no value typed leads out of it: a segment that climbs the path is refused. The token of the person goes to the Foundry instance and never to the mock.
- **The operation has the name of the contract**, its `operationId`, the one `foundry client generate --ops` takes. An operation the contract in force does not name, or that has no `operationId`, is refused by one message that names it.
- **What the catalogue serves is what can be called.** Every API a team owns, whatever the teams of the person; an API without owner is refused until a team owns it; an API the person may not read is one that does not exist. Without the catalogue, the call is refused: nothing is kept on the machine. Without an operation, nothing is called and [the operations of the API are listed](../api-discovery/README.md).
- **The rules are the contract's.** Required fields, kinds, listed values and bounds come from the contract, and a refusal names the field and what the contract expects. The other rules (length, pattern) are left to the mock.
- **Where a field goes.** The path takes the values in order; the query, the headers and the body take named fields, a member of an object by its path (`--billing.city`), an array of plain values once per item, an array of objects as JSON. After `--`, every argument is the contract's, even one named as an option of Foundry. The body is sent as JSON; a body that is an array is not supported, nor a property whose name holds a dot, read as a path. A cookie or a header of the connection (`Host`…), required or given, is refused: no request carries it. `--version` after the operation is refused rather than answered: after an operation, `0` always says that the mock answered. `--json` before `--` is the option of Foundry, so a field of the contract named `json` goes after `--`.

## Tell what the answer is for the contract

Context: Catalogue, then the entry point. Trigger: the mock answered the call.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Decides | Value object | `DeclaredStatuses.OutcomeOf` | the statuses the contract writes, the status answered |
| Outcome | Display | `CallReport`, the one model of both forms | the line, or the document of `--json` |

Rules:

- **Declared is what the contract writes**: the code (`422`), its range (`4XX`), or `default`, which declares every status. An answer it does not declare is `Undeclared` whatever its status, a `2xx` too. The statuses come from the page of the operation, field `responses`, which the pass of the catalogue reads in the contract; while the instance does not know them, the call is refused and nothing is sent, as no answer could be told declared or not. That is the case of a catalogue kept before this field, until the next pass, of a contract the pass can no longer read, and of an older instance, until it is updated.
- **The code and the message are the answer's.** They are the members `code` and `message` of the body, a text or a number. A body without them leaves them absent; no other member stands for them.
- **The answer of the API is always there**: its status, then its fields, in both forms, whatever the outcome.
- **One line by default, safe to show.** `201 · refundId rf_7Hk2Qa · status ACCEPTED (mock)`: the members by their path, a list by its count. A declared error names its code and its message first: `422 AMOUNT_EXCEEDS_PAYMENT · le montant dépasse le reste à rembourser (mock)`. An answer the contract does not declare says so: `response the contract does not declare · 500 (mock)`. What would act on the terminal (escape sequence, line break, bidirectional mark) is shown by its code.
- **One document with `--json`**, alone on the output, in ASCII, nothing on the error output. A call that is not made is told there too, by `refusal`. Only a command line Foundry cannot read (no API, an option without its value) prints its usage on the error output, with exit code `1` and no document; an interruption (Ctrl+C) writes none either.
- **Exit codes of the command.** They are those of `foundry call` alone: the other commands keep `64` for a command line they do not accept.

| Exit code | `outcome` | When |
| --- | --- | --- |
| `0` | `success` | an answer under 400 the contract declares |
| `1` | `usage-error` | nothing was sent: an argument missing or refused, an unknown operation or API |
| `2` | `declared-error` | a `4xx` the contract declares |
| `3` | `declared-error` | a `5xx` the contract declares |
| `3` | `undeclared-response` | a status the contract does not declare |
| `3` | `unavailable` | the mock or the instance does not answer (network, delay, `5xx` of the instance), the instance knows no mock or no declared responses, or the call failed otherwise |

### The JSON document

Its schema is published in [`schemas/call-answer.v1.json`](../../../../schemas/call-answer.v1.json). Every key is there at each call, `null` when it has nothing to say. A key is never removed nor renamed without another `schemaVersion`; the same version may add keys, and values to `outcome`, `target` and `reason`.

| Key | Value |
| --- | --- |
| `schemaVersion` | `1` |
| `outcome` | one of the table above |
| `api`, `operation` | as typed |
| `target` | `mock` |
| `status` | the HTTP status the API answered; `null` without an answer |
| `error` | `code` and `message` of a declared error, each `null` when the body gives none; `null` for another outcome |
| `refusal` | `reason`, a code that does not depend on the language, and `message`, when there is no answer; `null` otherwise |
| `mediaType` | the media type of the answer |
| `body` | the body as the JSON the API wrote; `null` when it is empty, is not JSON, is nested over 63 levels, or is itself `null` |
| `text` | the body as text when it is not JSON or is nested over 63 levels; `null` otherwise |

```json
{"schemaVersion":1,"outcome":"declared-error","api":"acme-payments","operation":"refunds.create","target":"mock","status":422,"error":{"code":"AMOUNT_EXCEEDS_PAYMENT","message":"le montant d\u00E9passe le reste \u00E0 rembourser"},"refusal":null,"mediaType":"application/json","body":{"code":"AMOUNT_EXCEEDS_PAYMENT","message":"le montant d\u00E9passe le reste \u00E0 rembourser"},"text":null}
```

## Show the command on the portal

Context: entry point. Trigger: a person opens « La CLI de vos API » from « Pour les agents », or by `#cli`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ReadCatalogue`, `ReadApiPage`, `ReadApiOperation` | the REST APIs a team owns, their named operations, the reviewed examples of the one chosen |
| Outcome | Display | the terminal, « Ce que la CLI apporte », « Lire la réponse », « Codes de sortie », « D'où vient cette CLI » (its count: [discovery](../api-discovery/README.md)) | the command, « Copier la commande », the answer of the example |

Rules:

- **The command comes from a reviewed example**, nominal, of the operation chosen, its fields in the order of the contract and quoted for a shell, and only when it carries the whole request of the example (no null, no empty list, no cookie); without one, the page says so and offers nothing to copy.
- **Only what exists is shown.** The schema, another target than the mock and the writes the mock-up also draws are not announced.
- **Both forms and each exit code are described**: the line by default, `--json`, and the value of each case.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Call an operation on the mock of its API | #585 AC-01 (a refund on the mock, without a target given), AC-02 (the same command for another API), AC-03 (an unknown operation refused) |
| Tell what the answer is for the contract | #587 AC-01 (the answer as a line), AC-02 (`--json`), AC-03 (a declared error), AC-04 (an undeclared answer) |
| Show the command on the portal | #585 AC-04 (the command copied from the page), #587 AC-05 (both forms and the exit codes) |
