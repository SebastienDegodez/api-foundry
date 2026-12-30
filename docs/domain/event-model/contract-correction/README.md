# Contract correction

A contract owner asks Foundry for the corrected version of a contract it audited (E1.9): Foundry proposes a patch that changes only the lines its findings point to and keeps every other line as written, `$ref`, YAML comments and `x-*` extensions included (E1.15). She previews the diff and the reason of each change, then opens the pull request into the team's repository: the primary source is the only one Foundry changes, and only through a pull request a person opens (E2.4, principle 1 of the PRD).

Contexts: [Contract governance](../contract.md) (the corrections), [Test design](../design.md) (the contract as its source holds it now), [Team context](../teamcontext.md) (the repositories a team space may reach), [Proposal and decision](../proposal.md) (the preview and the pull request). Tactical design: [contract.md](../../../architecture/contract.md) § Corrections, [proposal.md](../../../architecture/proposal.md) § Contract corrections. PRD: E1.9, E1.15, E2.4, E1.5, §11 Isolation, §19 (Audit des contrats, zone 4; Prévisualisation avant PR, zones 3 and 5).

```mermaid
timeline
  title Contract correction
  section Command
    CorrectContract : Query of the open host service of Contract governance, raises no event
    PreviewContractCorrection : Query, raises no event
    OpenContractCorrectionPullRequest : opens the pull request of the corrected contract
  section Event
    ContractChangeDelivered : journaled in the team space's contract changes
  section Read Model
    ContractCorrection : the current and corrected text, one correction per finding
    ContractCorrectionPreview : the file, its diff, why each change, the pull request text
    OpenedPullRequest : the pull request address and its branch
```

## Read a contract of the team space

Context: Test design. Trigger: Contract governance, before it corrects a contract it audited, through the published queries of `Foundry.Application.Design.Published` (`IDesignTeamContracts`, `IDesignImportedContractTexts`).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `LocatedContract.Of` (pure static of Contract governance: a git contract through `ITeamContracts.At`, a Microcks one through `IImportedContractTexts.TextOf`) | `TeamSpaceId: TeamSpaceId`, `Source: microcks or git`, `Artifact: text`, `Api: ApiIdentity` |
| Outcome | Read Model | `LocatedContract` (optional) | `Content: text`, `Branch: RepositoryBranch?` (git only: the repository and its branch `main`) |

Rules:

- Microcks: the contract Microcks holds for that API now, when Microcks still names it with that artifact.
- Git: the file at that path on the branch `main` of the team's repository, only when an administrator bound that repository to the team space (`foundry.github.team-bindings`, deny by default, §11 Isolation) and the team's contract pattern matches the path. Any other read is none, so another team's repository is never asked.
- None when the source no longer holds it, or when the repository does not answer.
- Refused with `MicrocksUnavailable` when Microcks does not answer: a contract out of reach is not a contract gone.

## Correct an audited contract

Context: Contract governance. Trigger: Proposal and decision, through the published queries of `Foundry.Application.ContractAudits.Published`, when a person asks for the corrected version (zone 4 of the Quality screen).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `CorrectContract` | `TeamSpaceId: TeamSpaceId`, `Contract: text` (its key, `git:openapi.yaml`) |
| Reads | Query | `RetrieveContractAudit` | the last audit of that key: its findings |
| Reads | Port | `ITeamContracts`, `IImportedContractTexts` (answered by Test design's published `IDesignTeamContracts`, `IDesignImportedContractTexts`) | the contract as its source holds it now |
| Outcome | Read Model | `ContractCorrection` | `Contract: text`, `Api: ApiIdentity`, `Source: text`, `Path: text` (the artifact), `Branch: RepositoryBranch?`, `Current: text`, `Revised: text`, `Corrections: list of FindingCorrectionView` (`Rule: text`, `Citation: text` — `audit.references v1` —, `Arguments: list of text`, `Site: text`, `Line: number`, `Outcome: text`, `Correction: text`) |

Rules:

- One correction per finding of the last audit, in the order of the findings. Its outcome:
  - `corrected` — `audit.references v1`: the reference is replaced by the one component of the same kind (`#/components/schemas/…`) whose name is closest to it, at most two letters away (`Adress` → `Address`); `Correction` is the new reference. A reference longer than 256 characters is never weighed. `audit.error-responses v1`: a response `400` with the description `Bad request` is added at the end of the operation's responses; `Correction` is `400`.
  - `no-close-component` — no component of the reference's kind is at most two letters away, or two are equally close: Foundry does not guess.
  - `layout-not-supported` — the place to change is not written in block YAML (a JSON contract, a flow mapping `{…}`): the response cannot be added without rewriting other lines.
  - `contract-changed` — the contract no longer holds what the audit saw at that place (the reference, or the operation without client error response, at that line): it changed since the audit.
  - `rule-not-corrected` — `audit.examples v1` and `audit.naming v1` are never corrected automatically: examples are designed by a generation, and renaming a field changes the contract for its consumers (E1.14).
- The patch is applied to the original text, never re-serialised: a reference is replaced inside its own value, a response is inserted as new lines with the indentation and key quotes of its sibling responses. Every other line is kept byte for byte, so `$ref`, comments and `x-*` extensions are unchanged, and the line endings and the final line ending of the file are kept (E1.15). Lines are counted where YAML counts them (also at U+0085, U+2028 and U+2029).
- A place written through an alias (`*name`) is the anchor's text, elsewhere: a reference or responses written through an alias are `layout-not-supported`; a last response, or its last entry, that is an alias on the line of its key ends on that line, and one written on the next line is `layout-not-supported`. One reference is replaced once. A patch whose text the audit could no longer read is refused whole: every finding is `layout-not-supported`.
- The same audit and the same contract give the same correction (E1.9).
- Nothing is written, nothing is recorded.

Refusals (none changes state):

- `ContractAuditNotFound`: no audit of that key in the caller's team space (§11 Isolation). HTTP 404.
- `ContractNoLongerFound`: the source no longer holds the contract, or the repository does not answer. HTTP 404, « run the audit again ».
- `MicrocksUnavailable`: Microcks holds the contract but does not answer when it is read again. HTTP 503, « Microcks unavailable ».
- `ContractNotReadable`: the contract as it is now cannot be read (same rules as the audit). HTTP 422.

Observed: `ContractCorrection.Revised` against `.Current`, line by line; `.Corrections[].Outcome` and `.Correction`.

## Preview the correction

Context: Proposal and decision. Trigger: a person clicks « Fix 2 findings » on an audited contract; the button is there only when Foundry can correct one.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PreviewContractCorrection` | `TeamSpaceId: TeamSpaceId`, `Contract: text`, `Author: Reviewer` |
| Then | Query | `CorrectContract` | to Contract governance |
| Then | Gateway | `IDeliveryChecks` | `Candidate: DeliveryCandidate` (no file; the corrected text as its contract; the title and body) |
| Outcome | Read Model | `ContractCorrectionPreview` | `Contract: text`, `ApiName`, `ApiVersion`, `Source: text`, `Path: text`, `Repository: RepositoryBranch?`, `Deliverable: yes/no`, `Branch: text`, `AddedLines`, `RemovedLines`, `Diff: list of (Kind: added \| removed \| unchanged, Text)`, `Corrections: list of FindingCorrectionView`, `Corrected: count`, `Title: text`, `Body: text`, `Revised: text`, `Digest: text` (the SHA-256 of the target forge, repository, branch and file path with `Revised`, so a preview for one target never opens a pull request on another), `Compatibility: ContractCompatibility` ([contract compatibility](../contract-compatibility/README.md#show-the-compatibility-in-the-preview)), `Checks: DeliveryVerdict` (`Deliverable: yes/no`, `Checks: list of (Check: code, Outcome: passed \| flagged \| failed, Findings)`) |

Rules:

- The diff is the line difference between the current and the corrected text ([team folder editing](../team-folder-editing/README.md#preview-the-pull-request-of-a-change)): a reference corrected is one line removed and one added; a response added is its lines added, nothing removed.
- `Deliverable` is yes only for a contract of the team's repository (`git`) that the team space reaches (`repositories` of `.foundry/config.yaml` and the administrator's binding, `ITeamRepositoryReads`) and of which at least one finding is corrected: only the primary source is changed (E2.4), and Foundry never writes to Microcks. A contract read in Microcks is previewed and its corrected text can be downloaded.
- The branch is `foundry/<file-name stem>-<first eight hexadecimal digits of the SHA-256 of the corrected text>`: the same correction always proposes the same branch, so it opens one pull request at most. Empty when nothing is corrected.
- Title and body are written in the team space's pull request language (`IPullRequestLanguagesGateway`): the title names the file; the body explains each change finding by finding, its line, its rule and version, then the findings not corrected and why (those the body of a pull request has no room for, 65,536 characters, are counted, the corrected ones listed first), then the compatibility of the corrected contract (E1.14), then who asked for it.
- The checks of E1.10 run as before any delivery (zone 5 of the pull request preview, « Checks before opening »): the corrected text is read as the contract of the delivery (OpenAPI still valid, operation keys), the title and body are searched for secrets, never the contract itself, whose example tokens (a jwt.io sample, AWS's documentation key) and `password` properties are the team's own; no APIExamples file leaves with a correction, so none is listed, and the contract is never taken for an unrecognised file. The card shows only for a deliverable correction (a contract read in Microcks is downloaded, never opened as a pull request). The checks that read only APIExamples files have nothing to read and show « Not applicable ». The pull request opens only when no check fails (below).
- Nothing is written anywhere.

Refusals: those of `CorrectContract`.

Observed: `ContractCorrectionPreview.AddedLines`, `.RemovedLines`, `.Diff`, `.Deliverable`, `.Branch`, `.Title`, `.Body`, `.Checks`.

## Open the pull request of the correction

Context: Proposal and decision. Trigger: the person opens the pull request from the preview (« Open PR on GitHub »).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `OpenContractCorrectionPullRequest` | `TeamSpaceId: TeamSpaceId`, `Contract: text`, `Previewed: text` (the `Digest` of the preview the person read), `Author: Reviewer` |
| Then | Query | `CorrectContract` | to Contract governance, again |
| Then | Gateway | `IDeliveryChecks` | the same candidate as the preview; a failed check refuses with `DeliveryBlocked` (HTTP 409, P-I5) |
| Then | Gateway | `IPullRequestForgeGateway` | `Delivery: PullRequestDelivery (Branches: PullRequestBranches (Base: the contract's repository and branch main, Head: the branch of the preview), Change: PullRequestChange (Files: the one corrected file at its path, expecting the base to hold the current text; Description: the title and body of the preview))` |
| Outcome | Read Model | `OpenedPullRequest` | `Address: text`, `Branch: BranchName` |

Rules:

- The base is the repository and branch the contract was read from: the person does not choose another, so the correction lands only on the primary source (E2.4).
- §11 Isolation: the repository must be bound to the team space by an administrator (checked when the contract is read) and allowed by its configuration (`ITeamRepositoryReads`), else `ForgeRepositoryNotFound` before the forge is asked.
- The request must name a digest: else `PreviewDigestMissing` (HTTP 400), a malformed request. The contract is read and corrected again, and its digest, for the same repository, branch and path, must be the one the person previewed: else `ContractCorrectionOutdated` before the forge is asked, so the pull request always holds the patch she read, on the target she read.
- The base must hold the contract as Foundry read it (the same Git blob at its path), else `TeamFolderOutdated` (HTTP 409) and nothing is written, so that lines merged since are never reverted.
- One file, one commit on its own branch; forge rights, branch rules and refusals are those of [pull request delivery](../pull-request-delivery/README.md).
- Event `ContractChangeDelivered`: once the forge opened the pull request, Foundry journals it in the team space's contract changes journal, in the name of the person who opened it, with its address, the file and the change `correction` ([Contract changes](../decision-journal/README.md#record-a-contract-change)); a refused opening journals nothing, and a journal that cannot keep the entry is logged, the opening stands. The pull request stays the record of the correction itself, and its merge changes the contract the next audit reads.

Refusals (none writes anything):

- `ReaderMayNotChange`: the person only reads the team space. HTTP 403 ([roles](../space-roles/README.md)). Any member previews; someone outside the team space is refused both with `NotATeamSpaceMember`.
- `ContractNotInRepository`: the contract was read in Microcks: Foundry changes only the primary source, a repository, through a pull request. HTTP 409.
- `ContractCorrectionOutdated`: the corrected text is no longer the one previewed (the contract or its audit changed since). HTTP 409, « preview it again ».
- `ContractCorrectionEmpty`: no finding of the contract is corrected. HTTP 409.
- Those of `CorrectContract`, of `ITeamRepositoryReads` and of the forge.

Observed: `OpenedPullRequest.Address` and `.Branch`; on the forge, the one file at its path with the corrected text, the commit message (the title), the branch and the pull request; on a refusal, no write sent to the forge.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Read a contract of the team space | #26 (the correction applies to the primary source only) |
| Correct an audited contract | #26 AC-01, AC-02, AC-03 |
| Preview the correction | #26 AC-01 (zone 4 of the Audit mock-up, zones 3 and 5 of the pull request preview); offered only when a finding can be corrected, #1159 AC-04 |
| Open the pull request of the correction | #26 (delivery on the primary source only) |
