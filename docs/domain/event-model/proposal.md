# Event model — Proposal and decision

Context: Proposal and decision (`proposal`, Supporting). Tactical design: [docs/architecture/proposal.md](../../architecture/proposal.md).
Every output of Foundry goes through a `Proposal`; nothing leaves before a person approves it (E1.5).

The detailed behaviour lives in one folder per feature:

| Feature | Commands and queries of this context | Events | PRD |
| --- | --- | --- | --- |
| [Proposal review](proposal-review/README.md) | `SubmitProposal` (from Test design), `AcceptItem`, `RejectItem`, `CorrectItem`, `ValidateEditedValue` (Query), `ApproveProposal`, `RetrieveProposal` (Query), `DownloadExamplesArchive` (Query) | `ProposalSubmitted`, `ProposalItemDecided`, `ProposalApproved` | E1.5, E1.10, E1.13, E5.1, E5.4, E5.5 |
| [Decision journal](decision-journal/README.md) | `AcceptItem`, `RejectItem`, `CorrectItem` (journaled), `ListDecisions` (Query) | `ProposalItemDecided` | E1.13, §11 Audit |
| [Pull request description](pull-request-description/README.md) | `PreparePullRequestDescription` (Query), `EditPullRequestDescription` | `PullRequestDescriptionEdited` | E1.10, E1.20, E1.21, §11 Langues |
| [Delivery preview and checks](delivery-preview/README.md) | `PreviewDelivery` (Query), `CheckDelivery` (Query, open host service); `ApproveProposal` refused with `DeliveryBlocked` | none | E1.10 |
| [Pull request delivery](pull-request-delivery/README.md) | `OpenPullRequest` (approves first when needed, refused with `DeliveryBlocked`, `ForgePermissionMissing`) | `ProposalApproved` | E1.5, E1.10 |
| [Team folder editing](team-folder-editing/README.md) | `PreviewTeamFolderChange` (Query), `OpenTeamFolderPullRequest` (refused with `TeamFolderUnchanged` and the refusals of Team context and of the forge) | none | E5.3 |
| [Contract compatibility](contract-compatibility/README.md) | `PreviewContractCorrection` (Query), which carries the compatibility of the corrected contract | none | E1.14 |
| [Contract correction](contract-correction/README.md) | `PreviewContractCorrection` (Query), `OpenContractCorrectionPullRequest` (refused with `ContractNotInRepository`, `ContractCorrectionOutdated`, `ContractCorrectionEmpty` and the refusals of the forge) | none | E1.9, E1.15, E2.4 |
| [Divergence follow-up](divergence-follow-up/README.md) | `PreviewContractUpdate` (Query), `OpenContractUpdatePullRequest` (refused as `OpenContractCorrectionPullRequest`): the pull request of a contract judged outdated by its traffic | none | E2.10, E2.13 |
| [Pipeline generation](pipeline-generation/README.md) | `ReportOperationCoverage` (Query), `ExportDelivery` (Query, refused with `DeliveryBlocked`) | none | E1.6, E1.10 |
| [Coverage by operation and technique](coverage/README.md) | `RetrieveSourceContract` (Query), `ReportOperationCoverage` (Query), `ReportScenarioTraces` (Query) | none | E5.2 |
| [Resource lifecycle](resource-lifecycle/README.md) | none of its own: the items of the technique `state-transitions` and the workflows of each path go through the unchanged `SubmitProposal`, `PreviewScenarioWorkflows` and `DownloadScenarioWorkflow`; the coverage of a proposal adds the transitions Test design reports (`ReportTransitionCoverage`) | none | E3.5, E5.2 |
| [Foundry inside Microcks](microcks-integration/README.md) | `SummarizeOpenProposals` (Query) | none | E5.6 |
| [Traffic reception](traffic-reception/README.md) | `SubmitProposal` (from Test design): the candidate examples of observed traffic, for an API of the team's bound repository | `ProposalSubmitted` | E2.3, E2.7 |
| [Traffic deduplication](traffic-deduplication/README.md) | `SubmitProposal` (from Test design): one item per class of observed calls, `ReviewItemDraft.ObservedCalls`; `RetrieveProposal` shows them as `RepresentedCalls` | `ProposalSubmitted` | E2.16 |
| [Unstable and masked fields](unstable-and-masked-fields/README.md) | `SubmitProposal` (from Test design): traffic items whose values cite `microcks expression` or a rank of §9, and the note `MaskedValueToComplete` | `ProposalSubmitted` | E2.14, E2.15 |
| [Contract from traffic](contract-from-traffic/README.md) | `PreviewTrafficContract` (Query: the consolidated document, its digest and the checks of E1.10), `DownloadTrafficContract` (Query: the file, only with the digest previewed and no failed check); refusals `TrafficContractOutdated`, `TrafficContractEmpty`, `DeliveryBlocked` | none | E2.4, E1.10 |
| [Workflows from Gherkin scenarios](scenario-workflows/README.md) | `PreviewScenarioWorkflows` (Query: each built workflow, its file, its digest and the checks of E1.10, with the new format check `arazzo-1.1`; the links deduced from traffic proposed to the contract), `DownloadScenarioWorkflow` (Query: the file, only with the digest previewed and no failed check), `DownloadContractLinks` (Query: the patched contract, only as previewed); refusals `ScenarioWorkflowOutdated`, `DeliveryBlocked`, `ContractLinksOutdated` | none | E3.3, E3.7, E1.10 |
| [Workflows from correlated traffic](traffic-workflows/README.md) | `PreviewTrafficWorkflows` (Query: each built workflow from traffic, its file, its digest and the checks of E1.10), `DownloadTrafficWorkflow` (Query: the file, only with the digest previewed and no failed check); refusals `ScenarioWorkflowOutdated`, `DeliveryBlocked` | none | E3.1, E3.3, E1.10 |
| [Team memory](team-memory/README.md) | `CorrectItem` teaches Team context the corrected value (`RememberCorrection`); `PreviewTeamFolderChange`, `OpenTeamFolderPullRequest` with the edit `MemoryPromotion` (a learned value added to `.foundry/memory/`), the no-secret check of E1.10 on every team folder change; refusals `LearnedValueNotFound`, `MemoryFileNotReadable`, `DeliveryBlocked` | none | E4.2, E1.10, principle 1 |
| [Dictionary values from traffic](traffic-dictionary-values/README.md) | `PreviewTeamFolderChange`, `OpenTeamFolderPullRequest` with the edit `DictionaryAddition` (a value observed in traffic added to its dictionary of `.foundry/dictionaries/`), after Test design found it proposed; the no-secret check of E1.10 | none | E4.7, E1.10, principle 1 |

Features that add fields to `SubmitProposal` and `ProposalReview` (additions only, no new command or event): [declared errors](declared-errors/README.md) (notices), [boundary values and partitions](boundary-values-and-partitions/README.md) (algorithm, coverage report), [value resolution](value-resolution/README.md) (values and notes), [Gherkin scenarios](gherkin-scenarios/README.md) (scenario), [team dictionaries](team-dictionaries/README.md) (proposal notes).

Absent proposal: every command and query on a proposal returns `ProposalNotFound` when no proposal has that `ProposalId` in that `TeamSpaceId`; `ListDecisions` reads the journal, not the proposal, and answers no entry instead.
