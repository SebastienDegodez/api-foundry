# Path patterns

Foundry recognises the variable part of each path observed in a team space's traffic and gives it a telling name, taken from the contract or the team's dictionary, else from the segment before it, never a generic `{param1}` (E2.8, `path.naming v2`, PRD §8). A person confirms each proposed pattern, or corrects it once: the correction applies to every call that follows, in the patterns and in the candidate examples traffic gives (E2.12).

Contexts: [Test design](../design.md) (the algorithm, the patterns, the decisions), [Traffic observation](../traffic.md) (the exchanges, unchanged), [Team context](../teamcontext.md) (the dictionaries). Tactical design: [design.md](../../../architecture/design.md) § Path patterns. PRD: E2.8, E2.12, E1.12, §8 (`path.naming`), §11 Isolation, §19 (Sources, zone 2).

```mermaid
timeline
  title Path patterns
  section Query
    ListPathPatterns : the observed paths grouped by named pattern, path.naming v2
  section Command
    ConfirmPathPattern : a person confirms a proposed pattern
    CorrectPathPattern : a person corrects it, a parameter renamed or a path kept fixed
  section Event
    PathPatternDecided : appended to the team space's path decisions journal
  section Read Model
    PathPatternList : zone 2, each pattern with its names, origins, calls and status; the journal
```

## Propose the path patterns of a team space

Trigger: the person opens the Sources screen (zone 2, « Path patterns »).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListPathPatterns` (`Foundry.Application.Design`) | `TeamSpaceId: TeamSpaceId` |
| Reads | Query | `ListObservedExchanges` (Traffic observation), `ListTeamContracts` (Test design), `RetrieveTeamDictionaries` (Team context) | the paths observed within the retention, in arrival order; the contracts of the team space; its dictionaries |
| Reads | Port | `IPathDecisionJournalGateway` | the team space's decisions, in the order they were taken |
| Outcome | Read Model | `PathPatternList` | `Algorithm: path.naming v2`, `Patterns: list of ObservedPathPattern` (`Pattern: text`, `Status: Proposed \| Confirmed \| Corrected`, `Parameters: list of (Name, Origin: contract \| dictionary \| previous segment \| person, Detail: text)`, `Calls: count`, `Observed: list of text`, at most 3), `Decisions: list of PathDecisionEntry`, most recent first, `Unreached: list of source` (the contract sources that did not answer), `Hidden: count` (the patterns past the first 500, not listed) |

Rules of `path.naming v2` (E2.8), for each observed path, its query left out:

- **Contract first.** When a path template of one of the team space's contracts fits the path (as many segments, each literal segment equal, each `{name}` one non-empty segment), the template is the pattern, its names taken from the contract, origin « contract <API> <version> »; an exact template wins over one with parameters, then the one with the fewest parameters, then the first contract read. Its literal segments stay fixed, whatever they hold.
- **Otherwise, segment by segment.** A segment holding a digit is variable (`C-1042`, `7f3a`, `42`), unless it is a version (`v1`, `v2.1`); any other segment is fixed (`orders`, `history`), unless paths otherwise alike take at least three distinct words at its place, never the last: `/users/alice/profile`, `/users/bob/profile` and `/users/carol/profile` share `/users/{userId}/profile`, so that a name never becomes a fixed segment of a pattern. Two distinct words, or words at the last place (`/orders/history`, `/orders/export`), stay fixed.
- **Dictionary.** A variable segment whose value (percent-decoded) is a value of one of the team's dictionaries is named after that dictionary's field, origin « dictionary <name> », the first dictionary in name order.
- **Segment before.** Otherwise it is named after the nearest fixed segment before it: singular, in lower camel case, followed by `Id` (`carts` → `{cartId}`, `order-lines` → `{orderLineId}`, `categories` → `{categoryId}`); with no such segment, `{id}`. A name already taken in the pattern is followed by its rank (`{cartId}`, `{cartId2}`). Never a generic name.
- Paths that give the same pattern are grouped, in the order the first of each arrived; the pattern counts its calls and shows up to three paths it holds.

Then the decisions apply (E2.12): see below.

## Confirm a path pattern

Trigger: the person clicks « Confirm » on a proposed pattern.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ConfirmPathPattern` (`Foundry.Application.Design`) | `TeamSpaceId`, `Pattern: PathPatternId` (the pattern's text), `Decider: Decider` (the OIDC user) |
| Reads | Query | `ListPathPatterns` | the pattern must be one of the team space's patterns now |
| State change | Domain Event | `PathPatternDecided` (appended to the `IPathDecisionJournalGateway`) | `Decision: PathConfirmation (Pattern)`, `Stamp: PathDecisionStamp (Decider, DecidedAt: time)` |
| Outcome | Read Model | `PathPatternList`, read again through `ListPathPatterns` | the pattern `Confirmed`; the command answers nothing |

## Correct a path pattern

Trigger: the person clicks « Correct » on a pattern, writes the pattern it should be, and saves.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `CorrectPathPattern` (`Foundry.Application.Design`) | `TeamSpaceId`, `Proposed: PathPatternId` (the pattern's text), `Corrected: text`, `Decider: Decider` |
| Reads | Query | `ListPathPatterns` | the proposed pattern must be one of the team space's patterns now |
| State change | Domain Event | `PathPatternDecided` | `Decision: PathCorrection (Proposed, Corrected)`, `Stamp: PathDecisionStamp` |
| Outcome | Read Model | `PathPatternList`, read again through `ListPathPatterns` | the corrected pattern `Corrected`, the journal entry first; the command answers nothing |

Rules:

- A correction keeps the shape of the proposed pattern: as many segments, each fixed segment unchanged; each parameter either renamed (`/carts/{cartId}` → `/carts/{basketId}`) or written as the fixed segment it is (`/orders/{orderId}` → `/orders/history`). Its names are valid and never generic (`param`, `param1`, `arg2`…).
- **Applied to the calls that follow.** The decisions apply to each call one after the other, in the order they were taken, each to the pattern the earlier ones gave: a correction of that pattern whose corrected pattern fits the call replaces it; the other calls keep the pattern they had. The latest decision holds: `/carts/{cartId}` → `/carts/{basketId}`, then `/carts/{basketId}` → `/carts/{cartId}`, gives `/carts/{cartId}` whatever is decided after. After `/orders/{orderId}` → `/orders/history`, the calls to `/orders/history` form their own pattern; those to `/orders/C-1042` stay under `/orders/{orderId}`. A rename fits every call of the pattern.
- **Applied to the candidates.** A path a person kept fixed matches only an operation of that exact path: the calls to `/orders/history` no longer become candidate examples of `GET /orders/{orderId}` ([Traffic reception](../traffic-reception/README.md) § List the candidates of each API).
- Every decision is journaled with its decider and time, in the team space's own journal, before it applies; a refused decision changes nothing and journals nothing.
- A decision that changes nothing is not journaled: confirming a pattern already confirmed or corrected, or correcting a pattern into itself. The patterns are answered as they are.
- A team space keeps at most 10,000 path decisions; the next one is refused.

Refusals:

| Refusal | When | HTTP |
| --- | --- | --- |
| `TrafficChangeMissing`, `NotATeamSpaceMember` | a reader of the team space, or someone outside it, decides ([roles](../space-roles/README.md)) | 403 |
| `PathPatternNotFound` | the pattern is not one of the team space's patterns now | 404 |
| `PathPatternInvalid` | the corrected pattern is not a path pattern (`/` first, `{name}` parameters of letters, digits, `_`, `-` and `.`) | 400 |
| `PathCorrectionInvalid` | the correction changes the shape of the pattern, or names a parameter generically | 400 |
| `PathDecisionsFull` | the team space already keeps 10,000 path decisions | 409 |

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Propose the path patterns of a team space | #87 AC-01 (named after the contract), AC-03 (named after the segment before, never generic); dictionary: FR-208 (E2.8) |
| Confirm a path pattern | #87 Tasks (confirmation, E2.12) |
| Correct a path pattern | #87 AC-02 (the correction applies to the calls that follow, journaled) |
