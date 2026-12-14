# Dictionary values from traffic

The values a team space observes in its traffic are proposed to its dictionaries: each value seen often enough in a field a dictionary targets, and that dictionary does not hold yet, waits on the Context screen, zone 4 « Memory », with the number of calls it was seen in. A person promotes it by a pull request that adds one line to that dictionary of `.foundry/dictionaries/`, or discards it for good. Foundry writes nothing in the team folder itself: the value enters the dictionary once that pull request is merged, and the next generation draws it at rank 3 of PRD §9 (E4.7, principle 1).

Contexts: [Test design](../design.md) (the observed values and their proposals), [Team context](../teamcontext.md) (the dictionaries, the discards, the revision of a dictionary), [Proposal and decision](../proposal.md) (the pull request of a promotion), [Traffic observation](../traffic.md) (the exchanges). Tactical design: [design.md](../../../architecture/design.md) § Dictionary values from traffic, [teamcontext.md](../../../architecture/teamcontext.md) § Published contract, [proposal.md](../../../architecture/proposal.md) § Team folder changes. PRD: E4.7, E1.1, §9 rank 3, §11 Isolation, §11 Données, principle 1.

```mermaid
timeline
  title Dictionary values from traffic
  section Command
    ListDictionaryProposals : Query, raises no event
    DiscardTeamValue : a person discards a proposed value for good, sent by the endpoint after the Proposed query answers it
    OpenTeamFolderPullRequest : a person promotes a proposed value by a pull request
  section Event
    LearnedValueDiscarded : appended to the team space's memory journal, beside the discards of the team memory
  section Read Model
    DictionaryProposalList : the values proposed to the dictionaries, their calls and their dictionary
    TeamFolderChangePreview : the pull request of a promotion onto .foundry/dictionaries/
```

## Rules

- **What is observed.** Every scalar of the request and response bodies of the team space's exchanges, read as JSON: a string as its text, a number or a boolean as written; `null`, an object or an array is no value. Its field is the dotted path of the member names from the root of the body, without array indexes: `{"order": {"status": "SHIPPED"}}` gives `order.status` = `SHIPPED`, `[{"status": "PAID"}]` gives `status` = `PAID`. A body that is not JSON, or a JSON body whose root is a scalar, gives nothing. Headers, path and query parameters are not read.
- **Observations.** The number of exchanges whose request or response carries that value at that field: one per exchange, however many times it carries it.
- **Proposed to a dictionary.** A value is proposed once observed in at least **2** exchanges, to the first dictionary of the team space, in file-name order, that targets its field by the rule of a generation (the dictionary's field and the last segment of the observed field, in lower case with letters and digits only, are the same: `status` targets `order.status`), as long as that dictionary does not hold it yet (the same text) and it was never discarded for that field.
- **Never a secret, a masked, a synthetic or a personal value (§11 Données).** Nothing is proposed for a field whose name, anywhere in it, names a credential, as the team memory reads it (`password`, `user.pwd`, `card.cvv`, `accessToken`…); nor a value its sender masked (`***`, `xxxx`, `REDACTED`, `[masked]`), nor one shaped as a key or token (`ghp_…`, `AKIA…`, `xox…-`, `sk_live_…`, `AIza…`, a JSON web token, a private key header), nor a value holding a control or format character (`U+FEFF`, `U+202E`, `U+200B`) or a line or paragraph separator, nor one of spaces only; nor a synthetic value, one the generators of §9 and the documentation ranges reserve for examples: an e-mail address or a URI whose domain is `example.com`, `example.org`, `example.net` or below them, or ends with `.example`, `.test`, `.invalid` or `.localhost`, and an IPv4 address of `192.0.2.0/24`, `198.51.100.0/24` or `203.0.113.0/24` (`lea.durand@example.com`, `https://example.com/orders/C-1042`, `192.0.2.10`). Raw traffic is never committed, so nothing shaped as personal data is proposed either: an e-mail address (a reserved one is synthetic, any other is personal, `alice.martin@gmail.com`), a card number of 12 to 19 digits, spaces, dots, slashes or dashes between them, that passes the Luhn check (`4970 1012 3456 7893`, `4111.1111.1111.1111`), an IBAN that passes its mod-97 check (`FR76 3000 6000 0112 3456 7890 189`), a phone number, international (`+33 6 12 34 56 78`, `0033…`), national with a trunk `0` (`06 12 34 56 78`, `030/1234567`) or North American with its separators (`(555) 123-4567`, `555.123.4567`). Ten bare digits are not taken for a North American number, since about two in three ten-digit codes (an order or an account number) have its shape. Nor a value a spreadsheet would read as a formula, one beginning with `=`, `+`, `-` or `@` that is not a number (`=HYPERLINK(…)`; `-12.5` is proposed).
- **Bounds (untrusted input).** A field holds at most 128 characters, letters, digits, `_` and `-` in segments separated by `.`; a value 1 to 128 characters; anything else is not observed. A body over 1 MiB is not read, values nested deeper than 16 levels are not read, and at most 1,000 scalars of a body are; values are counted under the dictionary they are proposed to, at most 1,000 different values a dictionary, whatever field paths the bodies name: when a dictionary's tally is full, the oldest value seen only once is forgotten to make room, so unique values or paths keyed by identifiers (`orders.O-17.status`) never keep a value seen again and again, nor another dictionary's values, from being counted; a new value is not counted only while every value counted for its dictionary was seen at least twice, and a value seen once may be forgotten before it is seen again when more than 1,000 new values come between. At most 50 values are proposed. A body Foundry cannot read gives nothing; a read never fails.
- **Discarded for good, beside the team memory.** A discarded value is never proposed again for that field, however often it is observed after. The discard is the one of the [team memory](../team-memory/README.md) (`LearnedValueDiscarded`, `memory-discards.jsonl`, never cut, bounded to 16 MiB): a value discarded for a field, from the traffic or from the corrections, is proposed by neither.
- **Isolation (§11).** A team space reads only its own traffic, dictionaries and discards: a value of another team space is not found, as an unknown one.

## Propose the observed values to the dictionaries

Context: Test design. Trigger: a member opens the Context screen, zone 4 « Memory ».

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListDictionaryProposals` | `TeamSpaceId: TeamSpaceId` |
| Then | Query | `ListObservedExchanges` (Traffic observation) | `TeamSpaceId` |
| Then | Query | `RetrieveTeamDictionaries`, `ITeamSpaceDiscards.DiscardedOf` (Team context) | `TeamSpaceId` |
| Outcome | Read Model | `DictionaryProposalList` | `Proposed: list of (Field: text, Value: text, Observations: number, Dictionary: text)`, `Threshold: number` |

`Proposed` holds the values proposed, the most observed first, then by field and value, at most 50.

Refusals: `DictionaryNotReadable` (`Name`) from Team context, for a dictionary a generation cannot read: which values it holds is unknown, so nothing is proposed until it is fixed.

Observed: `DictionaryProposalList.Proposed` (`order.status`, `SHIPPED`, 12, `order-status.csv`); nothing for `PAID` that `order-status.csv` holds, nor for a value seen once, nor for `lea.durand@example.com`, a credential field, a masked or a token value, nor of another team space.

## Discard an observed value

Context: Test design, then Team context. Trigger: a member clicks « Discard » on a value proposed from the traffic.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListDictionaryProposals.Proposed` (answers the value to discard) | `TeamSpaceId: TeamSpaceId`, `Field: text`, `Value: text` |
| Then | Command | `DiscardTeamValue` (Team context, published) | `TeamSpaceId`, `Field`, `Value`, `Author` |
| State change | Domain Event | `LearnedValueDiscarded` | `Value: LearnedValue (Field: MemoryField, Value: MemoryValue)`, `Author`, `At` |
| Outcome | Read Model | `DictionaryProposalList` | without the discarded value |

Refusals (no event): `ObservedValueNotFound` (`Field`, `Value`) for a value the team space does not propose: unknown, observed once, held by its dictionary, discarded already, of another team space, or out of bounds; `TeamMemoryFull` (`TeamSpaceId`, 409) once the team space's discards reached their bound (16 MiB), the value still proposed.

Observed: `DELAYED` of `order.status` absent from `DictionaryProposalList.Proposed` after its discard, even after more calls; its promotion then refused with `ObservedValueNotFound`.

## Promote an observed value by a pull request

Context: Proposal and decision, the circuit of [Team folder editing](../team-folder-editing/README.md). Trigger: a member clicks « Promote » on a proposed value, sees the preview, then opens the pull request onto a repository their team space allows.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListDictionaryProposals` (Test design) | the proposal of `Field` and `Value`, else `ObservedValueNotFound` |
| Then | Query | `PreviewTeamFolderChange` | `TeamSpaceId`, `Edit: DictionaryAddition (Dictionary: text, Value: text)`, `Author: Reviewer` |
| Then | Command | `OpenTeamFolderPullRequest` | `TeamSpaceId`, `Edit: DictionaryAddition`, `Author: Reviewer`, `Base: RepositoryBranch` |
| Then | Query | `TeamFolderRevisions` (dictionary value) | to Team context: `TeamSpaceId`, `Dictionary`, `Value` |
| Then | Gateway | `IPullRequestForgeGateway` | the one revised dictionary, as in [Open the pull request of a change](../team-folder-editing/README.md#open-the-pull-request-of-a-change) |
| Outcome | Read Model | `TeamFolderChangePreview`, `OpenedPullRequest` | `Path` = `.foundry/dictionaries/order-status.csv`, one added line `SHIPPED` |

Rules:

- Only a value the team space proposes is promoted, else `ObservedValueNotFound`, before any pull request is prepared; the dictionary is the one it is proposed to.
- The value is added as the last line of the dictionary: in a CSV, one line, between double quotes when it holds a comma or a double quote or begins or ends with a space (`""` for a double quote); in a YAML dictionary, one more list item written like its last one, or at the end of a flow list, as a promotion to the team memory writes it. Only the added line is checked (a value blank, longer than 128 characters or holding a control character is `DictionaryNotReadable`); the current text is kept byte for byte, a blank line or a mixed line ending included, and a CSV line ends as the file's last ended line does, so the pull request shows only the added line; the revised dictionary must read as a generation reads it, else `DictionaryNotReadable`.
- Then every rule of the team folder change applies: repository allowed first (`ForgeRepositoryNotFound`, §11 Isolation), the same edit naming the same branch `foundry/<dictionary stem>-<hash>`, title and body in the team space's pull request language, the base holding the dictionary as Foundry read it (`TeamFolderOutdated`), one file in one commit, and no secret in the file nor in the pull request text (`DeliveryBlocked`, E1.10). The check is the strict one: a value from traffic is never the team's own test data, so a credential is refused here, never only flagged as in a dictionary a person edits ([team folder editing](../team-folder-editing/README.md)). A dictionary whose own field names a credential (`CredentialName`: `user.pwd`, `userpwd`, `loginpwd`, `card.pin`…) is never a target of a proposal.
- Nothing is remembered of the promotion: once merged, the dictionary holds the value, which is no longer proposed, and the next generation may draw it at rank 3.

Observed: `TeamFolderChangePreview.Path`, `.Diff` (only `+ SHIPPED`), `.Branch` `foundry/order-status-…`; the pull request of the one file `.foundry/dictionaries/order-status.csv` on the forge; with a value not proposed, no call to the forge.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Propose the observed values to the dictionaries | #56 AC-01, AC-03 (E4.7, §11 Isolation, §11 Données) |
| Discard an observed value | #56 AC-03 (E4.7) |
| Promote an observed value by a pull request | #56 AC-02 (E4.7, principle 1, E1.10) |
