# Pull request description

The pull request of a proposal is described in its team space's language, whoever prepares it; file paths are never translated.

Context: [Proposal and decision](../proposal.md). Tactical design: [proposal.md](../../../architecture/proposal.md) § Use cases (`PreparePullRequestDescription`), § Gateway (`PullRequestLanguages`). PRD: E1.10, E1.21, §11 Langues.

```mermaid
timeline
  title Pull request description
  section Command
    PreparePullRequestDescription : Query, raises no event
  section Event
    none : a description is read, not recorded
  section Read Model
    PullRequestDescription : team language, subject, file paths, item count
```

## Prepare the pull request description

Trigger: a person preparing the pull request of a proposal. The language is the team space's, answered by the gateway `PullRequestLanguages`; the person's own language is not an input.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalSubmitted` | see [Submit a proposal](../proposal-review/README.md#submit-a-proposal) |
| Trigger | Query | `PreparePullRequestDescription` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `PullRequestDescription` | `Language: Language`, `Subject: ProposalSubject`, `FilePaths: list of text`, `ItemCount: count` |

Refusal: an absent proposal returns `ProposalNotFound`. It changes no state and raises no event.

Observed: `PullRequestDescription.Language` (the team space's, whatever the person's), `PullRequestDescription.FilePaths` (the repository paths, never translated).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Prepare the pull request description | #30 AC-02 (E1.10, E1.21, §11 Langues) |
