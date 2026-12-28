# Ask again for a creation without making it twice

An agent asks Foundry to create something, and the answer never comes: it does not know whether the thing exists. When it gave an
`Idempotency-Key`, it sends the same request with the same key: Foundry gives the first answer again and creates nothing. A caller who
gives no key is not touched.

Context: [Access](../access.md). The entry point reads the key, before the route, and gives the answer again; the routes know nothing of it.

```mermaid
timeline
  title Ask again for a creation without making it twice
  section Command
    StartRepeatableCall : a creation comes with a key
    EndRepeatableCall : it ends, with an answer or a refusal
  section Query
    ReadFirstAnswer : a creation comes with a key, before it starts
  section Read Model
    RepeatableCall : the print of what was asked, where it stands, its answer unless it held a secret
```

## Create with a key

Trigger: any `POST` that answers `201`, with the header `Idempotency-Key`: 1 to 255 printable ASCII characters, else
`MalformedRequest` (400).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Query | `ReadFirstAnswer` (new) | `RepeatableCallId`: a digest of the person, of the team space they work in and of the key. `CallPrint`: a digest of the method, the address, the team space named and the content |
| Refusal | Exception | `IdempotencyKeyReused` (422, new) | the key served for another request |
| Refusal | Exception | `FirstCallRunning` (409, new) | the first request has no answer yet |
| Refusal | Exception | `SecretShownOnce` (409, new) | the first request succeeded, and its answer held a secret |
| Trigger | Command | `StartRepeatableCall` (new) | the call and its print, kept before anything is made; `FirstCallRunning` when another request took the key at the same time |
| State change | Aggregate | `RepeatableCall` (new), `IRepeatableCallRepository.Add` | the key is taken for an hour |
| Trigger | Command | `EndRepeatableCall` (new) | the answer, that a secret was answered, or none after a refusal |
| State change | Repository | `IRepeatableCallRepository.Save`, `Remove` | a success is remembered for 24 hours; a refusal is forgotten |

Rules:

- **One request alone takes a key.** The primary key of the table, or the lock file of the folder, decides, whatever the replica.
- **A caller who leaves does not stop their request, nor does a stop of Foundry.** With a key, it goes to its end, an hour at most, and
  its answer waits for them.
- **A refusal is forgotten.** The same key makes the request again, corrected or not. A `503` that names its reason is a refusal: what
  Foundry needed did not answer.
- **After a failure nobody foresaw, the key stays taken.** What was asked may be made already: the key answers `FirstCallRunning` for an
  hour, the time to look at what exists.
- **A secret is never kept.** The creation of a [personal token](../personal-tokens/README.md) asked again is refused with
  `SecretShownOnce`: revoke the token, and create another one with a new key.
- **A key is private.** The same key given by someone else, or in another team space, is another key. Someone who left the team space
  reads nothing again.
- **The fields of a form count, not its writing.** A form is compared field by field, since each sending draws a new boundary; any
  other content is compared byte for byte.
- **A crash of Foundry holds a key for an hour.** Nobody then knows whether the thing was made: the request asked again is refused
  with `FirstCallRunning` until then.
- **What cannot be kept changes nothing to the answer.** The log says so, and the key answers `FirstCallRunning` for the hour.

A test compares the routes that take a key with the operations of the contract that answer `201`: a new creation cannot forget it.

## Traceability

The key is no requirement of the PRD: the [grid](../contract-score/grid.md) Foundry applies to every contract asks it.

| Criterion | PRD | Story |
| --- | --- | --- |
| The same key and content give the first answer | none | #1052 AC-01 |
| The same key with another content is refused | none | #1052 AC-02 |
| A client without a key is not touched | none | #1052 AC-03 |
| A known duplicate answers 409, and the contract says it | none | #1052 AC-04 |
| A secret shown once is never kept | A6.3 | #1052 AC-05 |
