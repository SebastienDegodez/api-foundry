# Pull request description

The pull request of a proposal is described in its team space's language, whoever prepares it; file paths are never translated. Its changes are grouped by severity, each breaking change linked to its review, and a person can rewrite the description before approval (E1.10, E1.20).

Context: [Proposal and decision](../proposal.md). Tactical design: [proposal.md](../../../architecture/proposal.md) § Use cases (`PreparePullRequestDescription`, `EditPullRequestDescription`), § Gateway (`IPullRequestLanguagesGateway`), § Invariants P-I6. PRD: E1.10, E1.20, E1.21, §11 Langues.

```mermaid
timeline
  title Pull request description
  section Command
    PreparePullRequestDescription : Query, raises no event
    EditPullRequestDescription : a person rewrites title and body
  section Event
    PullRequestDescriptionEdited
  section Read Model
    PullRequestDescription : team language, subject, file paths, item count, changes by severity, edited text
```

## Prepare the pull request description

Trigger: a person preparing the pull request of a proposal. The language is the team space's, answered by the gateway `IPullRequestLanguagesGateway`; the person's own language is not an input.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Prior state | Domain Event | `ProposalSubmitted` | see [Submit a proposal](../proposal-review/README.md#submit-a-proposal) |
| Trigger | Query | `PreparePullRequestDescription` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `PullRequestDescription` | `Language: Language`, `Subject: ProposalSubject`, `FilePaths: list of text`, `ItemCount: count`, `Groups: list of SeverityGroup (Severity: one of Breaking \| Compatible, Changes: list of ReviewItemKey)`, `Edited: PullRequestText (Title: text, Body: text)?` |

Rules: the description counts and lists only what is delivered: a rejected item is left out (E1.13). Groups come breaking first, then compatible, an empty group left out; the severity of a change comes from its submission (`compatible` when the producer names none) until the compatibility classification of E1.14 exists. The application writes the Markdown with the words of the team space's language: each group's heading (« Cassant (1) », « Compatible (3) ») and a link from each breaking change to its review at the review page address configured for the deployment (`foundry.review-page.url`), never the address a request named. Paths, operation keys and item names are escaped and kept on one line: they open no link, no heading and no `@` mention. Foundry's text keeps to GitHub's limits: a title too long is cut with « … », a body too long is cut after its last whole line and ends with a note that the review page shows every change. It is written only when nobody edited the description. When a person has edited the description, or once the approval froze it, that text is shown as it is.

Refusal: an absent proposal returns `ProposalNotFound`. It changes no state and raises no event.

Observed: `PullRequestDescription.Language` (the team space's, whatever the person's), `PullRequestDescription.FilePaths` (the repository paths, never translated), `PullRequestDescription.Groups` (one breaking, three compatible), `PullRequestDescription.Edited`.

## Edit the pull request description

Trigger: a person rewriting the title and body of the pull request before approval (E1.10).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `EditPullRequestDescription` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId`, `Title: text`, `Body: text` |
| State change | Domain Event | `PullRequestDescriptionEdited` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `PullRequestDescription` | see [Prepare the pull request description](#prepare-the-pull-request-description) |

Rules: a blank title is refused with `PullRequestTitleMissing`; GitHub's limits hold: a title on one line of at most 256 characters (`PullRequestTitleInvalid`), a body of at most 65,536 characters (`PullRequestBodyTooLong`); a request without text is refused with `PullRequestTextMissing`. The approval freezes the text, edited or written by Foundry, in the `ApprovedSnapshot` with the files (P-I2), so the pull request carries what the person reviewed; after approval the description is refused with `PullRequestDescriptionFrozen` (P-I6). An absent proposal returns `ProposalNotFound`. A refusal changes no state and raises no event.

Observed: `PullRequestDescriptionEdited`; `PullRequestDescription.Edited` (title and body as written).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Prepare the pull request description | #30 AC-02 (E1.10, E1.21, §11 Langues); groups by severity: #21 AC-03 (E1.20) |
| Edit the pull request description | #21 AC-03 (E1.10) |
