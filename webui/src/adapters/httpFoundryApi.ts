import {
  FoundryRefusal,
  type AiEngines,
  type Algorithms,
  type AuditOverview,
  type AuditRules,
  type AutomaticMerge,
  type Cancellation,
  type ContractChange,
  type ContractAudit,
  type ContractSources,
  type Conformance,
  type ContractOverview,
  type ContractSource,
  type CorrectionPreview,
  type DeliveryPreview,
  type DivergenceFollowUps,
  type FieldDivergenceList,
  type FollowUp,
  type MicrocksTestProposal,
  type DictionaryProposals,
  type Decisions,
  type FoundryApi,
  type HarReport,
  type ImportedApi,
  type ItemKey,
  type MicrocksConnection,
  type Messages,
  type OpenedPullRequest,
  type OpenProposals,
  type PathPatterns,
  type Proposal,
  type ProposalCoverage,
  type PullRequestDescription,
  type PullRequestTarget,
  type PullRequestText,
  type ReviewedProposal,
  type ScenarioFileSummary,
  type ScenarioProposal,
  type SettingsChange,
  type SpaceSettings,
  type TeamFolder,
  type TeamFolderChange,
  type TeamFolderEdit,
  type TeamMemory,
  type TeamSkills,
  type TeamSettings,
  type TrafficBindings,
  type TrafficCandidates,
  type TrafficContractPreview,
  type TrafficCoverage,
  type TrafficListener
} from '../ports/FoundryApi';
import { authorization } from './session';

export type HttpFoundryApiOptions = {
  base: string;
  language: () => string;
  token?: () => Promise<string | null>;
  fetch?: typeof fetch;
};

// The HTTP resources of Foundry, asked in the person's language, with the person's session when a host page gives one
// (bearer token, PRD H12). A refusal is thrown as a FoundryRefusal with the message Foundry wrote for it, its reason
// and the parameters of the reason.
export function httpFoundryApi({ base, language, token = async () => null, fetch: fetcher }: HttpFoundryApiOptions): FoundryApi {
  // A GET, a POST of a form (uploads: the browser writes the multipart boundary itself), a POST of JSON, a PUT of JSON or
  // a POST of a file as it is.
  async function ask<T>(path: string, body?: FormData | { json: unknown; method?: 'PUT' } | { file: Blob } | 'post'): Promise<T> {
    const headers: Record<string, string> = { Accept: 'application/json', 'Accept-Language': language(), ...authorization(await token()) };
    let init: RequestInit = { headers };
    if (body instanceof FormData) {
      init = { method: 'POST', headers, body };
    } else if (body === 'post') {
      init = { method: 'POST', headers };
    } else if (body && 'file' in body) {
      init = { method: 'POST', headers: { ...headers, 'Content-Type': 'application/octet-stream' }, body: body.file };
    } else if (body) {
      init = { method: body.method ?? 'POST', headers: { ...headers, 'Content-Type': 'application/json' }, body: JSON.stringify(body.json) };
    }
    const response = await (fetcher ?? fetch)(`${base}${path}`, init);
    const answer = (await response.json().catch(() => ({}))) as Record<string, unknown>;
    if (!response.ok) {
      throw new FoundryRefusal(
        String(answer.message || response.statusText),
        answer.reason as string | undefined,
        (answer.parameters as unknown[] | undefined) ?? []
      );
    }
    return answer as T;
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
      ask<Decisions>(proposalId ? `/api/decisions?proposal=${encodeURIComponent(proposalId)}` : '/api/decisions'),
    contractChanges: () => ask<{ changes: ContractChange[] }>('/api/contract-changes'),
    microcksApis: () => ask<ImportedApi[]>('/api/microcks/apis'),
    openProposals: () => ask<OpenProposals>('/api/proposals/open'),
    trafficCoverage: () => ask<TrafficCoverage>('/api/traffic/coverage'),
    proposalCoverage: proposalId => ask<ProposalCoverage>(`${proposalPath(proposalId)}/coverage`),
    teamSpace: () => ask<TeamSettings>('/api/team-space'),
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
      features.forEach(feature => {
        form.append('features', feature.file);
        form.append('featurePaths', feature.path);
      });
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
    contractSources: () => ask<ContractSources>('/api/contracts/sources'),
    trafficListener: () => ask<TrafficListener>('/api/traffic'),
    trafficCandidates: () => ask<TrafficCandidates>('/api/traffic/candidates'),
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
    auditOverview: () => ask<AuditOverview>('/api/audits'),
    runAudit: () => ask<AuditOverview>('/api/audits', 'post'),
    contractAudit: key => ask<ContractAudit>(`/api/audits/findings?${contract(key)}`),
    sarifUrl: key => `${base}/api/audits/sarif?${contract(key)}`,
    contractCorrection: key => ask<CorrectionPreview>(`/api/audits/correction?${contract(key)}`),
    openContractCorrection: (key, digest) =>
      ask<OpenedPullRequest>(`/api/audits/correction/pull-request?${contract(key)}&digest=${encodeURIComponent(digest)}`, 'post'),
    aiEngines: () => ask<AiEngines>('/api/ai-engines'),
    teamMemory: () => ask<TeamMemory>('/api/team-memory'),
    discardLearnedValue: (field, value) => ask<TeamMemory>('/api/team-memory/discard', { json: { field, value } }),
    dictionaryProposals: () => ask<DictionaryProposals>('/api/dictionary-proposals'),
    discardObservedValue: (field, value) =>
      ask<DictionaryProposals>('/api/dictionary-proposals/discard', { json: { field, value } }),
    teamSkills: () => ask<TeamSkills>('/api/skills'),
    spaceSettings: () => ask<SpaceSettings>('/api/team-folder/settings'),
    microcksConnection: () => ask<MicrocksConnection>('/api/microcks/connection'),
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
    }
  };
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
