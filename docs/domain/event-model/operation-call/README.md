# Call of an operation from the command line

One command, `foundry call <api> <operation> [values] [--field value]`, calls an operation of any API of the catalogue on its mock, without a client, a binary per API or an address to give. The page « La CLI de vos API » of the portal gives the command ready to paste.

Contexts: Catalogue (a query of its own), entry points (`Foundry.Cli`, the page of the portal). PRD: P5.1, P5.2, FR-501, FR-502, A4.2.

```mermaid
timeline
  title Call of an operation from the command line
  section Query
    CallOperation : an API, an operation by its operationId, the arguments typed : the answer of the mock
  section Display
    Terminal : the answer on one line, which names the mock, and an exit code
    « La CLI de vos API » : the command of a reviewed example, to copy
```

## Call an operation on the mock of its API

Context: Catalogue. Trigger: a person, or their agent, runs `foundry call acme-payments refunds.create pay_31Fz9c --amount 2500 --currency EUR --reason CUSTOMER_REQUEST`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `CallOperation` | `ApiName`, `OperationId`, `CallArguments` (the values of the path in order, the named fields) |
| Reads | Gateway | `ICallableOperationsGateway`: the page of the operation, asked of the Foundry instance with the person's identity (`GET /api/portal/apis/{name}/operations/{operation}`) | `CallableApi` (owner, mock), `CallableOperation` (key, fields with their type and rules) |
| Asks | Gateway | `IMicrocksMocksGateway`: the mock of the API, the body written by `ICallBodies` | `MockCall`, `MockRequest`; no identity |
| Outcome | View model | `MockAnswerViewModel` | status, media type, body |

Rules:

- **The mock is the one target.** The address is the one the catalogue serves, and no value typed leads out of it: a segment that climbs the path is refused. The token of the person goes to the Foundry instance and never to the mock.
- **The operation has the name of the contract**, its `operationId`, the one `foundry client generate --ops` takes. An operation the contract in force does not name, or that has no `operationId`, is refused by one message that names it.
- **What the catalogue serves is what can be called.** Every API a team owns, whatever the teams of the person; an API without owner is refused until a team owns it; an API the person may not read is one that does not exist. Without the catalogue, the call is refused: nothing is kept on the machine.
- **The rules are the contract's.** Required fields, kinds, listed values and bounds come from the contract, and a refusal names the field and what the contract expects. The other rules (length, pattern) are left to the mock.
- **Where a field goes.** The path takes the values in order; the query, the headers and the body take named fields, a member of an object by its path (`--billing.city`), an array of plain values once per item, an array of objects as JSON. After `--`, every argument is the contract's, even one named as an option of Foundry. The body is sent as JSON; a body that is an array is not supported, nor a property whose name holds a dot, read as a path. A cookie or a header of the connection (`Host`…), required or given, is refused: no request carries it. `--version` after the operation is refused rather than answered: `0` always says that the mock answered.
- **One line, safe to show.** `201 refundId rf_7Hk2Qa · status ACCEPTED (mock)`: the members by their path, a list by its count. What would act on the terminal (escape sequence, line break, bidirectional mark) is shown by its code.
- **Exit codes of the command.** `0` the mock answered; `1` nothing was sent; `2` the mock refused the request (4xx); `3` the mock or the instance is not available (5xx, network, delay). They are those of `foundry call` alone: the other commands keep `64` for a command line they do not accept.

## Show the command on the portal

Context: entry point. Trigger: a person opens « La CLI de vos API » from « Pour les agents », or by `#cli`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ReadCatalogue`, `ReadApiPage`, `ReadApiOperation` | the REST APIs a team owns, their named operations, the reviewed examples of the one chosen |
| Outcome | Display | the terminal, « Ce que la CLI apporte », « D'où vient cette CLI » | the command, « Copier la commande », the answer of the example |

Rules:

- **The command comes from a reviewed example**, nominal, of the operation chosen, its fields in the order of the contract and quoted for a shell, and only when it carries the whole request of the example (no null, no empty list, no cookie); without one, the page says so and offers nothing to copy.
- **Only what exists is shown.** The JSON output, another target than the mock and the writes the mock-up also draws are not announced.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Call an operation on the mock of its API | #585 AC-01 (a refund on the mock, without a target given), AC-02 (the same command for another API), AC-03 (an unknown operation refused) |
| Show the command on the portal | #585 AC-04 (the command copied from the page) |
