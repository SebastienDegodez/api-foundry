# Trusted pipelines

Whoever manages an API authorises the pipeline of a GitHub repository to read its contract, and revokes it. The workflow presents the token
GitHub signs for its run: nobody creates, copies or renews a secret.

Context: [Access](../access.md). PRD: EP-007, principle 7. On Azure DevOps, only the pipeline of an SDK repository is
accepted, for the contract of its SDK ([trusted forges](../trusted-forges/README.md)): it is in the list and is revoked here, but nobody authorises one.

```mermaid
timeline
  title Trusted pipelines
  section Command
    AuthorisePipeline : someone who manages the API names a repository of the team
    RevokePipeline : the same people withdraw it
  section Query
    ReadApiPipelines : a reader of the API in its team reads its pipelines and their journal
    ListTrustedPipelines : an administrator of the instance reads those of every API
    ReadPipelineContract : the pipeline reads the contract in force
  section Read Model
    TrustedPipelines : what the journal of the decisions and the SDK repositories given make of each repository
```

## Read the contract from a pipeline

Trigger: `GET /api/portal/apis/{name}/pipeline-contract`, with the OpenID Connect token of the run. The answer is the YAML text of the version in
force, its server being the mock. [read-contract.yml](read-contract.yml) is a workflow to copy; a test runs its commands as they are written.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ReadPipelineContract` | `Api: ApiName`, `Run: WorkflowRun`: what the token says of the repository (identifier, name) and of the start (reference, event) |
| Reads | Port | `ITrustedPipelinesGateway` | the decisions, read again at each call |
| Reads | Port | `IPipelineSources` | who owns the API and has the repository now; the repository as GitHub knows it now |
| Reads | Port | `IPipelineContracts` | the contract in force |
| Refusal | Exception | `PipelineNotTrusted` (404) | every reason below, in the same words; a person too, whatever their rights |
| Refusal | Exception | `PipelineContractNotInForce` (409) | the pipeline is trusted, the API has no version in force: a version only a pull request proposes is not one |
| Refusal | Exception | `PipelineContractUnreadable`, `PipelineForgeUnavailable`, `TrustedPipelinesUnreadable` (503) | the contract, GitHub or the journal cannot be read now |

A token is accepted when all of this holds:

| What is checked | Against |
| --- | --- |
| signature (RS256), `iss` | the keys the issuer of the GitHub of the instance publishes |
| `aud` | the public address of this Foundry (`publicUrl`): a token made for another instance is worth nothing here |
| `exp`, `nbf` | the time, one minute of tolerance; GitHub decides how long the token lives, a few minutes |
| `repository_id` | the identifier kept when the repository was authorised, for this API |
| `repository` | the name by which GitHub finds the repository: it must have that same identifier and be held by the same account |
| `ref` | the default branch GitHub gives for the repository now |
| `event_name` | `push`, `schedule`, `workflow_dispatch` or `repository_dispatch` |

A token that fails the first three is answered 401.

Rules:

- **In force means merged.** While a pull request proposes a version that Microcks serves for its replays, the pipeline reads the one in force before it.
  The initialisation of an SDK repository follows the same rule.
- **The identifier decides, never the name.** A repository deleted then created again under the same name has another identifier: it reads nothing. A
  repository renamed is followed by its identifier: the name GitHub gives it now is the one that must be attached to the team space, not the former one.
  One transferred to another account reads nothing.
- **A redirection stays on the same GitHub.** GitHub answers a former name by a redirection (301) to the identifier of the repository. Foundry follows
  it on the API of the GitHub of the instance alone; any other address is as no answer.
- **Never a pull request, nor a fork.** A pull request, `pull_request_target` and `workflow_run` are refused: code nobody of the team merged could
  run there. A fork has its own identifier.
- **The authorisation holds as long as the team that gave it holds both.** At each call, the team space must still own the API and still have the
  repository. An API given to another team, by an assignment or by a [claim](../api-claims/README.md) validated, or that lost its owner, and a
  repository detached all close it: the list shows the line « suspended ». Should both come back to that team, it reads again; revoke it to
  prevent that. An API made private to its owner team stays readable by its pipelines: they are that team's.
- **Nothing is asked of GitHub for a repository nobody authorised**, nor for a run whose event or reference is refused.
- **One API.** Another API of the same team needs its own authorisation.
- **An API [deleted from the catalogue](../api-deletion/README.md) has no pipeline.** Its pipelines get the answer of an unknown API, without
  GitHub nor Azure DevOps being asked for the repository, no list nor journal shows them, and nobody authorises nor revokes one. The journal keeps the decisions: once the API is
  restored, the pipelines read again, and one revoked before stays revoked.

## Authorise

Trigger: `POST /api/portal/apis/{name}/trusted-pipelines`, body `{ "repository": "payments-team/acme-payments-docs" }`, zone « Trusted pipelines » of
the tab « SDK » of the API, or of the Administration. The answer is the list of the API.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `AuthorisePipeline` | `Id: RoleDecisionId`, `Access: PipelineAccess`: the API and the repository |
| Reads | Port | `IUserAuthorization`, `IPersonSignedIn` | the right to manage the API in a team that owns it, or to administer the instance; the name of the person |
| Reads | Port | `IPipelineSources` | the team spaces that own the API and have the repository; then the identifiers GitHub gives |
| State change | Journal | `IPipelineTrustJournalGateway.RecordAsync` | `PipelineDecision`: the API, the repository, its identifiers, the team space, who and when |

The refusals, in the order they are decided:

| Refusal | When |
| --- | --- |
| `NotAnInternalUser` (403) | a person of a partner company |
| `WebSignInRequired` (403) | an agent, or an identity that does not come from the web page; a personal token is refused before (`PersonalTokenNotAccepted`), and the token of a pipeline is worth nothing on this route (401) |
| `ApiNotInCatalogue` (404) | the catalogue does not hold the API, or it is private to a team the person does not belong to, an administrator of the instance included |
| `ApiManagementMissing` (403) | a member of a team that owns the API, without the right to manage it: the refusal says whom to ask |
| `PipelinesReserved` (403) | anyone else |
| `PipelineRepositoryNotBound` (422) | the repository is not attached to the team space that owns the API; the message says how an SDK repository is trusted again. **GitHub was not asked**: the answer is the same for a repository that does not exist. |
| `PipelineRepositoryNotReadable` (422), `PipelineForgeUnavailable` (503) | the GitHub App of Foundry is not installed on the repository, or GitHub does not answer |
| `PipelineAlreadyAuthorised` (409) | this repository, under this name or another one, already is for this API |
| `TrustedPipelinesUnreadable` (503) | the journal cannot be read |

A repository renamed since is recorded under the name GitHub gives it now, which must be attached to the team space too.

GitHub is asked while the journal is free, and the authorisation is checked again when it is written: of two people who add the same repository at once,
one does, and the other reads that it is done.

## Revoke

Trigger: `DELETE /api/portal/apis/{name}/trusted-pipelines/{owner}/{repository}` (`RevokePipeline`), or `…/{organization}/{project}/{repository}` on Azure
DevOps, after a confirmation on the page, by those who may authorise. A team that received the API revokes what the former one authorised. A repository that is not in the list answers `PipelineNotAuthorised`
(404). The revocation counts from the next call on, on every replica; it is never dated before the authorisation it withdraws, whatever the clocks of
the replicas say.

## Read the list

| Query | Trigger | Who |
| --- | --- | --- |
| `ReadApiPipelines` | `GET /api/portal/apis/{name}/trusted-pipelines` | who has a right on the API in a team that owns it, or administers the instance; anyone else reads `readable: false` and nothing more, or `ApiNotInCatalogue` (404) for an API they do not see |
| `ListTrustedPipelines` | `GET /api/admin/trusted-pipelines` | an administrator of the instance signed in to the web page; the APIs private to other teams are left out, those the catalogue no longer holds included, and the page says so. Before the first pass of the catalogue, every private API is left out |

Each line has the API, the forge, the repository, who added it and when, whether it holds the SDK, whether it is suspended; the journal has every
decision, the most recent first.

## The SDK repositories

A repository of GitHub or Azure DevOps an administrator gave to hold the SDK of an API ([client generation](../client-generation/README.md#regenerate-an-sdk-repository)) is
in the list from its gift on, and revoked by the same people. Its CI keeps its own two routes and its own rules. Revoked, it is answered
`SdkContractReserved`, and Foundry neither follows a contract for it nor starts it; the regeneration resumes once the repository is given again after
the revocation or, on GitHub alone, added again. An administrator gives it again as the first time; it need not be attached to a team space, nor be empty, and its line then
says who gave it again and when. In a database, that replaces who gave it first; the files keep both. To read the route of this page as well, the repository is added like any other one, though it is already in the list.

## Storage

| Storage | Decisions |
| --- | --- |
| Files | `.access/trusted-pipelines.jsonl`, appended |
| SQLite, PostgreSQL | table `trusted_pipeline_decisions` |

A journal that cannot be read, or that holds one line this version does not understand, trusts nobody, the SDK repositories included: skipping a
revocation would trust its repository again. The log says it once.

## Limits

- Whoever can push on the default branch of the repository can read the contract: protect that branch.
- A workflow of the repository may call a reusable workflow of another one: Foundry looks at the repository of the run, not at `job_workflow_ref`.
- A token already presented is not remembered: it serves until it expires, unless the pipeline is revoked.
- The list does not ask GitHub: it judges « suspended » by the name kept when the repository was added. A repository renamed may read « suspended » while
  its pipeline reads, or the reverse; revoke it and add it under its new name.
- The line of an SDK repository is never « suspended », even if it was also added then detached: its own two routes do not depend on it.
- Without `publicUrl`, a repository can be added, but its pipeline is answered 401: no token can be made for a Foundry that has no address.
- The tab « SDK » does not say, beside the repository of the SDK, that its pipeline is revoked: the zone below does, by its journal.
- On Azure DevOps, whoever manages the API may revoke, but not trust again: that takes an administrator of the instance, who gives the repository again.

## Traceability

| Criterion | PRD | Story |
| --- | --- | --- |
| The pipelines of an API are listed on its page, and those of every API in the Administration, the SDK repositories included | EP-007 | #873 AC-01 |
| A pipeline authorised reads the contract of that API alone, from the default branch of its repository | EP-007, principle 7 | #873 AC-02 |
| Who does not manage the API neither authorises nor revokes; a reader sees the list | EP-007, principle 7 | #873 AC-03 |
| A repository that is not the team's is refused, nothing is kept | EP-007 | #873 AC-04 |
| A revocation counts at the next call, and the journal keeps it | EP-007 | #873 AC-05 |
| The pipeline of an SDK repository of Azure DevOps is in the list and is revoked as the others | EP-007 | #904 |
