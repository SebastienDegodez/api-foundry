# Call of an operation from the command line

One command, `foundry call <api> <operation> [values] [--field value]`, calls an operation of any API of the catalogue on its mock, or with `--target recette` on the recette its owner team declared, without a client, a binary per API or an address to give. With `--schema`, the same command describes the operation as JSON instead of calling it. The page « La CLI de vos API » of the portal gives both commands ready to paste.

Contexts: Catalogue (queries of its own), entry points (`Foundry.Cli`, the page of the portal). PRD: P5.1, P5.2, P5.3, FR-501, FR-502, FR-503, FR-506, NFR-04, A4.2.

```mermaid
timeline
  title Call of an operation from the command line
  section Query
    CallOperation : an API, an operation by its operationId, the arguments typed : the answer of the mock, and what it is for the contract
    CallRecetteOperation : the same, sent to the declared recette with the secret of the person, a write only when the person allows it
    DescribeOperation : an API and an operation : what it takes, what it gives, its errors, and whether it writes
  section Display
    Terminal : the answer on one line, which names the mock or the recette, or as a JSON document, and an exit code
    « La CLI de vos API » : the command of a reviewed example and the one that describes the operation, to copy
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

- **The mock by default.** The address is the one the catalogue serves, and no value typed leads out of it: a segment that climbs the path is refused. The token of the person goes to the Foundry instance and never to the mock.
- **The operation has the name of the contract**, its `operationId`, the one `foundry client generate --ops` takes. An operation the contract in force does not name, or that has no `operationId`, is refused by one message that names it.
- **What the catalogue serves is what can be called.** Every API a team owns, whatever the teams of the person; an API without owner is refused until a team owns it; an API the person may not read is one that does not exist. Without the catalogue, the call is refused: nothing is kept on the machine. Without an operation, nothing is called and [the operations of the API are listed](../api-discovery/README.md).
- **The rules are the contract's.** Required fields, kinds, listed values and bounds come from the contract, and a refusal names the field and what the contract expects. The other rules (length, pattern) are left to the mock.
- **Where a field goes.** The path takes the values in order; the query, the headers and the body take named fields, a member of an object by its path (`--billing.city`), an array of plain values once per item, an array of objects as JSON. After `--`, every argument is the contract's, even one named as an option of Foundry. The body is sent as JSON; a body that is an array is not supported, nor a property whose name holds a dot, read as a path. A cookie or a header of the connection (`Host`…), required or given, is refused: no request carries it. `--version` after the operation is refused rather than answered: after an operation, `0` always says that the mock answered, or with `--schema` that the operation is described. `--json` before `--` is the option of Foundry, so a field of the contract named `json` goes after `--`, as do those named `target`, `allow-write` and `schema`.
- **Writing is free on the mock**, with or without `--allow-write`, which changes nothing there.

## Call an operation on the recette of its API

Context: Catalogue. Trigger: `foundry call acme-payments payments.get pay_31Fz9c --target recette`, the secret of the person in `FOUNDRY_RECETTE_SECRET_ACME_PAYMENTS`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `CallRecetteOperation` | `Call` (as on the mock), `Secret: OfferedSecret` (what the person gave, none or any text, which becomes a `RecetteSecret` once the call needs it), `AllowWrite` (`--allow-write`) |
| Reads | Gateway | `ICallableOperationsGateway` | as on the mock, and `DeclaredAccesses`: how the contract asks for a secret, field `security` of the page of the operation |
| Reads | Gateway | `IDeclaredRecettesGateway` | the [recette address](../recette-addresses/README.md) of the API, asked of the Foundry instance |
| Reads | Gateway | `IDiscoverableApisGateway` | the names of the APIs the person sees, to refuse a variable two of them share (`RecetteSecretVariable`) |
| Asks | Gateway | `IRecettesGateway` | `RecetteCall`, the request with the secret in the header the contract asks for |
| Outcome | View model | `CalledOperationViewModel` | as on the mock, with `Notices`: `AccessRefused`, `MediaTypeWithheld`, `ValuesWithheld`, `AnswerWithheld`, `AnswerUnchecked` |

Rules:

- **Two targets, by name.** `--target` takes `mock` or `recette`, exactly; any other value, an address or `production`, is refused before anything is asked, and is not repeated.
- **Writing is off unless `--allow-write` is given.** An operation the contract declares in another method than `GET` or `HEAD` writes, a search declared in `POST` included: the method alone decides. Without the option it is refused (`WriteOnRecetteRefused`, exit code `1`), nothing sent, and the message names the option. An empty value (`--allow-write=`, a variable of a script left unset) is refused as a command line Foundry cannot read, `--allow-write=false` is the option left out. No question is asked, and no environment variable stands for it. On a reading it changes nothing.
- **What is refused first.** The target; then, once the instance has given the operation, an unknown operation or API, an API without owner, the missing `--allow-write`, the secret, the access, the address, a shared variable, the arguments. So nobody sets a secret to learn that the option is missing.
- **A write is sent once.** Nothing sends it again, whatever the recette answers or not and however the connection ends, and a redirection, `307` and `308` included, is not followed. A write without a body says so (`Content-Length: 0`). A reading may be sent again when the connection closes before any answer.
- **A write without a whole answer may have been done.** Too slow, cut or too long an answer is told as such, `RecetteWriteUnconfirmed`, with the advice to look on the recette before sending it again; a connection refused, or one this machine does not trust, is told as for a reading (`RecetteUnreachable`): nothing was sent. A delay is always told as a write perhaps done, even when it went by before the connection was made. So is a command interrupted (Ctrl+C, SIGTERM) once the sending of the write has begun, on the error output or in the document, with exit code `130`; interrupted at another time, it prints nothing.
- **A secret per API, from the environment.** The variable is `FOUNDRY_RECETTE_SECRET_` then the name of the API in upper case, any character but a letter or a digit of ASCII as `_`. Missing, under 8 characters or with a character a header cannot carry, the call is refused before anything is sent to the recette, and the message names the variable. No option takes it: a command line stays in the history of the shell.
- **Two APIs never share a secret.** Names that differ only by a capital, an accent or a punctuation mark (`acme-payments`, `acme.payments`) lead to one variable. When the catalogue the person sees holds such another API, the call is refused before anything is sent and names them (`RecetteSecretShared`), for each of them, until one changes its name. A private API the person does not see cannot be named, nor told.
- **The instance says where the secret goes**, so it is asked over `https`, or on this machine: over plain `http` elsewhere, the call is refused, token or not.
- **Sent as the contract asks.** `Authorization: Bearer` for `http` `bearer`, `oauth2` and `openIdConnect`; the named header for an API key in a header. The first alternative of the contract that asks for one of them alone is taken. No declared access, or only others (basic, a key in the query or a cookie, two at once), is refused before anything is sent. So is a key in a header HTTP itself gives a meaning to (`User-Agent`, `Proxy-…`, `Content-…`, `Last-Modified`): such a header may be read by a proxy, outside the TLS exchange, or dropped. A test holds the list against the headers .NET knows.
- **To the declared address and nowhere else.** `https` only, its certificate checked; a redirection is not followed, it is the answer. The secret of the variable is put in no address, message, exception, document nor request to the Foundry instance; a proxy sees the name of the host only. The token of the person never goes to the recette.
- **What repeats the secret in an answer is not shown.** A part of the secret is 4 characters in a row of it. In a body in JSON, `***` stands for each value and each name that holds one, once its escapes are read, and the rest is shown; a second name in the same object is `*** 2`, so that no member is lost. A body that is not JSON and holds one is withheld whole. So is a body that is not JSON, or not wholly decodable, and holds a backslash: what cannot be read is never taken for what does not repeat the secret. `***` stands for the media type apart, without withholding the body.
- **The output says so**, on the line and in `notices`: which `***` are marks and not data, and that the match may be by chance.
- **The last look is at the text about to be printed**, line or document: when it repeats the secret more often than the same text without the answer, by an escape, a path, a count or its punctuation, the whole answer is withheld and the status alone is told.
- **Limits.** The words the command itself writes (`recette`, `status`, the keys of the document, its messages) and what the person types are not taken from the answer: they are shown even when the secret holds them. So a refusal that names a field the contract does not know, or a value too many, repeats it as typed, even when it is the secret. A secret sent back transformed (base64, another case, percent-encoded, escaped twice) is not recognised.

## Tell what the answer is for the contract

Context: Catalogue, then the entry point. Trigger: the mock or the recette answered the call.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Decides | Value object | `DeclaredStatuses.OutcomeOf` | the statuses the contract writes, the status answered |
| Outcome | Display | `CallReport`, the one model of both forms | the line, or the document of `--json` |

Rules:

- **Declared is what the contract writes**: the code (`422`), its range (`4XX`), or `default`, which declares every status. An answer it does not declare is `Undeclared` whatever its status, a `2xx` too. The statuses come from the page of the operation, field `responses`, which the pass of the catalogue reads in the contract; while the instance does not know them, the call is refused and nothing is sent, as no answer could be told declared or not. That is the case of a catalogue kept before this field, until the next pass, of a contract the pass can no longer read, and of an older instance, until it is updated.
- **The code and the message are the answer's.** They are the members `code` and `message` of the body, a text or a number. A body without them leaves them absent; no other member stands for them.
- **The answer of the API is always there**: its status, then its fields, in both forms, whatever the outcome.
- **One line by default, safe to show.** `201 · refundId rf_7Hk2Qa · status ACCEPTED (mock)`: the members by their path, a list by its count. A declared error names its code and its message first: `422 AMOUNT_EXCEEDS_PAYMENT · le montant dépasse le reste à rembourser (mock)`. An answer the contract does not declare says so: `response the contract does not declare · 500 (mock)`. What would act on the terminal (escape sequence, line break, bidirectional mark) is shown by its code.
- **One document with `--json`**, alone on the output, in ASCII, nothing on the error output. A call that is not made is told there too, by `refusal`. Only a command line Foundry cannot read (no API, an option without its value) prints its usage on the error output, with exit code `1` and no document; an interruption (Ctrl+C, SIGTERM) writes none either, unless the sending of a write to the recette has begun.
- **Exit codes of the command.** They are those of `foundry call` alone: the other commands keep `64` for a command line they do not accept.

| Exit code | `outcome` | When |
| --- | --- | --- |
| `0` | `success` | an answer under 400 the contract declares |
| `1` | `usage-error` | nothing was sent: an argument missing or refused, an unknown operation or API, another target, no usable secret, a variable two APIs share, an instance over plain `http`, a write on the recette without `--allow-write`, an access the command cannot give |
| `2` | `declared-error` | a `4xx` the contract declares |
| `3` | `declared-error` | a `5xx` the contract declares |
| `3` | `undeclared-response` | a status the contract does not declare |
| `3` | `unavailable` | the mock, the recette or the instance does not answer (network, delay, certificate, `5xx` of the instance), no recette is declared, the instance knows no mock, no declared responses or no declared access, or the call failed otherwise; a write on the recette may then have been done (`RecetteWriteUnconfirmed`) |
| `130` | `unavailable`, or no document | the command was interrupted (Ctrl+C, SIGTERM); told, with a document, only once the sending of a write to the recette has begun (`RecetteWriteUnconfirmed.Stopped`) |

### The JSON document

Its schema is published in [`schemas/call-answer.v1.json`](../../../../schemas/call-answer.v1.json). Every key is there at each call, `null` when it has nothing to say. A key is never removed nor renamed without another `schemaVersion`; the same version may add keys, and values to `outcome`, `target` and `reason`.

| Key | Value |
| --- | --- |
| `schemaVersion` | `1` |
| `outcome` | one of the table above |
| `api`, `operation` | as typed |
| `target` | `mock` or `recette`; `none` when `--target` names neither |
| `status` | the HTTP status the API answered; `null` without an answer |
| `error` | `code` and `message` of a declared error, each `null` when the body gives none; `null` for another outcome |
| `refusal` | `reason`, a code that does not depend on the language (`WriteOnRecetteRefused` asks for `--allow-write`), and `message`, when there is no answer; `null` otherwise |
| `mediaType` | the media type of the answer, `***` when it is withheld |
| `body` | the body as the JSON the API wrote; `null` when it is empty, is not JSON, is nested over 63 levels, or is itself `null` |
| `text` | the body as text when it is not JSON or is nested over 63 levels; `null` otherwise |
| `notices` | what is to be told beside the answer of a recette, each a `reason` and a `message`: `RecetteAccessRefused` (`401`, `403`), `RecetteValuesWithheld` and `RecetteMediaTypeWithheld` (`***` stands for what repeats a part of the secret), `RecetteAnswerWithheld` (the answer repeats one and is not shown), `RecetteAnswerUnchecked` (it cannot be read whole and is not shown); `null` without any |

```json
{"schemaVersion":1,"outcome":"declared-error","api":"acme-payments","operation":"refunds.create","target":"mock","status":422,"error":{"code":"AMOUNT_EXCEEDS_PAYMENT","message":"le montant d\u00E9passe le reste \u00E0 rembourser"},"refusal":null,"mediaType":"application/json","body":{"code":"AMOUNT_EXCEEDS_PAYMENT","message":"le montant d\u00E9passe le reste \u00E0 rembourser"},"text":null,"notices":null}
```

## Describe an operation

Context: Catalogue. Trigger: a person, or their agent, runs `foundry call acme-payments refunds.create --schema` before the call.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `DescribeOperation` | `ApiName`, `OperationId` |
| Reads | Gateway | `IOperationDescriptionsGateway`: the page of the operation, asked of the Foundry instance with the person's identity (`GET /api/portal/apis/{name}/operations/{operation}`) | `ServedDescription`: the version in force, `CallableApi`, the signature, the fields with their type, rules and texts, the responses |
| Decides | Value object | `DeclaredStatuses.OfSuccess`, `OfErrors` | the responses of a success (under 400, or `default` when the contract declares no other), those of an error (`4XX`, `5XX`, `default`) |
| Outcome | View model | `DescribedOperationViewModel` | the inputs, the outputs, the errors, whether it writes, what Foundry does not know |

Rules:

- **Described from the page, called never.** The contract is not read a second time, and nothing is sent to the mock nor to the recette. The page, its Markdown and the document say the same thing: a test compares them.
- **A description takes no value.** `--schema` with a value or a field of the contract is refused (exit code `1`) rather than ignored, and so is `--schema` without an operation.
- **Always JSON.** With or without `--json`: a script or an agent reads it. A person reads the page of the portal.
- **Refused as a call is**: an unknown operation or API, an API without owner, an instance that does not answer, with the same messages and exit codes. An operation no call takes (a required cookie) is described, with `usage` at `null`.
- **What Foundry does not know is said.** When the last pass kept nothing of the responses, or the instance is older, `outputs` and `errors` are `null`, never an empty list, and `notices` says why. An empty `errors` means that the contract declares none.
- **What the page does not give is not described.** The page has no field for a body that is not an object, nor for the parts of a `oneOf` or an `anyOf`: the document then has none either, and does not say so for the request. For a response, `content` tells a body without a single type from no body.
- **The usage can be typed.** Names are quoted for a shell; an array of plain values is typed once per item (`--tags {tags} [--tags {tags}]...`).
- **The texts of the contract are data.** They stay in `description`, apart from the rules Foundry reads (`minimum`, `values`…), so that a rule only written as a text is not taken for a bound.

Its schema is published in [`schemas/operation-schema.v1.json`](../../../../schemas/operation-schema.v1.json). The keys below are there at each description, `null` when they have nothing to say; inside a field or a response, what the contract does not say is left out. The version follows the rule of the document of a call.

| Key | Value |
| --- | --- |
| `schemaVersion` | `1` |
| `outcome` | `described`, `usage-error` or `unavailable` |
| `api`, `operation` | as typed |
| `version`, `key`, `description` | the version in force, the verb and the path, what the contract says of the operation |
| `usage` | how a call is typed: the values of the path between braces, an optional field between brackets |
| `writeOption` | `--allow-write` when the operation writes, `null` for a reading |
| `inputs` | each field: `name`, `place`, `required`, `argument` (how it is typed), its type, its rules, its texts |
| `outputs`, `errors` | each response: `status` as the contract writes it, `readable`, `content` (whether it carries one), its type and its fields |
| `notices` | what Foundry does not know, each a `reason` and a `message` |
| `refusal` | `reason` and `message` when nothing is described |

## Show the command on the portal

Context: entry point. Trigger: a person opens « La CLI de vos API » from « Connecter un agent », or by `#cli`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ReadCatalogue`, `ReadApiPage`, `ReadApiOperation` | the REST APIs a team owns, their named operations, the reviewed examples of the one chosen |
| Outcome | Display | the terminal, « Ce que la CLI apporte », « Lire la réponse », « Codes de sortie », « D'où vient cette CLI » (its count: [discovery](../api-discovery/README.md)) | the command, « Copier la commande », the answer of the example |

Rules:

- **The command comes from a reviewed example**, nominal, of the operation chosen, its fields in the order of the contract and quoted for a shell, and only when it carries the whole request of the example (no null, no empty list, no cookie); without one, the page says so and offers nothing to copy.
- **The operation is described by a second command**, with `--schema`, to copy apart; it is there for any operation chosen, with or without an example.
- **Only what exists is shown.** « D'où vient cette CLI » says that writing is off by default outside the mock, and names the option.
- **Both forms and each exit code are described**: the line by default, `--json`, and the value of each case.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Call an operation on the mock of its API | #585 AC-01 (a refund on the mock, without a target given), #589 AC-04 (writing free on the mock), #585 AC-02 (the same command for another API), AC-03 (an unknown operation refused) |
| Call an operation on the recette of its API | #588 AC-01 (the declared recette, by an explicit option), AC-02 (no other target), AC-03, AC-04, AC-05 (no part of the secret in any output), #589 AC-01, AC-03 (a write refused, a search in `POST` included; a reading sent), AC-02 (a write allowed) |
| Tell what the answer is for the contract | #587 AC-01 (the answer as a line), AC-02 (`--json`), AC-03 (a declared error), AC-04 (an undeclared answer) |
| Describe an operation | #1062 AC-01 to AC-04 |
| Show the command on the portal | #585 AC-04 (the command copied from the page), #587 AC-05 (both forms and the exit codes), #589 AC-05 (writing off by default), #1062 AC-05 (the command that describes the operation) |
