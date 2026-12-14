# Confidence score

Each item of a proposal carries a confidence score computed from the origin of its values (E4.3, E4.6, PRD §9, H2): a person sees how far to trust an example before reading it, why it has that score, and whether it falls below the threshold of the team. The weights are fixed and versioned with the algorithm, decreasing in the order of §9; no team sets them. The score is a read: it changes no state and raises no event.

Contexts: [Proposal and decision](../proposal.md), [Team context](../teamcontext.md). Tactical design: [proposal.md](../../../architecture/proposal.md) § Confidence score, [teamcontext.md](../../../architecture/teamcontext.md) § Published contract. PRD: E4.3, E4.6, E5.3, §9, H2, §11 Isolation, §19 Revue des exemples (zones 3 and 5).

```mermaid
timeline
  title Confidence score
  section Command
    RetrieveProposal : Query, raises no event
    IConfidenceThresholds : Port of Proposal and decision, raises no event
  section Event
    none : the score is computed on each read
  section Read Model
    ProposalReview : each item's score, its share per origin, below the threshold or not
```

## Weights `confidence.origins v1`

The kind of an origin is read from its text, as the Review screen's chips name it. A text no kind reads is `unknown` and weighs nothing: a value whose origin Foundry cannot name earns no trust.

| Kind | Origin text | Weight | Why |
| --- | --- | --- | --- |
| `reviewer` | `reviewer` | 1.00 | a person wrote the value (P-I8) |
| `technique` | `technique <algorithm>` | 1.00 | the value the technique sets on the field it varies, from the contract's constraints |
| `expression` | `microcks expression` | 1.00 | the field changes at every call; Microcks evaluates it (E2.14) |
| `contract` | `contract` | 1.00 | §9 rank 1 |
| `gherkin` | `gherkin <scenario>` | 0.90 | §9 rank 2 |
| `dictionary` | `dictionary <file>` | 0.80 | §9 rank 3 |
| `memory` | `memory <file>` | 0.70 | §9 rank 4 |
| `traffic` | `traffic` | 0.70 | a value copied from an observed call, as the sender sent it (E2.3, E2.16): real, but one sample |
| `dispatch` | `dispatch key` | 0.60 | §9 rank 5, a numbered key |
| `generator` | `<algorithm> v<version>`, such as `generators.format v1` | 0.60 | §9 rank 5 |
| `ai-skill` | `ai <provider> <model> skill <name>@<commit>` | 0.50 | §9 rank 6, guided by a versioned skill of the company or the team (E4.1) |
| `ai` | `ai <provider> <model>`, or `ai <provider> <model> skill <name>` citing a skill without its commit | 0.40 | §9 rank 6: a skill nobody can trace to a version guides no more than none |
| `masked` | `traffic masked` | 0.00 | a value the sender masked, kept for a person to complete (E2.15): a body field, a path or a query parameter alike |
| `unknown` | any other text | 0.00 | no kind names it |

Rules:

- **Score.** The mean weight of the item's values: the sum of each value's weight divided by the number of values, with two decimals, rounded down, so that a score shown never reaches a threshold the item is below. An example whose values all come from the contract scores 1.00; one contract value, three generated values and one AI value score (1.00 + 3 × 0.60 + 0.40) / 5 = 0.64.
- **Share per origin.** For each kind present, in the order of the table: its number of values, its weight and its contribution, number × weight / number of values, rounded to two decimals by largest remainder so that the contributions always add up exactly to the score (contract 1 × 1.00 / 5 = 0.20, generator 3 × 0.60 / 5 = 0.36, ai 1 × 0.40 / 5 = 0.08). Each contribution is first cut down to the hundredth; the hundredths still missing to reach the score go one each to the shares that lost the most, the first in the order of the table on a tie: contract, gherkin, dictionary and memory, one value each, score 0.85 with 0.25, 0.23, 0.20 and 0.17.
- **No value, no score.** An item that traces no value (a technique without values) has no score: the review shows none and never marks it below the threshold.
- **Threshold.** An item is below the threshold when the exact mean weight of its values, not the score rounded for display, is strictly lower than the team's `ConfidenceThreshold` (`confidenceThreshold` of `.foundry/config.yaml`, 0.80 when absent, E5.3); a mean equal to the threshold is not below. Nineteen dictionary values and one memory value have a mean of 0.795: the review shows 0.79 and marks the item below a threshold of 0.80. A threshold the configuration writes wrongly (`0.955`, `0,95`, `95%`), or a `.foundry/config.yaml` that cannot be read (an I/O error, text that is not UTF-8, a link out of the team space's folder), counts as the default 0.80 and the review says so (`ThresholdInvalid` = yes, a warning above the examples): the Context screen shows it to be fixed, and the review never fails on it. An absent threshold is the default 0.80 and is not invalid.
- **What an automatic decision may rely on.** A decision taken without a person (E4.3) may accept an item only when its `Score` is present and not below the threshold and the item carries no blocking note, and never while `ThresholdInvalid` is yes: a threshold nobody wrote rightly decides nothing ([automatic acceptance](../automatic-acceptance/README.md)).
- **Determinism.** The same values give the same score: no draw, decimal arithmetic only. A correction changes the corrected value's origin to `reviewer`, so the score of a corrected item is read again from its values.

## Score each item of a proposal under review

Context: Proposal and decision, reading the team's threshold through its port `IConfidenceThresholds`. Trigger: a person opening the proposal (Review screen, `foundry review list`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveProposal` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Reads | Port (Proposal and decision) | `IConfidenceThresholds.OfAsync` | `TeamSpaceId: TeamSpaceId` → `ReviewThreshold (Value: decimal, Valid: yes/no)` |
| Outcome | Read Model | `ProposalReview` | `Threshold: decimal`, `ThresholdInvalid: yes/no`, `Weights: AlgorithmRef` (`confidence.origins v1`), `Items[].Confidence: ConfidenceScore (Score: decimal?, Shares: list of (Kind: text, Values: count, Weight: decimal, Contribution: decimal))`, `Items[].BelowThreshold: yes/no`; the rest as in [Read a proposal for review](../proposal-review/README.md#read-a-proposal-for-review) |

Production answers `IConfidenceThresholds` with the adapter `TeamContextAcceptanceRules` over Team context's published `ITeamSpaceAutomaticRules` (`Foundry.Infrastructure`, `ProposalServices`): the threshold is read again from `config.yaml` on every review.

Refusal: an absent proposal returns `ProposalNotFound`, as every read of a proposal; it is looked for before the threshold is read. The threshold is read from the caller's team space only (§11 Isolation).

Observed:

- an example whose values all come from the contract: `Score` = 1.00, one share `contract`;
- an example of one contract value, three generated values and one AI value: `Score` = 0.64, shares `contract` 0.20, `generator` 0.36, `ai` 0.08;
- a team threshold of 0.80: the example at 0.64 `BelowThreshold` = yes, the one at 1.00 no;
- an item without values: no `Score`, `BelowThreshold` = no;
- an expression, a traffic value, a masked value and a value of unknown origin: `Score` = 0.42, shares `expression` 0.25, `traffic` 0.17, `masked` 0.00, `unknown` 0.00;
- `confidenceThreshold: 0,95`: `Threshold` = 0.80, `ThresholdInvalid` = yes;
- an AI value naming the skill it applied weighs 0.50, one naming none 0.40: contract, skill-guided AI and AI score 0.63.

The Review screen shows the score in zone 3 (column Score, in amber with « below 0.80 » under the threshold) and its shares in zone 5 (« Confidence score »). `foundry review list` prints it at the end of each item's line, and warns when the threshold is invalid.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Score each item of a proposal under review | #90 AC-01 (score per artefact, FR-403), AC-02 (share per origin, FR-406; the skill-guided AI weight builds on the team skills of #88), AC-03 (below the team threshold, FR-403) (E4.3, E4.6, H2) |
| Score each item of a proposal under review (score rounded down, a skill without commit, masked parameters, an unreadable `config.yaml`, the CLI warning) | #91, which relies on the score and the threshold for its automatic decisions (E4.3) |
