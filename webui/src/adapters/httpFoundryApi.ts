import {
  FoundryRefusal,
  type AutomaticMerge,
  type Cancellation,
  type ContractChange,
  type Conformance,
  type ContractOverview,
  type ContractSource,
  type Decisions,
  type FoundryApi,
  type ImportedApi,
  type ItemKey,
  type Messages,
  type OpenProposals,
  type Proposal,
  type ProposalCoverage,
  type ReviewedProposal,
  type ScenarioFileSummary,
  type ScenarioProposal,
  type TeamSettings,
  type TrafficBindings,
  type TrafficContractPreview,
  type TrafficCoverage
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
  // A GET, a POST of a form (uploads: the browser writes the multipart boundary itself) or a POST of JSON.
  async function ask<T>(path: string, body?: FormData | { json: unknown } | 'post'): Promise<T> {
    const headers: Record<string, string> = { Accept: 'application/json', 'Accept-Language': language(), ...authorization(await token()) };
    let init: RequestInit = { headers };
    if (body instanceof FormData) {
      init = { method: 'POST', headers, body };
    } else if (body === 'post') {
      init = { method: 'POST', headers };
    } else if (body) {
      init = { method: 'POST', headers: { ...headers, 'Content-Type': 'application/json' }, body: JSON.stringify(body.json) };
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
    previewTrafficContract: flow => ask<TrafficContractPreview>(`/api/traffic/contracts?flow=${encodeURIComponent(flow)}`),
    trafficContractFile: (flow, digest) =>
      `${base}/api/traffic/contracts/file?flow=${encodeURIComponent(flow)}&previewed=${encodeURIComponent(digest)}`
  };
}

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
