# Divergence follow-up

A divergence between a contract and its traffic calls for a follow-up, and only a person of the team that owns the API, or of any team for a common one, gives it (principle 1, §11 Isolation). She decides who is right: the contract is outdated, and Foundry proposes the minimal patch that brings it in line with what the traffic shows, as a pull request she reviews and opens; or the implementation looks wrong, and Foundry proposes to run the Microcks test of the operation, the contract left as it is (E2.10). She may also ignore a rule for an API. Every decision is journaled with its author. Each team chooses how divergences are followed up, for every API or for one: alert and pull request, pull request only, or alert then pull request by hand, the default (E2.10, §14); and how each rule is treated, ignored, signalled or requiring a decision (E2.6). The update of a contract touches its documented operations only, or also adds the operations observed and not documented (E2.13). Foundry never fails the application's pipeline: a follow-up is an alert or nothing (E2.6), and nothing runs against the implementation (principle 7).

Contexts: [Test design](../design.md) (the decisions, the follow-ups, the test proposal, what an outdated contract departs from), [Contract governance](../contract.md) (the update of the contract), [Proposal and decision](../proposal.md) (the preview and the pull request), [Team context](../teamcontext.md) (the settings, read from the team folder). Tactical design: [design.md](../../../architecture/design.md) § Divergence follow-up, [contract.md](../../../architecture/contract.md) § Corrections, [proposal.md](../../../architecture/proposal.md) § Contract corrections. PRD: E2.6, E2.10, E2.13, §10, §14 (Écarts), principles 1, 5 and 7, §11 Isolation, §11 Audit, §11 Données, §19 (Divergence detail, zone 5; Settings, zone 2). Input: [Field divergences](../field-divergences/README.md); in the « add the new operations » mode, the undocumented operations of [Contract traffic coverage](../contract-traffic-coverage/README.md).

```mermaid
timeline
  title Divergence follow-up
  section Command
    DecideDivergence : a person judges one divergence, or ignores its rule for the API
    OpenContractUpdatePullRequest : opens the pull request of the updated contract
  section Event
    DivergenceDecided : journaled in the team space's divergence decisions
    ContractChangeDelivered : the pull request of the update, journaled in the team space's contract changes
  section Query
    ListDivergenceFollowUps : the follow-up of each divergence, by the team's settings and decisions
    ProposeMicrocksTest : the Microcks test to run for an operation judged suspect
    RetrieveContractDepartures : what an outdated contract departs from
    UpdateContractToTraffic : the minimal patch of the contract
    PreviewContractUpdate : the pull request the update would open
  section Read Model
    DivergenceFollowUps : Contract vs traffic zone 3, Settings zone 2
    MicrocksTestProposal : Divergence detail zone 5
    ContractCorrectionPreview : Divergence detail zone 5, then the pull request preview
```

## Read the divergence settings of a team space

Context: Test design, reading the team folder through its gateway. Trigger: every query and command below.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Reads | Gateway | `ITeamDivergenceSettingsGateway` | the block `divergences` of `.foundry/config.yaml` |
| Outcome | Value | `DivergenceHandling` | `Modes: DivergenceModes` (the team's mode, one per API it overrides), `Policy: DivergencePolicy` (`RuleTreatments`, `ContractUpdateMode`) |

```yaml
divergences:
  mode: alert-pr-on-demand        # alert-and-pr | pr-only
  update: documented-only         # add-new
  rules:
    header-not-declared: ignore   # signal | require-decision
  apis:
    - api: API Pastry
      version: "2.0"
      mode: alert-and-pr
```

Rules (E2.6, E2.10, E2.13, §10, §14):

- Mode: `alert-pr-on-demand` (« Alert, PR on demand », the default), `alert-and-pr` (« Alert and PR »), `pr-only` (« PR only »). An API listed under `apis` with its name and version takes its own mode; any other API, the team's.
- Update: `documented-only` (the default) or `add-new`.
- Treatment of a rule of the catalogue of `diff.classifier v1`: `ignore`, `signal` or `require-decision`; a rule not set requires a decision when its level is `error`, and is signalled otherwise.
- A team space without a `config.yaml` of its own (absent, or linked outside its folder), a missing key, an unknown value, a rule or a mode Foundry does not know, an override without name or version: the default for that key, never a refusal. At most 100 overrides and 64 rules are read; the others are ignored.

## Decide who is right

Context: Test design. Trigger: a person picks « The contract is outdated » or « The implementation looks wrong » for one divergence, or « Ignore this rule » (Divergence detail, zone 5).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `DecideDivergence` (`Foundry.Application.Design`) | `TeamSpaceId`, `Divergence: DivergenceId` (the listed divergence's reference: `ApiName`, `ApiVersion`, `Operation`, `Part`, `Location`, `Field`, `Rule`; read as a `DivergenceSubject`: `Api: ApiIdentity`, `Operation: OperationKey`, `Key: DivergenceKey` — part, location, field, rule), `Choice: contract-outdated \| implementation-suspect \| rule-ignored`, `Decider` |
| Reads | Query | `FieldDivergenceLists` (through `ITrafficDesignSources`, with the settings and the journal) | the divergence must be one the team space sees now |
| State change | Domain Event | `DivergenceDecided` | `Verdict: DivergenceVerdict` (`Subject`, `Choice`), `Stamp: DivergenceStamp` (`Decider`, `DecidedAt`) |
| Outcome | Read Model | `FollowUpView`, read again through the query `ReadDivergenceFollowUp` (`ReadDivergenceFollowUpQuery`: `TeamSpaceId`, `Divergence: DivergenceId`) | the follow-up of that divergence once decided (below); the command answers nothing; the query refuses (`DivergenceNotFound`) a divergence the team space does not see |

Rules (E2.10, principle 1, §11 Isolation, §11 Audit):

- Only a divergence `FieldDivergenceLists` lists for the team space now can be decided: it lists only the APIs the owner admits (the team's own and common ones), so another team's API answers `DivergenceNotFound`, the same answer as for a divergence that no longer shows.
- `contract-outdated` and `implementation-suspect` judge this divergence; a later choice on it replaces the former. `rule-ignored` ignores the divergence's rule for its API, every operation of it, while that subject's last choice stays `rule-ignored`.
- A decision that repeats the last choice on the same divergence changes nothing and is not journaled.
- The journal of a team space holds at most 10 000 decisions by default (`foundry.divergences.most-decisions` on the .NET host): the next one is refused with `DivergenceDecisionsFull`, nothing written, and the journal is read up to that bound.
- The repeat and the limit are checked on the journal as it holds when the decision is appended, under its lock: two requests deciding at once never keep a decision twice nor go past the limit.
- The journal holds names only: the API, the operation as the contract writes it, the part, location and field as the divergence lists them (never a value-like name, `ObservedName`), the rule, the choice, the decider and the time. No observed value is ever journaled.

Refusals (none writes anything): `TrafficChangeMissing` for a reader of the team space and `NotATeamSpaceMember` for someone outside it (HTTP 403, checked first, [roles](../space-roles/README.md)), `DivergenceChoiceUnknown` (HTTP 400), `DivergenceNotFound` (HTTP 404), `DivergenceDecisionsFull` (HTTP 409).

Observed: `DivergenceDecided` in the journal; `FollowUpView.Choice`, `.Decider`.

## List the follow-up of each divergence

Context: Test design. Trigger: the person opens the Contract vs traffic screen (zone 3), a divergence's detail (zone 5) or the Settings screen (zone 2).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListDivergenceFollowUps` | `TeamSpaceId` (the follow-up of each divergence; `ReadDivergenceFollowUp` reads one, with the same listing, settings and decisions) |
| Reads | Query, Gateway | `ITrafficDesignSources` (the reads `FieldDivergenceLists` lists from), `ITeamDivergenceSettingsGateway`, `IDivergenceDecisionJournalGateway` | |
| Outcome | Read Model | `DivergenceFollowUps` | `Mode`, `Update`, `Rules: list of (Rule, Treatment)`, `Apis: list of (ApiName, ApiVersion, Mode)` (the overrides), `FollowUps: list of FollowUpView`, `Alerts: count` |
| | | `FollowUpView` | `ApiName`, `ApiVersion`, `Operation`, `Part`, `Location`, `Field`, `Rule`, `Treatment: ignore \| signal \| require-decision`, `Alert: yes/no`, `PullRequest: none \| on-demand \| with-alert \| only`, `AwaitsDecision: yes/no`, `Choice: none \| contract-outdated \| implementation-suspect \| rule-ignored`, `Decider?`, `DecidedAt?` |

Rules (E2.6, E2.10):

- One follow-up per divergence `FieldDivergenceLists` lists from `ITrafficDesignSources`, in its order: only the team's own and common APIs (§11 Isolation).
- Treatment: `ignore` when the rule is set so, or ignored for that API by a decision; the rule's treatment otherwise.
- An ignored divergence raises no alert and no pull request. Otherwise its API's mode decides: `alert-pr-on-demand` — an alert, the pull request on demand, once a person judged the contract outdated; `alert-and-pr` — an alert, the pull request proposed with it; `pr-only` — no alert, the pull request proposed.
- `AwaitsDecision`: the treatment requires a decision and no person judged the divergence yet.
- `Alerts`: the divergences with an alert. Each new divergence the traffic shows gets its alert when it is first listed: they are computed when read, as the divergences are.
- Foundry never fails a pipeline: a follow-up is an alert, a pull request proposed, or nothing; no outcome blocks, no exit code changes, no event leaves Foundry. The pull request a person opens to update a contract is journaled in the team space's contract changes, as `update` ([Contract changes](../decision-journal/README.md#record-a-contract-change)). Foundry never opens a pull request by itself: a person opens it from its preview (principle 1).

Observed: `DivergenceFollowUps.Alerts`, `.FollowUps[].Alert`, `.PullRequest`, `.Treatment`, `.AwaitsDecision`; no write sent to the forge.

## Propose the Microcks test of a suspect operation

Context: Test design. Trigger: the person judged the implementation suspect (Divergence detail, zone 5).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ProposeMicrocksTest` | `TeamSpaceId`, `Api: ApiIdentity`, `Operation: OperationKey` |
| Reads | Query | `FieldDivergenceLists` (the traffic and the contracts, read through `ITrafficDesignSources`, the reads of the listing) | the operation must diverge in an API the team space sees |
| Reads | Gateway | `IMicrocksServicesGateway` | the identifier Microcks gives the service of that API (`GET /api/services`, read only) |
| Outcome | Read Model | `MicrocksTestProposal` | `ApiName`, `ApiVersion`, `Operation`, `Service: text`, `Address: text` (Microcks' test launcher for that service), `ContractChanged: no` |

Rules (E2.10, principles 5 and 7):

- Foundry proposes, never runs: the address opens Microcks' test launcher for that service (`/tests/create?service=<id>`, a path of the Microcks console Foundry is a module of, or of `foundry.microcks.console-url` when Foundry runs on its own), the operation named for the person to pick; Microcks runs the test against the implementation, Foundry triggers nothing.
- The contract is left as it is: the proposal names its version (`1.3.0`), and no update, preview or pull request is prepared.
- Refusals: `DivergenceNotFound` (HTTP 404) when the operation does not diverge in an API the team space sees; `MicrocksServiceNotFound` (HTTP 404) when Microcks holds no such REST API (a contract read only in the repository); `MicrocksUnavailable` (HTTP 503).

Observed: `MicrocksTestProposal.Service` equal to the service identifier Microcks answers; `.Address`; `.ContractChanged`.

## Tell what an outdated contract departs from

Context: Test design. Trigger: Contract governance, through `RetrieveContractDepartures` (`Foundry.Application.Design`), before it updates a contract.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `RetrieveContractDepartures` | `TeamSpaceId`, `Api: ApiIdentity` |
| Reads | Query | `ITrafficDesignSources` (through `FieldDivergenceLists`), `ListDivergenceFollowUps` | the divergences of that API and their follow-up |
| Reads | Read as data | `IContractCoverageSources` (`ContractCoverage`, the static measure behind `MeasureContractCoverage`, not that query) | only in the `add-new` mode, and only with at least one divergence that departs: the operations of that API's bound flows the contract does not document, on a path pattern a person confirmed or corrected (never one only proposed) |
| Outcome | Read Model | `IContractDepartures` | `Source`, `Artifact`, `Update`, `Departures: list of (Operation, Part, Location, Field, Rule, Values: list of JSON text)`, `Additions: list of (Method, Pattern, Parameters, Response)` |

Rules (E2.10, E2.13):

- A divergence departs from the contract when a person judged the contract outdated on it; in the `alert-and-pr` and `pr-only` modes, also when nobody judged it yet (the pull request is proposed without a judgement: the traffic becomes the contract). Never when it is ignored or judged `implementation-suspect`.
- `Values`: those the divergence names only (scalar, at most 64 characters, no secret shape, no credential field: [field divergences](../field-divergences/README.md)); a withheld value never leaves Test design.
- `Additions`: none in the `documented-only` mode; in the `add-new` mode, each undocumented operation that coverage lists for the API, at most 100, with its path parameters and the status most of its calls got.
- Refusal: `DivergenceNotFound` (HTTP 404) when the API has no divergence the team space sees (its contract is located by the source and artifact its divergences were read from).

## Update the contract to its traffic

Context: Contract governance. Trigger: Proposal and decision, through the published queries of `Foundry.Application.ContractAudits.Published`, when a person asks for the pull request of an outdated contract.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `UpdateContractToTraffic` | `TeamSpaceId`, `Api: ApiIdentity` |
| Reads | Query, Port | `RetrieveContractDepartures`; `ITeamContracts`, `IImportedContractTexts` | what it departs from; the contract as its source holds it now |
| Then | Gateway | `IContractEditor` | the edits `TrafficCorrector` decides |
| Outcome | Read Model | `ContractCorrection` (unchanged) | `Corrections: list of FindingCorrectionView` — one per departure and per addition: `Rule`, `Citation: diff.classifier v1`, `Arguments` (the field, the values), `Site` (the operation), `Outcome`, `Correction` |

Rules (E2.10, E2.13, E1.15):

- `value-outside-enum`: the values the divergence names are added at the end of the field's `enum`, written as YAML writes them (`SHIPPED`; quoted when they would read otherwise); none named: `values-withheld`.
- `required-field-absent`: the field leaves its object's `required` list.
- `status-not-declared`: the status is added to the operation's responses, « Observed response ».
- An addition (`add-new`): the path item, or the method under an existing path, with each path parameter a required `string` and one response, its status, « Observed response ».
- Every other rule is `rule-not-corrected`: a type, a bound, an undeclared header or property cannot be told from traffic alone without guessing.
- The place is found from the operation down the schemas the contract declares, following its local `$ref` (`#/components/…`), at most 16 of them and 16 levels; a place written in flow style on several lines, through an alias, in a JSON contract, or not found is `layout-not-supported`. A one-line flow list (`enum: [PENDING, PAID]`, `required: [id, email]`) is edited inside its brackets. Every other line stays byte for byte, as for an audit correction.
- Only the operations the contract documents change in the `documented-only` mode: no path, method or response of an undocumented operation is written.
- The API must be the team's own or common: the divergences of another team's API are never shown, so its update is refused before the contract is read (`DivergenceNotFound`). Nothing is written, nothing is recorded.

Refusals: those of `RetrieveContractDepartures` and of reading the contract through its ports (`ContractNoLongerFound`, `MicrocksUnavailable`, `ContractNotReadable`).

## Preview and open the pull request of the update

Context: Proposal and decision. Trigger: « Create PR on git » (Divergence detail, zone 5), then « Open PR » in the preview.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `PreviewContractUpdate` | `TeamSpaceId`, `Api: ApiIdentity`, `Author: Reviewer` |
| Trigger | Command | `OpenContractUpdatePullRequest` | `TeamSpaceId`, `Api: ApiIdentity`, `Previewed: digest`, `Author: Reviewer` |
| Then | Query | `UpdateContractToTraffic` | to Contract governance |
| Then | Gateway | `IDeliveryChecks`, `IPullRequestForgeGateway` | as for a contract correction |
| State change | Domain Event | `ContractChangeDelivered` | as for a contract correction, with the change `update` |
| Outcome | Read Model | `ContractCorrectionPreview`, `OpenedPullRequest` (unchanged) | |

Rules: those of [contract correction](../contract-correction/README.md#preview-the-correction), the update in place of the audit: the same diff, compatibility, checks, digest, branch `foundry/<file stem>-<eight hexadecimal digits>`, primary source only, base holding the contract as read. The title names the file updated to its traffic; the body explains each change, the departures left and why, the compatibility, then who asked. Refusals: `ContractNotInRepository`, `ContractCorrectionOutdated`, `ContractCorrectionEmpty`, `DeliveryBlocked`, `ForgeRepositoryNotFound`, `TeamFolderOutdated`, and those of the forge.

Observed: `ContractCorrectionPreview.Diff` (`+      - SHIPPED`), `.Corrections`, `.Deliverable`; on the forge, the one file at its path.

Divergence detail zone 5 (§19): « Who is right? », the divergence of the operation it applies to, « The contract is outdated — Propose a contract update as a PR » and « The implementation looks wrong — Run the Microcks test for this operation; the contract stays as is », « Create PR on git » (or « Propose the Microcks test ») and « Ignore this rule ». Settings zone 2: « Divergence handling », the three modes with the team's checked, the overrides per API, the update mode and the treatment of each rule, read from the team folder. Contract vs traffic zone 3: each divergence's follow-up (« Alert · PR on demand », « Decision required », « Ignored »).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Read the divergence settings of a team space | #43 AC-01, AC-02 (the update mode), AC-04 (the mode, a rule set to ignore); zone 2 of the Settings mock-up |
| Decide who is right | #43 AC-01, AC-03 (the choice traced in the journal); zone 5 of the Divergence mock-up |
| List the follow-up of each divergence | #43 AC-04 (one alert per divergence not ignored, no pull request, no pipeline failure) |
| Propose the Microcks test of a suspect operation | #43 AC-03 |
| Tell what an outdated contract departs from | #43 AC-01 (documented operations only), AC-02 (the new operation added) |
| Update the contract to its traffic | #43 AC-01, AC-02 |
| Preview and open the pull request of the update | #43 AC-01 |
