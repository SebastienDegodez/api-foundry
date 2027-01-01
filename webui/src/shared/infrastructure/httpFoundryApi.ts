import {
  type AiEngines,
  type AiProviders,
  type AiUsage,
  type ArazzoCompletion,
  type Algorithms,
  type ApiChanges,
  type ApiGuide,
  type ApiGuides,
  type ApiSubscriptions,
  type ApiPage,
  type EventChannelPage,
  type GraphQlOperationPage,
  type GraphQlOperations,
  type GrpcMethodPage,
  type GrpcMethods,
  type ApiRecette,
  type ApiVisibility,
  type AgentFinding,
  type ContractScore,
  type Scoring,
  type Contribution,
  type ProposedApiContract,
  type AuditOverview,
  type AuditRules,
  type AutomaticMerge,
  type BuiltFile,
  type Cancellation,
  type Catalogue,
  type CatalogueSearch,
  type ContractChange,
  type ConsumerNotices,
  type ContractAudit,
  type ContractSources,
  type Conformance,
  type ContractOverview,
  type ContractSource,
  type CorrectionPreview,
  type DeliveryPreview,
  type DivergenceFollowUps,
  type FeatureUpload,
  type FieldDivergenceList,
  type FollowUp,
  type MicrocksTestProposal,
  type MigrationGuidesReview,
  type ApiAgentCard,
  type ApiCalendar,
  type PartnerApiPage,
  type PartnerCatalogue, PartnerChanges,
  type PartnerCompanies,
  type PartnerCompanyImported,
  type PartnerMocks,
  type PartnerOpenings,
  type PartnerOperation,
  type PartnerPortalAddress,
  type PartnerSearch,
  type TeamMigrations,
  type ClientGenerator,
  type PartnerClientGenerator,
  type SandboxRepository,
  type SdkRepositories,
  type PublishedMigrationGuides,
  type DictionaryProposals,
  type Decisions,
  type DeliveredExamples,
  type ProposedContract,
  type ProposedContracts,
  type ContractEvolution,
  type ContractEvolutions,
  type SentEvolutions,
  type GherkinWorkflowSources,
  type HarReport,
  type ImportedApi,
  type ItemKey,
  type MicrocksConnection,
  type StorageConnection,
  type MaskableParts,
  type Messages,
  type MockAnswer,
  type TrialChanges,
  type MyTeamSpaces,
  type CreatedPersonalToken,
  type AgentConnection,
  type WaitingAgents,
  type AgentsInService,
  type AgentHistory,
  type JoinableSpaces,
  type JoinRequests,
  type IdentityProvider,
  type IssuedTokens,
  type PersonalTokens,
  type TokenPolicyJournal,
  type OpenedPullRequest,
  type OpenProposals,
  type PathPatterns,
  type Proposal,
  type ProposalCoverage,
  type PullRequestDescription,
  type PullRequestTarget,
  type PullRequestText,
  type RepositoryContracts,
  type ReviewedProposal,
  type ScenarioFileSummary,
  type ScenarioProposal,
  type ScenarioWorkflowsPreview,
  type SettingsChange,
  type SetupChoices,
  type ApiAssignments,
  type ApiClaims,
  type ApiClaimStanding,
  type ClosedApiClaims,
  type OtherTeamClaims,
  type OtherTeamValidation,
  type ApiDeletions,
  type ApiRights,
  type ExplainedApiRights,
  type SpaceArchives,
  type SpaceRestored,
  type SpaceRepositories,
  type SpaceRoles,
  type SpaceSettings,
  type TeamFolder,
  type TeamFolderChange,
  type TeamFolderEdit,
  type TeamMemory,
  type TeamPartnerDecisions,
  type TeamSkills,
  type TeamSpaces,
  type TeamSettings,
  type TeamSetup,
  type TrafficBindings,
  type TrafficCandidates,
  type TrafficContractPreview,
  type TrafficCounts,
  type TrafficCoverage,
  type TrafficListener,
  type TrafficWorkflowSources,
  type TrafficWorkflowsPreview,
  type TrustedForges,
  type TrustedPipelines
} from '../kernel/foundry';
import type { FoundryApi } from './FoundryApi';
import { fileName } from './download';
import { refusalOf } from './problem';
import { authorization } from './session';

export type HttpFoundryApiOptions = {
  base: string;
  language: () => string;
  token?: () => Promise<string | null>;
  // The team space the person works in, when they belong to several.
  teamSpace?: string | undefined;
  fetch?: typeof fetch;
};

// The HTTP resources of Foundry, asked in the person's language, with the person's session when a host page gives one
// (bearer token, PRD H12). A refusal is an RFC 9457 problem (application/problem+json), thrown as a FoundryRefusal with
// its detail (the message Foundry wrote for it), its reason and the parameters of the reason.
export function httpFoundryApi({ base, language, token = async () => null, teamSpace, fetch: fetcher }: HttpFoundryApiOptions): FoundryApi {
  // A GET, a POST of a form (uploads: the browser writes the multipart boundary itself), a POST of JSON, a PUT of JSON or
  // a POST of a file as it is.
  async function ask<T>(path: string, body?: FormData | { json: unknown; method?: 'PUT' | 'PATCH' | 'DELETE' } | { file: Blob } | 'post' | 'delete'): Promise<T> {
    const headers: Record<string, string> = { Accept: ACCEPT, 'Accept-Language': language(), ...authorization(await token(), teamSpace) };
    let init: RequestInit = { headers };
    if (body instanceof FormData) {
      init = { method: 'POST', headers, body };
    } else if (body === 'post' || body === 'delete') {
      init = { method: body.toUpperCase(), headers };
    } else if (body && 'file' in body) {
      init = { method: 'POST', headers: { ...headers, 'Content-Type': 'application/octet-stream' }, body: body.file };
    } else if (body) {
      init = { method: body.method ?? 'POST', headers: { ...headers, 'Content-Type': 'application/json' }, body: JSON.stringify(body.json) };
    }
    const response = await (fetcher ?? fetch)(`${base}${path}`, init);
    const answer = (await response.json().catch(() => ({}))) as Record<string, unknown>;
    if (!response.ok) {
      throw refusalOf(response.statusText, answer);
    }
    return answer as T;
  }

  // A list that grows without end comes by pages (page, size, total): every page of it, as one answer. The first tells how many
  // others there are, asked together.
  async function askEveryPage<List extends string, Answer extends Record<List, unknown[] | null>>(path: string, list: List): Promise<Answer> {
    const { page, ...first } = await ask<Answer & { page?: { size: number; total: number } }>(path);
    const others = page ? Math.max(Math.ceil(page.total / page.size) - 1, 0) : 0;
    const next = await Promise.all(Array.from({ length: others }, (_, index) => ask<Answer>(`${path}${path.includes('?') ? '&' : '?'}page=${index + 2}`)));
    const answer = first as unknown as Answer;
    return next.length > 0 ? { ...answer, [list]: [answer, ...next].flatMap(one => one[list] ?? []) } : answer;
  }

  // A GET, or a POST of a form, whose answer is a file (a partner company, a workflow built again), under the name Foundry gives it.
  async function askFile(path: string, form?: FormData): Promise<BuiltFile> {
    const headers: Record<string, string> = { 'Accept-Language': language(), ...authorization(await token(), teamSpace) };
    const response = await (fetcher ?? fetch)(`${base}${path}`, form ? { method: 'POST', headers, body: form } : { headers });
    if (!response.ok) {
      throw refusalOf(response.statusText, (await response.json().catch(() => ({}))) as Record<string, unknown>);
    }
    return { name: fileName(response.headers.get('Content-Disposition'), path), text: await response.text() };
  }

  // A GET whose answer is a text (the Markdown of the context of an operation), as Foundry writes it, or the problem of a
  // refusal.
  async function askText(path: string): Promise<string> {
    const headers: Record<string, string> = { Accept: 'text/markdown, application/problem+json', 'Accept-Language': language(), ...authorization(await token(), teamSpace) };
    const response = await (fetcher ?? fetch)(`${base}${path}`, { headers });
    if (!response.ok) {
      throw refusalOf(response.statusText, (await response.json().catch(() => ({}))) as Record<string, unknown>);
    }
    return response.text();
  }

  // The trial of an example on the mock of its API (EP-001-S08): a POST, with the values the person changed (P1.5) or without body; the answer of the mock in its
  // envelope, « unreachable » on the bare 502 of a mock that does not answer, the refusal of Foundry otherwise.
  async function askTrial(path: string, changes?: TrialChanges): Promise<MockAnswer | 'unreachable'> {
    const headers: Record<string, string> = { Accept: ACCEPT, 'Accept-Language': language(), ...authorization(await token(), teamSpace) };
    const response = await (fetcher ?? fetch)(`${base}${path}`, changes
      ? { method: 'POST', headers: { ...headers, 'Content-Type': 'application/json' }, body: JSON.stringify(changes) }
      : { method: 'POST', headers });
    if (response.status === 502) {
      return 'unreachable';
    }
    const answer = (await response.json().catch(() => ({}))) as Record<string, unknown>;
    if (!response.ok) {
      throw refusalOf(response.statusText, answer);
    }
    return answer as MockAnswer;
  }

  // The item a decision is about, with what the decision adds.
  const decide = (proposalId: string, kind: string, item: ItemKey, details: Record<string, string> = {}) =>
    ask<ReviewedProposal>(`${proposalPath(proposalId)}/items/${kind}`, {
      json: { operation: item.operation, itemName: item.itemName, ...details }
    });

  return {
    url: path => `${base}${path}`,
    messages: () => ask<Messages>('/api/messages'),
    decisions: proposalId =>
      askEveryPage<'entries', Decisions>(proposalId ? `/api/decisions?proposal=${encodeURIComponent(proposalId)}` : '/api/decisions', 'entries'),
    contractChanges: () => askEveryPage<'changes', { changes: ContractChange[] }>('/api/contract-changes', 'changes'),
    partnerDecisions: () => ask<TeamPartnerDecisions>('/api/partner-decisions'),
    consumerNotices: () => askEveryPage<'notices', ConsumerNotices>('/api/consumer-notices', 'notices'),
    deliveredExamples: () => askEveryPage<'entries', DeliveredExamples>('/api/delivered-examples', 'entries'),
    proposedContracts: () => askEveryPage<'contracts', ProposedContracts>('/api/proposed-contracts', 'contracts'),
    contractEvolutions: () => askEveryPage<'evolutions', ContractEvolutions>('/api/contract-evolutions', 'evolutions'),
    acceptContractEvolution: id => ask<ContractEvolution>(`${contractEvolutionPath(id)}/accept`, 'post'),
    rejectContractEvolution: (id, reason) => ask<ContractEvolution>(`${contractEvolutionPath(id)}/reject`, { json: reason ? { reason } : {} }),
    sentEvolutions: () => askEveryPage<'evolutions', SentEvolutions>('/api/contract-evolutions/sent', 'evolutions'),
    proposedContract: id => ask<ProposedContract>(proposedContractPath(id)),
    acceptProposedContract: id => ask<ProposedContract>(`${proposedContractPath(id)}/accept`, 'post'),
    rejectProposedContract: (id, reason) =>
      ask<ProposedContract>(`${proposedContractPath(id)}/reject`, { json: reason ? { reason } : {} }),
    microcksApis: everyProtocol => ask<ImportedApi[]>(everyProtocol ? '/api/microcks/apis?events=true&graphql=true&grpc=true' : '/api/microcks/apis'),
    openProposals: () => ask<OpenProposals>('/api/proposals/open'),
    trafficCoverage: () => ask<TrafficCoverage>('/api/traffic/coverage'),
    trafficCounts: () => askEveryPage<'apis', TrafficCounts>('/api/traffic/counts', 'apis'),
    proposalCoverage: proposalId => ask<ProposalCoverage>(`${proposalPath(proposalId)}/coverage`),
    teamSpace: () => ask<TeamSettings>('/api/team-space'),
    teamSetup: () => ask<TeamSetup>('/api/team-space/setup'),
    repositoryContracts: ({ forge, repository, files }) =>
      ask<RepositoryContracts>(`/api/team-space/setup/contracts?forge=${encodeURIComponent(forge)}`
        + `&repository=${encodeURIComponent(repository)}&files=${encodeURIComponent(files)}`),
    setUpTeamSpace: (choices: SetupChoices) => ask<TeamSetup>('/api/team-space/setup', { json: choices, method: 'PUT' }),
    inspectContractFile: file => ask<ContractOverview>('/api/contracts', formOf({ kind: 'file', file }, [])),
    inspectImportedContract: (name, version) =>
      ask<ContractOverview>(`/api/microcks/apis/${encodeURIComponent(name)}/${encodeURIComponent(version)}`),
    checkScenarioFile: (contract, feature) => {
      const form = withContract(new FormData(), contract);
      form.append('feature', feature.file);
      form.append('featurePath', feature.path);
      return ask<ScenarioFileSummary>('/api/proposals/scenarios/check', form);
    },
    generate: (contract, techniques, regenerateAi) =>
      ask<Proposal>(
        contract.kind === 'imported' ? '/api/proposals/microcks' : '/api/proposals',
        formOf(contract, techniques, regenerateAi)
      ),
    generateFromScenarios: (contract, features) => {
      const form = withContract(new FormData(), contract);
      withFeatures(form, features);
      return ask<ScenarioProposal>('/api/proposals/scenarios', form);
    },
    proposal: proposalId => ask<ReviewedProposal>(proposalPath(proposalId)),
    automaticMerge: proposalId => ask<AutomaticMerge>(`${proposalPath(proposalId)}/automatic-merge`),
    acceptItem: (proposalId, item) => decide(proposalId, 'accept', item),
    rejectItem: (proposalId, item, reason) => decide(proposalId, 'reject', item, { reason }),
    correctItem: (proposalId, item, path, value) => decide(proposalId, 'correct', item, { path, value }),
    validateValue: (proposalId, item, path, value) =>
      ask<Conformance>(`${proposalPath(proposalId)}/items/validation`, {
        json: { operation: item.operation, itemName: item.itemName, path, value }
      }),
    cancelAcceptance: (proposalId, item) =>
      ask<Cancellation>(`${proposalPath(proposalId)}/items/cancel-acceptance`, {
        json: { operation: item.operation, itemName: item.itemName }
      }),
    approve: proposalId => ask<ReviewedProposal>(`${proposalPath(proposalId)}/approval`, 'post'),
    archiveUrl: proposalId => `${base}${proposalPath(proposalId)}/archive`,
    trafficBindings: () => ask<TrafficBindings>('/api/traffic/bindings'),
    contractSources: () => askEveryPage<'apis', ContractSources>('/api/contracts/sources', 'apis'),
    trafficListener: () => ask<TrafficListener>('/api/traffic'),
    trafficCandidates: () => askEveryPage<'apis', TrafficCandidates>('/api/traffic/candidates', 'apis'),
    openTrafficCandidates: (apiName, apiVersion) =>
      ask<ReviewedProposal>('/api/traffic/candidates', { json: { apiName, apiVersion } }),
    importHar: file => ask<HarReport>('/api/traffic/har', { file }),
    pathPatterns: () => ask<PathPatterns>('/api/traffic/path-patterns'),
    confirmPathPattern: pattern => ask<PathPatterns>('/api/traffic/path-patterns/confirmation', { json: { pattern } }),
    correctPathPattern: (pattern, corrected) =>
      ask<PathPatterns>('/api/traffic/path-patterns/correction', { json: { pattern, corrected } }),
    previewTrafficContract: flow => ask<TrafficContractPreview>(`/api/traffic/contracts?flow=${encodeURIComponent(flow)}`),
    trafficContractFile: (flow, digest) =>
      `${base}/api/traffic/contracts/file?flow=${encodeURIComponent(flow)}&previewed=${encodeURIComponent(digest)}`,
    deliveryPreview: proposalId => ask<DeliveryPreview>(`${proposalPath(proposalId)}/preview`),
    pullRequestDescription: proposalId => ask<PullRequestDescription>(`${proposalPath(proposalId)}/pull-request-description`),
    editPullRequestDescription: (proposalId, text: PullRequestText) =>
      ask<PullRequestDescription>(`${proposalPath(proposalId)}/pull-request-description`, {
        json: { title: text.title, body: text.body },
        method: 'PUT'
      }),
    openPullRequest: (proposalId, target: PullRequestTarget) =>
      ask<OpenedPullRequest>(`${proposalPath(proposalId)}/pull-request`, {
        json: { forge: target.forge, repository: target.repository, base: target.base }
      }),
    teamFolder: () => ask<TeamFolder>('/api/team-folder'),
    algorithms: () => ask<Algorithms>('/api/algorithms'),
    auditRules: () => ask<AuditRules>('/api/audits/rules'),
    auditOverview: () => askEveryPage<'contracts', AuditOverview>('/api/audits', 'contracts'),
    runAudit: () => ask<AuditOverview>('/api/audits', 'post'),
    contractAudit: key => askEveryPage<'findings', ContractAudit>(`/api/audits/findings?${contract(key)}`, 'findings'),
    contractUrl: name => `${base}/api/portal/apis/${encodeURIComponent(name)}/contract`,
    sarifUrl: key => `${base}/api/audits/sarif?${contract(key)}`,
    contractCorrection: key => ask<CorrectionPreview>(`/api/audits/correction?${contract(key)}`),
    openContractCorrection: (key, digest) =>
      ask<OpenedPullRequest>(`/api/audits/correction/pull-request?${contract(key)}&digest=${encodeURIComponent(digest)}`, 'post'),
    aiEngines: () => ask<AiEngines>('/api/ai-engines'),
    catalogue: filter => ask<Catalogue>(`/api/portal/catalogue?scope=${filter.scope}`
      + (filter.protocol ? `&protocol=${encodeURIComponent(filter.protocol)}` : '')
      + (filter.state ? `&state=${filter.state}` : '')
      + (filter.sort ? `&sort=${filter.sort}` : '')),
    apiChanges: name => askEveryPage<'comparisons', ApiChanges>(`/api/portal/apis/${encodeURIComponent(name)}/changes`, 'comparisons'),
    apiSubscriptions: name => ask<ApiSubscriptions>(subscriptionsPath(name)),
    declareSubscription: (name, operation) => ask<ApiSubscriptions>(subscriptionsPath(name), { json: { operation } }),
    withdrawSubscription: (name, operation) =>
      ask<ApiSubscriptions>(subscriptionsPath(name) + (operation === null ? '' : `?operation=${encodeURIComponent(operation)}`), 'delete'),
    agentConnection: () => ask<AgentConnection>('/api/portal/agents'),
    catalogueIndexUrl: () => `${base}/llms.txt`,
    migrationGuideReview: name => askEveryPage<'guides', MigrationGuidesReview>(`${migrationGuidesPath(name)}/review`, 'guides'),
    acceptMigrationGuide: (name, guide, explanation) =>
      ask<MigrationGuidesReview>(`${migrationGuidesPath(name)}/${encodeURIComponent(guide)}/accept`, { json: { explanation } }),
    rejectMigrationGuide: (name, guide) => ask<MigrationGuidesReview>(`${migrationGuidesPath(name)}/${encodeURIComponent(guide)}/reject`, 'post'),
    publishedMigrationGuides: name => askEveryPage<'guides', PublishedMigrationGuides>(migrationGuidesPath(name), 'guides'),
    apiCalendar: name => ask<ApiCalendar>(calendarPath(name)),
    announceServiceEnd: (name, version, servedUntil) => ask<ApiCalendar>(`${calendarPath(name)}/service-end`, { json: { version, servedUntil } }),
    teamMigrations: name => askEveryPage<'remaining', TeamMigrations>(`${calendarPath(name)}/migrations`, 'remaining'),
    // Foundry answers « 204 No Content », read as an answer without field, when the contract has no score.
    contractScore: async name => {
      const answer = await ask<Partial<ContractScore>>(`/api/portal/apis/${encodeURIComponent(name)}/score`);
      return answer.version ? answer as ContractScore : null;
    },
    scoring: async name => {
      const answer = await ask<Partial<Scoring>>(scoringPath(name));
      return answer.state ? answer as Scoring : null;
    },
    restartScoring: async name => {
      await ask(`${scoringPath(name)}/restart`, 'post');
    },
    // Read in the same way: « 204 No Content » says nothing, and is never told as +0.
    contribution: async name => {
      const answer = await ask<Partial<Contribution>>(`/api/portal/apis/${encodeURIComponent(name)}/contribution`);
      return answer.earned === undefined ? null : answer as Contribution;
    },
    apiGuides: name => ask<ApiGuides>(`/api/portal/apis/${encodeURIComponent(name)}/guides`),
    apiGuide: (name, guide) => ask<ApiGuide>(`/api/portal/apis/${encodeURIComponent(name)}/guides/${encodeURIComponent(guide)}/text`),
    apiAgentCard: name => ask<ApiAgentCard>(`/api/portal/apis/${encodeURIComponent(name)}/agent-card`),
    agentFindings: async () => (await askEveryPage<'findings', { findings: AgentFinding[] }>('/api/agent-findings', 'findings')).findings,
    apiVisibility: name => askEveryPage<'decisions', ApiVisibility>(`/api/portal/apis/${encodeURIComponent(name)}/visibility`, 'decisions'),
    chooseVisibility: (name, visibility) =>
      ask<ApiVisibility>(`/api/portal/apis/${encodeURIComponent(name)}/visibility`, { json: { visibility }, method: 'PUT' }),
    apiRecette: name => askEveryPage<'decisions', ApiRecette>(recettePath(name), 'decisions'),
    declareRecette: (name, address) => ask<ApiRecette>(recettePath(name), { json: { address }, method: 'PUT' }),
    withdrawRecette: name => ask<ApiRecette>(recettePath(name), 'delete'),
    partnerOpenings: name => ask<PartnerOpenings>(partnersPath(name)),
    openToPartner: (name, company) => ask<PartnerOpenings>(`${partnersPath(name)}/${encodeURIComponent(company)}`, { json: {}, method: 'PUT' }),
    closeToPartner: (name, company) => ask<PartnerOpenings>(`${partnersPath(name)}/${encodeURIComponent(company)}`, 'delete'),
    confirmPartnerOpening: (name, company) => ask<PartnerOpenings>(proposalAt(name, company), { json: {}, method: 'PUT' }),
    dismissPartnerOpening: (name, company) => ask<PartnerOpenings>(proposalAt(name, company), 'delete'),
    maskFromPartners: (name, move) =>
      ask<PartnerOpenings>(`/api/portal/apis/${encodeURIComponent(name)}/partner-masks`, { json: move, method: 'PUT' }),
    maskableParts: (name, operation) =>
      askEveryPage<'fields', MaskableParts>(`/api/portal/apis/${encodeURIComponent(name)}/partner-masks?operation=${encodeURIComponent(operation)}`, 'fields'),
    partnerMocks: name => askEveryPage<'mocks', PartnerMocks>(`/api/portal/apis/${encodeURIComponent(name)}/partner-mocks`, 'mocks'),
    partnerCatalogue: () => ask<PartnerCatalogue>('/api/partner/catalogue'),
    searchPartnerCatalogue: text => ask<PartnerSearch>(`/api/partner/search?q=${encodeURIComponent(text)}`),
    partnerPortal: company => ask<PartnerPortalAddress>(`/api/partner/portals/${encodeURIComponent(company)}`),
    partnerApi: name => ask<PartnerApiPage>(`/api/partner/apis/${encodeURIComponent(name)}`),
    partnerChanges: name => askEveryPage<'versions', PartnerChanges>(`/api/partner/apis/${encodeURIComponent(name)}/changes`, 'versions'),
    partnerOperation: (name, operation) => ask<PartnerOperation>(partnerOperationPath(name, operation)),
    partnerOperationContext: (name, operation) => askText(`${partnerOperationPath(name, operation)}.md`),
    partnerClientGenerator: () => ask<PartnerClientGenerator>('/api/partner/client-generator'),
    clientGenerator: () => ask<ClientGenerator>('/api/portal/client-generator'),
    apiSdkRepositories: name => ask<SdkRepositories>(`/api/portal/apis/${encodeURIComponent(name)}/sdk-repositories`),
    initialiseSdkRepository: (name, language) =>
      ask<SdkRepositories>(`/api/portal/apis/${encodeURIComponent(name)}/sdk-repositories/${encodeURIComponent(language)}/initialisation`, 'post'),
    apiPage: name => ask<ApiPage>(`/api/portal/apis/${encodeURIComponent(name)}/operations`),
    operationPage: (name, operation) =>
      ask<ApiPage>(`/api/portal/apis/${encodeURIComponent(name)}/operations/${encodeURIComponent(operation)}`),
    eventChannel: (name, operation) =>
      ask<EventChannelPage>(`/api/portal/apis/${encodeURIComponent(name)}/channels?operation=${encodeURIComponent(operation)}`),
    graphQlOperations: name => ask<GraphQlOperations>(`/api/portal/apis/${encodeURIComponent(name)}/graphql`),
    graphQlOperation: (name, operation) =>
      ask<GraphQlOperationPage>(`/api/portal/apis/${encodeURIComponent(name)}/graphql/operation?operation=${encodeURIComponent(operation)}`),
    grpcMethods: name => ask<GrpcMethods>(`/api/portal/apis/${encodeURIComponent(name)}/grpc`),
    grpcMethod: (name, method) => ask<GrpcMethodPage>(`/api/portal/apis/${encodeURIComponent(name)}/grpc/method?method=${encodeURIComponent(method)}`),
    operationContext: (name, operation) =>
      askText(`/api/portal/apis/${encodeURIComponent(name)}/operations/${encodeURIComponent(operation)}/context.md`),
    tryExample: (name, operation, example, changes) =>
      askTrial(`/api/portal/apis/${encodeURIComponent(name)}/operations/${encodeURIComponent(operation)}/examples/${encodeURIComponent(example)}/try`, changes),
    proposedApiContract: name => askEveryPage<'operations', ProposedApiContract>(`/api/portal/apis/${encodeURIComponent(name)}/proposed-contract`, 'operations'),
    searchCatalogue: text => ask<CatalogueSearch>(`/api/portal/search?q=${encodeURIComponent(text)}`),
    aiProviders: () => ask<AiProviders>('/api/admin/ai-providers'),
    aiUsage: () => ask<AiUsage>('/api/admin/ai-usage'),
    partnerCompanies: () => ask<PartnerCompanies>('/api/admin/partner-companies'),
    declarePartnerCompany: company => ask<PartnerCompanies>('/api/admin/partner-companies', { json: company }),
    changePartnerCompany: (company, form) => ask<PartnerCompanies>(partnerCompanyPath(company), { json: form, method: 'PUT' }),
    withdrawPartnerCompany: (company, revision) => ask<PartnerCompanies>(`${partnerCompanyPath(company)}?revision=${encodeURIComponent(revision)}`, 'delete'),
    exportPartnerCompany: company => askFile(`${partnerCompanyPath(company)}/export`),
    importPartnerCompany: file => ask<PartnerCompanyImported>('/api/admin/partner-companies/import', { file }),
    myTeamSpaces: () => askEveryPage<'spaces', MyTeamSpaces>('/api/my-team-spaces', 'spaces'),
    personalTokens: () => askEveryPage<'tokens', PersonalTokens>('/api/my-tokens', 'tokens'),
    createPersonalToken: token => ask<CreatedPersonalToken>('/api/my-tokens', { json: token }),
    myAgents: () => askEveryPage<'agents', AgentsInService>('/api/my-agents', 'agents'),
    instanceAgents: () => askEveryPage<'agents', AgentsInService>('/api/admin/agents', 'agents'),
    letAgentPropose: (id, mayPropose) => ask<void>(`/api/agents/${encodeURIComponent(id)}`, { json: { mayPropose }, method: 'PATCH' }),
    giveAgentAdministration: (id, given) => ask<void>(`/api/agents/${encodeURIComponent(id)}/administration`, { json: given, method: 'PUT' }),
    withdrawAgentAdministration: async id => {
      await ask(`/api/agents/${encodeURIComponent(id)}/administration`, 'delete');
    },
    agentHistory: (id, page) => ask<AgentHistory>(`/api/agents/${encodeURIComponent(id)}/calls?page=${page}`),
    disconnectAgent: async id => {
      await ask(`/api/agents/${encodeURIComponent(id)}`, 'delete');
    },
    waitingAgents: () => ask<WaitingAgents>('/api/my-agents/waiting'),
    connectAgent: agent => ask<void>('/api/my-agents/connections', { json: agent }),
    refuseAgent: client => ask<void>('/api/my-agents/refusals', { json: { client } }),
    agentSignIn: async asked => (await ask<{ address: string }>(`/api/my-agents/sign-in?request=${encodeURIComponent(asked)}`)).address,
    joinableSpaces: () => askEveryPage<'spaces', JoinableSpaces>('/api/my-join-requests', 'spaces'),
    askToJoin: space => ask<JoinableSpaces>('/api/my-join-requests', { json: { space } }),
    withdrawJoinRequest: id => ask<JoinableSpaces>(`/api/my-join-requests/${encodeURIComponent(id)}`, 'delete'),
    joinRequests: () => askEveryPage<'requests', JoinRequests>('/api/admin/join-requests', 'requests'),
    acceptJoinRequest: (id, role) => ask<JoinRequests>(`/api/admin/join-requests/${encodeURIComponent(id)}/acceptance`, { json: { role } }),
    refuseJoinRequest: id => ask<JoinRequests>(`/api/admin/join-requests/${encodeURIComponent(id)}/refusal`, { json: {} }),
    spaceTokens: space => askEveryPage<'tokens', IssuedTokens>(`/api/admin/team-spaces/${encodeURIComponent(space)}/personal-tokens`, 'tokens'),
    tokenPolicy: () => askEveryPage<'decisions', TokenPolicyJournal>('/api/admin/personal-token-policy', 'decisions'),
    changeTokenPolicy: change => ask<TokenPolicyJournal>('/api/admin/personal-token-policy', { json: change, method: 'PATCH' }),
    instanceTokens: () => askEveryPage<'tokens', IssuedTokens>('/api/admin/personal-tokens', 'tokens'),
    revokePersonalToken: async id => {
      await ask(`/api/personal-tokens/${encodeURIComponent(id)}`, 'delete');
    },
    teamSpaces: () => ask<TeamSpaces>('/api/admin/team-spaces'),
    createTeamSpace: (space, name) => ask<TeamSpaces>('/api/admin/team-spaces', { json: { space, name } }),
    renameTeamSpace: (space, name) => ask<TeamSpaces>(`/api/admin/team-spaces/${encodeURIComponent(space)}`, { json: { name }, method: 'PUT' }),
    spaceRepositories: space => ask<SpaceRepositories>(`/api/admin/team-spaces/${encodeURIComponent(space)}/repositories`),
    attachRepository: (space, { forge, repository }, confirmed) =>
      ask<SpaceRepositories>(`/api/admin/team-spaces/${encodeURIComponent(space)}/repositories`, { json: { forge, repository, confirmed }, method: 'PUT' }),
    detachRepository: (space, { forge, repository }, confirmed) =>
      ask<SpaceRepositories>(`/api/admin/team-spaces/${encodeURIComponent(space)}/repositories?forge=${forge}&repository=${encodeURIComponent(repository)}`,
        { json: { confirmed }, method: 'DELETE' }),
    spaceArchives: () => ask<SpaceArchives>('/api/admin/archived-team-spaces'),
    archiveSpace: space => ask<SpaceArchives>('/api/admin/archived-team-spaces', { json: { space } }),
    restoreSpace: space => ask<SpaceRestored>(`/api/admin/archived-team-spaces?space=${encodeURIComponent(space)}`, 'delete'),
    apiAssignments: () => ask<ApiAssignments>('/api/admin/api-assignments'),
    assignApi: (api, space, confirmed) => ask<ApiAssignments>('/api/admin/api-assignments', { json: { api, space, confirmed }, method: 'PUT' }),
    withdrawApiAssignment: (api, confirmed) =>
      ask<ApiAssignments>(`/api/admin/api-assignments?api=${encodeURIComponent(api)}`, { json: { confirmed }, method: 'DELETE' }),
    apiClaims: () => askEveryPage<'claims', ApiClaims>('/api/admin/api-claims', 'claims'),
    validateApiClaim: (id, confirmed) => ask<ApiClaims>(`/api/admin/api-claims/${encodeURIComponent(id)}/validation`, { json: { confirmed } }),
    refuseApiClaim: id => ask<ApiClaims>(`/api/admin/api-claims/${encodeURIComponent(id)}/refusal`, { json: {} }),
    otherTeamClaims: () => askEveryPage<'claims', OtherTeamClaims>('/api/api-claims', 'claims'),
    validateOtherTeamClaim: id => ask<OtherTeamClaims>(`/api/api-claims/${encodeURIComponent(id)}/validation`, { json: {} }),
    otherTeamValidation: () => askEveryPage<'decisions', OtherTeamValidation>('/api/admin/api-claim-validation', 'decisions'),
    decideOtherTeamValidation: active => ask<OtherTeamValidation>('/api/admin/api-claim-validation', { json: { active }, method: 'PATCH' }),
    apiDeletions: () => ask<ApiDeletions>('/api/admin/deleted-apis'),
    deleteApi: (api, confirmed) => ask<ApiDeletions>('/api/admin/deleted-apis', { json: { api, confirmed } }),
    restoreApi: (api, confirmed) => ask<ApiDeletions>(`/api/admin/deleted-apis?api=${encodeURIComponent(api)}`, { json: { confirmed }, method: 'DELETE' }),
    apiClaim: api => ask<ApiClaimStanding>(`/api/my-api-claims?api=${encodeURIComponent(api)}`),
    claimApi: api => ask<ApiClaimStanding>('/api/my-api-claims', { json: { api } }),
    withdrawApiClaim: (id, api) => ask<ApiClaimStanding>(`/api/my-api-claims/${encodeURIComponent(id)}?api=${encodeURIComponent(api)}`, 'delete'),
    closedApiClaims: api => askEveryPage<'claims', ClosedApiClaims>(`/api/my-api-claims/closed?api=${encodeURIComponent(api)}`, 'claims'),
    identityProvider: () => ask<IdentityProvider>('/api/admin/identity-provider'),
    trustedForges: () => ask<TrustedForges>('/api/admin/trusted-forges'),
    declareForge: (name, organisation) => ask<TrustedForges>('/api/admin/trusted-forges', { json: { name, organisation } }),
    withdrawForge: organisation => ask<TrustedForges>(`/api/admin/trusted-forges/${encodeURIComponent(organisation)}`, 'delete'),
    trustedPipelines: () => ask<TrustedPipelines>('/api/admin/trusted-pipelines'),
    apiPipelines: name => ask<TrustedPipelines>(pipelinesPath(name)),
    authorisePipeline: (name, repository) => ask<TrustedPipelines>(pipelinesPath(name), { json: { repository } }),
    revokePipeline: (name, repository) => ask<TrustedPipelines>(`${pipelinesPath(name)}/${repository.split('/').map(encodeURIComponent).join('/')}`, 'delete'),
    spaceRoles: space => ask<SpaceRoles>(`/api/admin/team-spaces/${encodeURIComponent(space)}/roles`),
    giveRole: (space, holder, role) => ask<SpaceRoles>(`/api/admin/team-spaces/${encodeURIComponent(space)}/roles`, { json: { ...holder, role }, method: 'PUT' }),
    withdrawRole: (space, { kind, name }) =>
      ask<SpaceRoles>(`/api/admin/team-spaces/${encodeURIComponent(space)}/roles?kind=${kind}&name=${encodeURIComponent(name)}`, 'delete'),
    apiRights: space => ask<ApiRights>(`/api/admin/team-spaces/${encodeURIComponent(space)}/api-rights`),
    explainedApiRights: (space, api) =>
      askEveryPage<'rights', ExplainedApiRights>(`/api/admin/team-spaces/${encodeURIComponent(space)}/api-rights/explained?api=${encodeURIComponent(api)}`, 'rights'),
    giveApiRight: (space, holder, api, right) =>
      ask<ApiRights>(`/api/admin/team-spaces/${encodeURIComponent(space)}/api-rights`, { json: { ...holder, api, right }, method: 'PUT' }),
    withdrawApiRight: (space, { kind, name }, api) =>
      ask<ApiRights>(`/api/admin/team-spaces/${encodeURIComponent(space)}/api-rights?kind=${kind}&name=${encodeURIComponent(name)}&api=${encodeURIComponent(api)}`, 'delete'),
    sandboxRepository: () => ask<SandboxRepository>('/api/admin/sandbox-repository'),
    declareSandboxRepository: repository => ask<SandboxRepository>('/api/admin/sandbox-repository', { json: { forge: 'github', repository }, method: 'PUT' }),
    sdkRepositories: () => askEveryPage<'repositories', SdkRepositories>('/api/admin/sdk-repositories', 'repositories'),
    giveSdkRepository: (name, language, given) =>
      ask<SdkRepositories>(`/api/admin/sdk-repositories/${encodeURIComponent(name)}/${encodeURIComponent(language)}`, { json: given, method: 'PUT' }),
    teamMemory: () => ask<TeamMemory>('/api/team-memory'),
    discardLearnedValue: (field, value) => ask<TeamMemory>('/api/team-memory/discard', { json: { field, value } }),
    dictionaryProposals: () => ask<DictionaryProposals>('/api/dictionary-proposals'),
    discardObservedValue: (field, value) =>
      ask<DictionaryProposals>('/api/dictionary-proposals/discard', { json: { field, value } }),
    teamSkills: () => ask<TeamSkills>('/api/skills'),
    spaceSettings: () => ask<SpaceSettings>('/api/team-folder/settings'),
    microcksConnection: () => ask<MicrocksConnection>('/api/microcks/connection'),
    storageConnection: () => ask<StorageConnection>('/api/storage/connection'),
    divergenceFollowUps: () => ask<DivergenceFollowUps>('/api/traffic/divergences/follow-ups'),
    fieldDivergences: () => ask<FieldDivergenceList>('/api/traffic/divergences'),
    decideDivergence: (divergence, choice) =>
      ask<FollowUp>('/api/traffic/divergences/decisions', {
        json: {
          apiName: divergence.apiName,
          apiVersion: divergence.apiVersion,
          operation: divergence.operation,
          part: divergence.part,
          location: divergence.location,
          field: divergence.field,
          rule: divergence.rule,
          choice
        }
      }),
    divergenceTestProposal: (apiName, apiVersion, operation) =>
      ask<MicrocksTestProposal>(`/api/traffic/divergences/test-proposal?${apiQuery(apiName, apiVersion)}&operation=${encodeURIComponent(operation)}`),
    divergenceContractUpdate: (apiName, apiVersion) =>
      ask<CorrectionPreview>(`/api/traffic/divergences/contract-update?${apiQuery(apiName, apiVersion)}`),
    openDivergenceContractUpdate: preview =>
      ask<OpenedPullRequest>(
        `/api/traffic/divergences/contract-update/pull-request?${apiQuery(preview.apiName, preview.apiVersion)}&digest=${encodeURIComponent(preview.digest)}`,
        'post'
      ),
    previewSpaceSettings: (change: SettingsChange) => ask<TeamFolderChange>('/api/team-folder/settings/preview', { json: change }),
    openSpaceSettings: (change: SettingsChange, target: PullRequestTarget) =>
      ask<OpenedPullRequest>('/api/team-folder/settings/pull-request', {
        json: { ...change, forge: target.forge, repository: target.repository, base: target.base }
      }),
    previewTeamFolderChange: edit => {
      const change = teamFolderChange(edit);
      return ask<TeamFolderChange>(`${change.path}/preview`, { json: change.body });
    },
    openTeamFolderChange: (edit, target: PullRequestTarget) => {
      const change = teamFolderChange(edit);
      return ask<OpenedPullRequest>(`${change.path}/pull-request`, {
        json: { ...change.body, forge: target.forge, repository: target.repository, base: target.base }
      });
    },
    previewScenarioWorkflows: sources => ask<ScenarioWorkflowsPreview>(SCENARIO_WORKFLOWS, gherkinForm(sources)),
    previewTrafficWorkflows: sources => ask<TrafficWorkflowsPreview>(TRAFFIC_WORKFLOWS, trafficForm(sources)),
    completeArazzo: (contract, arazzo) => {
      const form = new FormData();
      form.append('contract', contract);
      form.append('arazzo', arazzo);
      return ask<ArazzoCompletion>(ARAZZO_EXAMPLES, form);
    },
    scenarioWorkflowFile: (sources, workflowId, digest) =>
      askFile(`${SCENARIO_WORKFLOWS}/file`, previewed(gherkinForm(sources), digest, workflowId)),
    contractLinksFile: (sources, digest) => askFile(`${SCENARIO_WORKFLOWS}/contract`, previewed(gherkinForm(sources), digest)),
    trafficWorkflowFile: (sources, workflowId, digest) =>
      askFile(`${TRAFFIC_WORKFLOWS}/file`, previewed(trafficForm(sources), digest, workflowId))
  };
}

// An answer, or the problem of a refusal.
const ACCEPT = 'application/json, application/problem+json';

// The resources of the workflows Foundry builds.
const SCENARIO_WORKFLOWS = '/api/workflows/scenarios';
const TRAFFIC_WORKFLOWS = '/api/workflows/traffic';
const ARAZZO_EXAMPLES = '/api/workflows/arazzo-examples';

// The contract and the feature files, each with its repository path (a folder picked) or its name.
function gherkinForm({ contract, features }: GherkinWorkflowSources): FormData {
  const form = new FormData();
  form.append('contract', contract);
  withFeatures(form, features);
  return form;
}

function withFeatures(form: FormData, features: FeatureUpload[]): void {
  features.forEach(feature => {
    form.append('features', feature.file);
    form.append('featurePaths', feature.path);
  });
}

// The contract and the correlation: the header and whether trace_id stands in when a call carries none.
function trafficForm({ contract, correlation }: TrafficWorkflowSources): FormData {
  const form = new FormData();
  form.append('contract', contract);
  form.append('header', correlation.header);
  form.append('traceFallback', String(correlation.traceFallback));
  return form;
}

// The same inputs, the workflow when there is one (two scenarios may share a reference, never an id) and the digest of
// what was previewed: Foundry builds again and gives the file only if it is still that document.
function previewed(form: FormData, digest: string, workflowId?: string): FormData {
  if (workflowId !== undefined) {
    form.append('workflow', workflowId);
  }
  form.append('previewed', digest);
  return form;
}

// Where each change of the team folder is previewed and opened, and what it sends.
function teamFolderChange(edit: TeamFolderEdit): { path: string; body: Record<string, string> } {
  switch (edit.kind) {
    case 'dictionary':
      return { path: `/api/team-folder/dictionaries/${encodeURIComponent(edit.name)}`, body: { text: edit.text } };
    case 'threshold':
      return { path: '/api/team-folder/confidence-threshold', body: { threshold: edit.threshold } };
    case 'memory':
      return { path: '/api/team-folder/memory', body: { field: edit.field, value: edit.value } };
    case 'observed':
      return { path: '/api/team-folder/dictionary-value', body: { field: edit.field, value: edit.value } };
  }
}

// The audited contract a query names, by its key (« microcks:Order API-1.3.yaml »).
const contract = (key: string) => `contract=${encodeURIComponent(key)}`;

// The API a divergence query names.
const apiQuery = (apiName: string, apiVersion: string) => `api=${encodeURIComponent(apiName)}&version=${encodeURIComponent(apiVersion)}`;

const proposalPath = (proposalId: string) => `/api/proposals/${encodeURIComponent(proposalId)}`;

const contractEvolutionPath = (id: string) => `/api/contract-evolutions/${encodeURIComponent(id)}`;
const proposedContractPath = (id: string) => `/api/proposed-contracts/${encodeURIComponent(id)}`;
const migrationGuidesPath = (name: string) => `/api/portal/apis/${encodeURIComponent(name)}/migration-guides`;
const scoringPath = (name: string) => `/api/portal/apis/${encodeURIComponent(name)}/scoring`;
const subscriptionsPath = (name: string) => `/api/portal/apis/${encodeURIComponent(name)}/subscriptions`;
const calendarPath = (name: string) => `/api/portal/apis/${encodeURIComponent(name)}/calendar`;
const pipelinesPath = (name: string) => `/api/portal/apis/${encodeURIComponent(name)}/trusted-pipelines`;
const recettePath = (name: string) => `/api/portal/apis/${encodeURIComponent(name)}/recette`;
const partnerCompanyPath = (company: string) => `/api/admin/partner-companies/${encodeURIComponent(company)}`;
const partnersPath = (name: string) => `/api/portal/apis/${encodeURIComponent(name)}/partners`;
const proposalAt = (name: string, company: string) => `${partnersPath(name)}/${encodeURIComponent(company)}/proposal`;
const partnerOperationPath = (name: string, operation: string) => `/api/partner/apis/${encodeURIComponent(name)}/operations/${encodeURIComponent(operation)}`;

// The chosen contract in a form: the API Microcks imported (name, version), else the file.
export function withContract(form: FormData, contract: ContractSource): FormData {
  if (contract.kind === 'imported') {
    form.append('name', contract.name);
    form.append('version', contract.version);
  } else {
    form.append('contract', contract.file);
  }
  return form;
}

// The form of a generation: the contract, each technique, and regenerateAi=true when the AI is asked again.
export function formOf(contract: ContractSource, techniques: string[], regenerateAi = false): FormData {
  const form = withContract(new FormData(), contract);
  techniques.forEach(technique => form.append('technique', technique));
  if (regenerateAi) {
    form.append('regenerateAi', 'true');
  }
  return form;
}
