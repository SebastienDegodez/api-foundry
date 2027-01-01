import type {
  AdministrationGiven,
  AgentConnection,
  AiEngines,
  AiProviders,
  AiUsage,
  Algorithms,
  ApiChanges,
  ApiGuide,
  ApiGuides,
  ApiSubscriptions,
  ApiPage,
  ApiRecette,
  ApiVisibility,
  ProposedApiContract,
  ArazzoCompletion,
  Visibility,
  AuditOverview,
  EventChannelPage,
  GraphQlOperationPage,
  GraphQlOperations,
  GrpcMethodPage,
  GrpcMethods,
  AuditRules,
  AutomaticMerge,
  BuiltFile,
  Cancellation,
  Catalogue,
  ClientGenerator,
  PartnerClientGenerator,
  PartnerMocks,
  SandboxRepository,
  SdkRepositories,
  CatalogueFilter,
  CatalogueSearch,
  Conformance,
  AgentFinding,
  ContractScore,
  Scoring,
  Contribution,
  ContractAudit,
  ContractChange,
  ConsumerNotices,
  ContractOverview,
  ContractSource,
  ContractSources,
  CorrectionPreview,
  Decisions,
  DeliveredExamples,
  ProposedContract,
  ProposedContracts,
  ContractEvolution,
  ContractEvolutions,
  SentEvolutions,
  DeliveryPreview,
  DictionaryProposals,
  DivergenceFollowUps,
  DivergenceReference,
  FeatureUpload,
  FieldDivergenceList,
  FollowUp,
  GherkinWorkflowSources,
  HarReport,
  ImportedApi,
  ItemKey,
  MaskableParts,
  Messages,
  MockAnswer,
  TrialChanges,
  MyTeamSpaces,
  CreatedPersonalToken,
  ConnectedAgent,
  WaitingAgents,
  AgentsInService,
  AgentHistory,
  JoinableSpaces,
  JoinRequests,
  IdentityProvider,
  IssuedTokens,
  PersonalTokenRequest,
  PersonalTokens,
  MicrocksConnection,
  StorageConnection,
  MicrocksTestProposal,
  MigrationGuidesReview,
  ApiAgentCard,
  ApiCalendar,
  TeamMigrations,
  PartnerApiPage,
  PartnerCatalogue, PartnerChanges,
  PartnerCompanies,
  PartnerCompanyDeclaration,
  PartnerCompanyForm,
  PartnerCompanyImported,
  PartnerMaskMove,
  PartnerOpenings,
  PartnerOperation,
  PartnerPortalAddress,
  PartnerSearch,
  TeamPartnerDecisions,
  PublishedMigrationGuides,
  OpenProposals,
  OpenedPullRequest,
  PathPatterns,
  Proposal,
  ProposalCoverage,
  PullRequestDescription,
  PullRequestTarget,
  PullRequestText,
  RepositoryContracts,
  RepositoryContractsQuery,
  ReviewedProposal,
  ScenarioFileSummary,
  ScenarioProposal,
  ScenarioWorkflowsPreview,
  SettingsChange,
  SetupChoices,
  SpaceSettings,
  TeamFolder,
  TeamFolderChange,
  TeamFolderEdit,
  TeamMemory,
  TeamSettings,
  TeamSetup,
  TeamSkills,
  TrafficBindings,
  TrafficCandidates,
  TrafficContractPreview,
  TrafficCounts,
  TrafficCoverage,
  TrafficListener,
  TrafficWorkflowSources,
  TrafficWorkflowsPreview,
  TokenPolicyChange,
  TokenPolicyJournal,
  TrustedForges,
  TrustedPipelines,
  RoleHolder,
  ApiAssignments,
  ApiClaims,
  ApiClaimStanding,
  ClosedApiClaims,
  ApiDeletions,
  SpaceArchives,
  SpaceRestored,
  SpaceRepositories,
  SpaceRole,
  ApiRight,
  ApiRights,
  ExplainedApiRights,
  SpaceRoles,
  TeamSpaces,
  OtherTeamClaims,
  OtherTeamValidation
} from '../kernel/foundry';

// What the web UI asks of Foundry's HTTP resources: httpFoundryApi implements it, and app/ hands it to each feature as the
// gateway that feature declares.
export interface FoundryApi {
  url(path: string): string;
  messages(): Promise<Messages>;
  // The journal of the team space, or of one proposal.
  decisions(proposalId?: string): Promise<Decisions>;
  contractChanges(): Promise<{ changes: ContractChange[] }>;
  partnerDecisions(): Promise<TeamPartnerDecisions>;
  // The notices to the consumers kept in the team space (FR-303).
  consumerNotices(): Promise<ConsumerNotices>;
  // The delivered examples journal of the team space (FR-104).
  deliveredExamples(): Promise<DeliveredExamples>;
  // The proposed contracts of the team space (FR-107), one whole, and the decision on one: accept or reject.
  proposedContracts(): Promise<ProposedContracts>;
  // The changes agents propose of the contracts of the team's APIs (FR-204).
  contractEvolutions(): Promise<ContractEvolutions>;
  // A person of the team decides once; and what became of those its own agents proposed.
  acceptContractEvolution(id: string): Promise<ContractEvolution>;
  rejectContractEvolution(id: string, reason: string): Promise<ContractEvolution>;
  sentEvolutions(): Promise<SentEvolutions>;
  proposedContract(id: string): Promise<ProposedContract>;
  acceptProposedContract(id: string): Promise<ProposedContract>;
  rejectProposedContract(id: string, reason?: string): Promise<ProposedContract>;
  // The REST APIs, and those of events, of GraphQL and of gRPC too when asked (E1.11).
  microcksApis(everyProtocol?: boolean): Promise<ImportedApi[]>;
  openProposals(): Promise<OpenProposals>;
  trafficCoverage(): Promise<TrafficCoverage>;
  trafficCounts(): Promise<TrafficCounts>;
  proposalCoverage(proposalId: string): Promise<ProposalCoverage>;
  teamSpace(): Promise<TeamSettings>;
  teamSetup(): Promise<TeamSetup>;
  // Counts the contract files the first launch would read; changes nothing.
  repositoryContracts(query: RepositoryContractsQuery): Promise<RepositoryContracts>;
  // Records the choices of the first launch under the caller's name; answers the setup as it now reads.
  setUpTeamSpace(choices: SetupChoices): Promise<TeamSetup>;
  inspectContractFile(file: File): Promise<ContractOverview>;
  inspectImportedContract(name: string, version: string): Promise<ContractOverview>;
  checkScenarioFile(contract: ContractSource, feature: FeatureUpload): Promise<ScenarioFileSummary>;
  // The examples of a contract; regenerateAi asks the AI again about every gap (E1.7, 2nd sentence).
  generate(contract: ContractSource, techniques: string[], regenerateAi: boolean): Promise<Proposal>;
  generateFromScenarios(contract: ContractSource, features: FeatureUpload[]): Promise<ScenarioProposal>;
  proposal(proposalId: string): Promise<ReviewedProposal>;
  automaticMerge(proposalId: string): Promise<AutomaticMerge>;
  acceptItem(proposalId: string, item: ItemKey): Promise<ReviewedProposal>;
  rejectItem(proposalId: string, item: ItemKey, reason: string): Promise<ReviewedProposal>;
  correctItem(proposalId: string, item: ItemKey, path: string, value: string): Promise<ReviewedProposal>;
  // What the contract says of the value typed in the editor of an example; changes nothing.
  validateValue(proposalId: string, item: ItemKey, path: string, value: string): Promise<Conformance>;
  cancelAcceptance(proposalId: string, item: ItemKey): Promise<Cancellation>;
  approve(proposalId: string): Promise<ReviewedProposal>;
  // Where the examples archive of an approved proposal is downloaded.
  archiveUrl(proposalId: string): string;
  trafficBindings(): Promise<TrafficBindings>;
  contractSources(): Promise<ContractSources>;
  trafficListener(): Promise<TrafficListener>;
  trafficCandidates(): Promise<TrafficCandidates>;
  // Opens the candidate examples of an API as a proposal to review.
  openTrafficCandidates(apiName: string, apiVersion: string): Promise<ReviewedProposal>;
  // Posts a HAR file as it is, its bytes unread by the page (E2.17).
  importHar(file: Blob): Promise<HarReport>;
  pathPatterns(): Promise<PathPatterns>;
  // A person confirms or corrects a pattern as listed; both answer the patterns as they now read.
  confirmPathPattern(pattern: string): Promise<PathPatterns>;
  correctPathPattern(pattern: string, corrected: string): Promise<PathPatterns>;
  previewTrafficContract(flow: string): Promise<TrafficContractPreview>;
  // Where the consolidated file is downloaded, as previewed (its digest).
  trafficContractFile(flow: string, digest: string): string;
  deliveryPreview(proposalId: string): Promise<DeliveryPreview>;
  pullRequestDescription(proposalId: string): Promise<PullRequestDescription>;
  // Rewrites the title and body of the pull request; answers the description as it now reads.
  editPullRequestDescription(proposalId: string, text: PullRequestText): Promise<PullRequestDescription>;
  // Approves the proposal when nobody did, then opens the pull request with the reviewed text.
  openPullRequest(proposalId: string, target: PullRequestTarget): Promise<OpenedPullRequest>;
  teamFolder(): Promise<TeamFolder>;
  algorithms(): Promise<Algorithms>;
  auditRules(): Promise<AuditRules>;
  // The audits of the team space: read, or run again on every contract Foundry finds (E1.9).
  auditOverview(): Promise<AuditOverview>;
  runAudit(): Promise<AuditOverview>;
  contractAudit(key: string): Promise<ContractAudit>;
  // Where the SARIF report of an audited contract is downloaded.
  sarifUrl(key: string): string;
  // Where the contract in force of an API is downloaded, as Microcks imported it.
  contractUrl(name: string): string;
  // The corrected contract as a pull request to preview, then that pull request opened onto the primary source of the
  // contract, holding the patch the preview showed (its digest).
  contractCorrection(key: string): Promise<CorrectionPreview>;
  openContractCorrection(key: string, digest: string): Promise<OpenedPullRequest>;
  aiEngines(): Promise<AiEngines>;
  // The catalogue of the portal, as the last pass of its projection kept it, under the filters chosen (FR-101, FR-102).
  catalogue(filter: CatalogueFilter): Promise<Catalogue>;
  // The « Changements » page of an API, by its name, as the last pass of the projection kept it (FR-301, NFR-03).
  apiChanges(name: string): Promise<ApiChanges>;
  // The subscriptions of the teams to an API, and those of the caller's team (FR-303); declare one for the whole API (no
  // operation) or one operation, or withdraw it: both answer the subscriptions again.
  apiSubscriptions(name: string): Promise<ApiSubscriptions>;
  declareSubscription(name: string, operation: string | null): Promise<ApiSubscriptions>;
  withdrawSubscription(name: string, operation: string | null): Promise<ApiSubscriptions>;
  // The page « Connecter un agent » (EP-002-S03): the address of API Foundry MCP, the accesses of an agent the person connects,
  // the tools it exposes; and where the index of the catalogue for agents is read (llms.txt).
  agentConnection(): Promise<AgentConnection>;
  catalogueIndexUrl(): string;
  // The migration guides of its breaking changes (FR-304): the review of the owner team the person belongs to, its
  // acceptance with the explanation corrected and its rejection, each answering the review as it now is, and the guides
  // published for everyone.
  migrationGuideReview(name: string): Promise<MigrationGuidesReview>;
  acceptMigrationGuide(name: string, guide: string, explanation: string): Promise<MigrationGuidesReview>;
  rejectMigrationGuide(name: string, guide: string): Promise<MigrationGuidesReview>;
  publishedMigrationGuides(name: string): Promise<PublishedMigrationGuides>;
  // The « Calendrier » panel of the « Changements » page (EP-003-S10): the new version and since when it is available on
  // the mock, the day until which the old one stays served, and its announcement by the owner team, answering the panel.
  apiCalendar(name: string): Promise<ApiCalendar>;
  announceServiceEnd(name: string, version: string, servedUntil: string): Promise<ApiCalendar>;
  // The teams migrated to the new version (EP-003-S11): the count for everyone, the teams remaining for the owner team only.
  teamMigrations(name: string): Promise<TeamMigrations>;
  // The points of the contract of an API for the agents and for the humans; none without a contract Foundry can score.
  contractScore(name: string): Promise<ContractScore | null>;
  // The guides the owner team wrote for its API, and one of them by its file, its Markdown as written.
  apiGuides(name: string): Promise<ApiGuides>;
  apiGuide(name: string, guide: string): Promise<ApiGuide>;
  // The card of the agent that serves an API, and what its owner team corrects in one that is not published.
  apiAgentCard(name: string): Promise<ApiAgentCard>;
  // Whether these points are those of the last contract; none without a contract to score.
  scoring(name: string): Promise<Scoring | null>;
  restartScoring(name: string): Promise<void>;
  // What Foundry and Microcks add to an API; none when there is nothing to read.
  contribution(name: string): Promise<Contribution | null>;
  // What the contracts of the team space lack for an agent, that their audit does not tell.
  agentFindings(): Promise<AgentFinding[]>;
  // Who may read an API (A5.2): its visibility and the journal of its decisions; the choice of its owner team, answering
  // the visibility as it now is.
  apiVisibility(name: string): Promise<ApiVisibility>;
  chooseVisibility(name: string, visibility: Visibility): Promise<ApiVisibility>;
  apiRecette(name: string): Promise<ApiRecette>;
  declareRecette(name: string, address: string): Promise<ApiRecette>;
  withdrawRecette(name: string): Promise<ApiRecette>;
  // The « Partenaires » tab of the page of an API (FR-601): who it is open to outside, its owner team opening or closing it to
  // a named partner company, each answering the tab as it now is.
  partnerOpenings(name: string): Promise<PartnerOpenings>;
  // Where the mock dedicated to each partner of the API stands (FR-604).
  partnerMocks(name: string): Promise<PartnerMocks>;
  openToPartner(name: string, company: string): Promise<PartnerOpenings>;
  closeToPartner(name: string, company: string): Promise<PartnerOpenings>;
  // Confirms or dismisses the opening the import of the company proposed.
  confirmPartnerOpening(name: string, company: string): Promise<PartnerOpenings>;
  dismissPartnerOpening(name: string, company: string): Promise<PartnerOpenings>;
  // Masks an operation, a field or an example of it from every partner, or lifts the mask (FR-602).
  maskFromPartners(name: string, move: PartnerMaskMove): Promise<PartnerOpenings>;
  // What may still be masked in one of its operations, named by its verb and path.
  maskableParts(name: string, operation: string): Promise<MaskableParts>;
  // The « Portail partenaires » (FR-601): the APIs open to the company of the person, refused to anyone else (NotAPartner).
  partnerCatalogue(): Promise<PartnerCatalogue>;
  // What a term finds in that view, and nowhere else.
  searchPartnerCatalogue(text: string): Promise<PartnerSearch>;
  // The portal at the address of a partner company (FR-603): its sign-in for a person signed out, the portal of one's own
  // company, PageNotFound for any other address.
  partnerPortal(company: string): Promise<PartnerPortalAddress>;
  // One API open to that company; an API not open answers PageNotFound exactly as one that exists nowhere.
  partnerApi(name: string): Promise<PartnerApiPage>;
  // Its breaking changes whose migration guide is published (FR-609, FR-607); PageNotFound in the same cases.
  partnerChanges(name: string): Promise<PartnerChanges>;
  // The generator of the typed clients and the languages a partner is offered (EP-006-S10).
  partnerClientGenerator(): Promise<PartnerClientGenerator>;
  // One operation of an API open to that company, its fields and verified examples; PageNotFound for an operation unknown or
  // of an API not open, exactly as for one that exists nowhere.
  partnerOperation(name: string, operation: string): Promise<PartnerOperation>;
  // Its Markdown for an agent (FR-201), as Foundry writes it, read with the session of the page.
  partnerOperationContext(name: string, operation: string): Promise<string>;
  // The client generator Foundry pins and the packages of its client in each language, the same for every API (EP-004-S02).
  clientGenerator(): Promise<ClientGenerator>;
  // The SDK repositories of an API (EP-007), for its tab « SDK ».
  apiSdkRepositories(name: string): Promise<SdkRepositories>;
  // Its initialisation in a language by its owner team (EP-007): one pull request; answered with its repositories.
  initialiseSdkRepository(name: string, language: string): Promise<SdkRepositories>;
  // The page of an API, and of one of its operations, as the last pass of the projection kept them (FR-103, FR-105, NFR-03).
  apiPage(name: string): Promise<ApiPage>;
  operationPage(name: string, operation: string): Promise<ApiPage>;
  // The channel of one of the operations of an Events API, its messages and its servers (FR-101, FR-103).
  eventChannel(name: string, operation: string): Promise<EventChannelPage>;
  // The queries and mutations of a GraphQL API with their description, then one of them with its arguments, its fields and its call (FR-101, FR-103).
  graphQlOperations(name: string): Promise<GraphQlOperations>;
  graphQlOperation(name: string, operation: string): Promise<GraphQlOperationPage>;
  // The methods of a gRPC service with their description, then one of them with its messages, their fields and its call (FR-101, FR-103).
  grpcMethods(name: string): Promise<GrpcMethods>;
  grpcMethod(name: string, method: string): Promise<GrpcMethodPage>;
  // The context of one of its operations for an agent, its page written in Markdown in the person's language (FR-201, FR-206).
  operationContext(name: string, operation: string): Promise<string>;
  // The trial of a reviewed example of one of its operations on the mock of the API, relayed by Foundry (EP-001-S08): the
  // answer of the mock as it is, or « unreachable » when the mock does not answer.
  tryExample(name: string, operation: string, example: string, changes?: TrialChanges): Promise<MockAnswer | 'unreachable'>;
  // The proposed contract of an API without contract, by its name, as the last pass of the projection kept it (FR-107).
  proposedApiContract(name: string): Promise<ProposedApiContract>;
  // The APIs, operations and fields of the catalogue whose name each word typed starts (FR-106).
  searchCatalogue(text: string): Promise<CatalogueSearch>;
  // Only an administrator reads them.
  aiProviders(): Promise<AiProviders>;
  // Every SDK repository given to Foundry, and the gift of one for an API in a language (EP-007): an administrator only.
  sdkRepositories(): Promise<SdkRepositories>;
  giveSdkRepository(name: string, language: string, given: { forge: string; repository: string }): Promise<SdkRepositories>;
  // Every partner company, and the declaration of one by its identity issuer (FR-603): an administrator only.
  partnerCompanies(): Promise<PartnerCompanies>;
  // The repository whose CI imports the partners' mocks into Microcks (FR-604): an administrator only.
  sandboxRepository(): Promise<SandboxRepository>;
  declareSandboxRepository(repository: string): Promise<SandboxRepository>;
  declarePartnerCompany(company: PartnerCompanyDeclaration): Promise<PartnerCompanies>;
  // The change and the withdrawal of a declared one, named by its slug, as it was read at that revision.
  changePartnerCompany(company: string, form: PartnerCompanyForm): Promise<PartnerCompanies>;
  withdrawPartnerCompany(company: string, revision: string): Promise<PartnerCompanies>;
  // The file of a declared one, and the import of such a file, sent as it is (FR-601).
  exportPartnerCompany(company: string): Promise<BuiltFile>;
  importPartnerCompany(file: Blob): Promise<PartnerCompanyImported>;
  // The team spaces where the person has a role (A2.2), and whether they may change each.
  myTeamSpaces(): Promise<MyTeamSpaces>;
  // The team spaces whose rights the person may read, the roles in one, and each decision on them (A2.2).
  teamSpaces(): Promise<TeamSpaces>;
  // The creation and the name of one, by an administrator of the instance: each answers the team spaces as they now are.
  createTeamSpace(space: string, name: string): Promise<TeamSpaces>;
  renameTeamSpace(space: string, name: string): Promise<TeamSpaces>;
  // The repositories of a team space (A2.8), and one attached to it or detached from it, by an administrator of the instance: each
  // answers them as they now are. A repository of other spaces is refused with their names until « confirmed » gives them, and one whose
  // detachment takes APIs away from partners with these, then with the keys that « confirmed » gives back.
  spaceRepositories(space: string): Promise<SpaceRepositories>;
  attachRepository(space: string, repository: { forge: string; repository: string }, confirmed: string[]): Promise<SpaceRepositories>;
  detachRepository(space: string, repository: { forge: string; repository: string }, confirmed: string[]): Promise<SpaceRepositories>;
  // The team spaces archived (A2.2), one archived and one restored, by an administrator of the instance: each answers them as they now are.
  // A space that owns APIs is refused with their names.
  spaceArchives(): Promise<SpaceArchives>;
  archiveSpace(space: string): Promise<SpaceArchives>;
  restoreSpace(space: string): Promise<SpaceRestored>;
  // The assignments of the APIs to the team spaces (A4.1), one made, or moved to another space, and one withdrawn, by an administrator
  // of the instance: each answers them as they now are. An API open to partner companies is refused with their names until
  // « confirmed » gives the slug of each.
  apiAssignments(): Promise<ApiAssignments>;
  assignApi(api: string, space: string, confirmed: string[]): Promise<ApiAssignments>;
  withdrawApiAssignment(api: string, confirmed: string[]): Promise<ApiAssignments>;
  // The claims of the team spaces on the APIs without owner (A4.5), one validated, which gives the API to its space, and one refused: each
  // answers those left. An API open to partner companies is refused with their names until « confirmed » gives the slug of each.
  apiClaims(): Promise<ApiClaims>;
  validateApiClaim(id: string, confirmed: string[]): Promise<ApiClaims>;
  refuseApiClaim(id: string): Promise<ApiClaims>;
  // The claims of the other teams a person who may change a space validates (A4.6), and one validated, answered with those left; then
  // whether another team validates at all (A4.7), read and decided by an administrator of the instance.
  otherTeamClaims(): Promise<OtherTeamClaims>;
  validateOtherTeamClaim(id: string): Promise<OtherTeamClaims>;
  otherTeamValidation(): Promise<OtherTeamValidation>;
  decideOtherTeamValidation(active: boolean): Promise<OtherTeamValidation>;
  // The APIs deleted from the catalogue (A2.9), one deleted and one restored, by an administrator of the instance: each answers them as they
  // now are. An API partner companies read, or will read again, is refused with their names until « confirmed » gives the slug of each.
  apiDeletions(): Promise<ApiDeletions>;
  deleteApi(api: string, confirmed: string[]): Promise<ApiDeletions>;
  restoreApi(api: string, confirmed: string[]): Promise<ApiDeletions>;
  // The last claim of the team space of the person on an API (A4.4), one made and one taken back, each answered with where it now stands.
  apiClaim(api: string): Promise<ApiClaimStanding>;
  claimApi(api: string): Promise<ApiClaimStanding>;
  withdrawApiClaim(id: string, api: string): Promise<ApiClaimStanding>;
  // The claims on this API that closed with an archived team space of the person (A2.2).
  closedApiClaims(api: string): Promise<ClosedApiClaims>;
  // The organisations of Azure DevOps whose pipelines Foundry trusts (EP-007), one declared by its name and its identifier, once its
  // issuer answered, and one withdrawn, by an administrator of the instance: each answers them as they now are.
  // The identity provider and what it sent of the administrator of the instance who asks (A1.7).
  identityProvider(): Promise<IdentityProvider>;
  trustedForges(): Promise<TrustedForges>;
  declareForge(name: string, organisation: string): Promise<TrustedForges>;
  withdrawForge(organisation: string): Promise<TrustedForges>;
  // The pipelines trusted with the contract of every API (EP-007), for an administrator of the instance, or of one API; then that of a
  // repository of GitHub, « owner/name », authorised for an API or revoked: each answers those of the API as they now are.
  trustedPipelines(): Promise<TrustedPipelines>;
  apiPipelines(name: string): Promise<TrustedPipelines>;
  authorisePipeline(name: string, repository: string): Promise<TrustedPipelines>;
  revokePipeline(name: string, repository: string): Promise<TrustedPipelines>;
  // The personal tokens of the person signed in (A6.1), and one created, answered with the token itself this once (A6.3).
  personalTokens(): Promise<PersonalTokens>;
  createPersonalToken(token: PersonalTokenRequest): Promise<CreatedPersonalToken>;
  // The agents that wait for the person (A6.5), one connected and one refused, then where the browser goes on to.
  waitingAgents(): Promise<WaitingAgents>;
  connectAgent(agent: ConnectedAgent): Promise<void>;
  refuseAgent(client: string): Promise<void>;
  agentSignIn(asked: string): Promise<string>;
  // The agents connected (A6.10), of the person then of the instance; whether one may propose, and one disconnected.
  myAgents(): Promise<AgentsInService>;
  instanceAgents(): Promise<AgentsInService>;
  letAgentPropose(id: string, mayPropose: boolean): Promise<void>;
  // Gives an agent one thing to administer, in place of the one it has, or takes it back (A6.8).
  giveAgentAdministration(id: string, given: AdministrationGiven): Promise<void>;
  withdrawAgentAdministration(id: string): Promise<void>;
  disconnectAgent(id: string): Promise<void>;
  // What an agent did, a page of it, the first by default (A6.11).
  agentHistory(id: string, page: number): Promise<AgentHistory>;
  // The team spaces the person may ask to join, a request made and one taken back (A2.10), each answered with them as they now are.
  joinableSpaces(): Promise<JoinableSpaces>;
  askToJoin(space: string): Promise<JoinableSpaces>;
  withdrawJoinRequest(id: string): Promise<JoinableSpaces>;
  // The requests that wait for an answer of the person (A2.11), one accepted with a role and one refused: each answers those left.
  joinRequests(): Promise<JoinRequests>;
  acceptJoinRequest(id: string, role: SpaceRole): Promise<JoinRequests>;
  refuseJoinRequest(id: string): Promise<JoinRequests>;
  // What the instance allows its personal tokens (A6.2), and a change of what it names alone: each answers the policy and its journal.
  tokenPolicy(): Promise<TokenPolicyJournal>;
  changeTokenPolicy(change: TokenPolicyChange): Promise<TokenPolicyJournal>;
  // The tokens of a team space and those of the instance, for their administrators, and one of them, or of the person, revoked (A6.4).
  spaceTokens(space: string): Promise<IssuedTokens>;
  instanceTokens(): Promise<IssuedTokens>;
  revokePersonalToken(id: string): Promise<void>;
  spaceRoles(space: string): Promise<SpaceRoles>;
  giveRole(space: string, holder: RoleHolder, role: SpaceRole): Promise<SpaceRoles>;
  withdrawRole(space: string, holder: RoleHolder): Promise<SpaceRoles>;
  // The rights given on a single API of a team space, each decision on them, and why each one has their right on it.
  apiRights(space: string): Promise<ApiRights>;
  explainedApiRights(space: string, api: string): Promise<ExplainedApiRights>;
  giveApiRight(space: string, holder: RoleHolder, api: string, right: ApiRight): Promise<ApiRights>;
  withdrawApiRight(space: string, holder: RoleHolder, api: string): Promise<ApiRights>;
  aiUsage(): Promise<AiUsage>;
  teamMemory(): Promise<TeamMemory>;
  // Discards a learned value for good; answers the memory as it now reads.
  discardLearnedValue(field: string, value: string): Promise<TeamMemory>;
  dictionaryProposals(): Promise<DictionaryProposals>;
  discardObservedValue(field: string, value: string): Promise<DictionaryProposals>;
  teamSkills(): Promise<TeamSkills>;
  spaceSettings(): Promise<SpaceSettings>;
  // Asked on its own: an unreachable Microcks is a state, never a refusal.
  microcksConnection(): Promise<MicrocksConnection>;
  // Asked on its own too: a database that does not answer is a state, never a refusal.
  storageConnection(): Promise<StorageConnection>;
  divergenceFollowUps(): Promise<DivergenceFollowUps>;
  // The field-level divergences of the contracts (E2.9, E2.11).
  fieldDivergences(): Promise<FieldDivergenceList>;
  // The person's choice about one divergence, journaled under her name: « contract-outdated », « implementation-suspect » or
  // « rule-ignored ». Answers the follow-up as it now reads.
  decideDivergence(divergence: DivergenceReference, choice: string): Promise<FollowUp>;
  // The Microcks test of an operation, proposed; nothing runs.
  divergenceTestProposal(apiName: string, apiVersion: string, operation: string): Promise<MicrocksTestProposal>;
  // The minimal update of a contract to its traffic as the pull request it would open, then that pull request opened holding
  // the patch the preview showed (its digest).
  divergenceContractUpdate(apiName: string, apiVersion: string): Promise<CorrectionPreview>;
  openDivergenceContractUpdate(preview: Pick<CorrectionPreview, 'apiName' | 'apiVersion' | 'digest'>): Promise<OpenedPullRequest>;
  // The pull request on .foundry/config.yaml the changed settings would open; nothing is written.
  previewSpaceSettings(change: SettingsChange): Promise<TeamFolderChange>;
  openSpaceSettings(change: SettingsChange, target: PullRequestTarget): Promise<OpenedPullRequest>;
  // The pull request a change of the team folder would open; nothing is written.
  previewTeamFolderChange(edit: TeamFolderEdit): Promise<TeamFolderChange>;
  // Opens that pull request onto the repository and base branch given.
  openTeamFolderChange(edit: TeamFolderEdit, target: PullRequestTarget): Promise<OpenedPullRequest>;
  // The workflows Foundry builds from the contract and the feature files, from the traffic, or from an existing Arazzo
  // document (E3.1 to E3.8); nothing is written. The last creates the proposal of the new examples when there are some.
  previewScenarioWorkflows(sources: GherkinWorkflowSources): Promise<ScenarioWorkflowsPreview>;
  previewTrafficWorkflows(sources: TrafficWorkflowSources): Promise<TrafficWorkflowsPreview>;
  completeArazzo(contract: File, arazzo: File): Promise<ArazzoCompletion>;
  // The file of a workflow, or the contract with its links, as previewed (its digest): Foundry builds it again and refuses
  // one that changed.
  scenarioWorkflowFile(sources: GherkinWorkflowSources, workflowId: string, digest: string): Promise<BuiltFile>;
  contractLinksFile(sources: GherkinWorkflowSources, digest: string): Promise<BuiltFile>;
  trafficWorkflowFile(sources: TrafficWorkflowSources, workflowId: string, digest: string): Promise<BuiltFile>;
}
