import {
  FoundryRefusal,
  type ContractChange,
  type ContractOverview,
  type ContractSource,
  type Decisions,
  type FoundryApi,
  type ImportedApi,
  type Messages,
  type OpenProposals,
  type Proposal,
  type ProposalCoverage,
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
  // A GET, or a POST of a form (uploads): the browser writes the multipart boundary itself.
  async function ask<T>(path: string, form?: FormData): Promise<T> {
    const headers = { Accept: 'application/json', 'Accept-Language': language(), ...authorization(await token()) };
    const response = await (fetcher ?? fetch)(`${base}${path}`, form ? { method: 'POST', headers, body: form } : { headers });
    const body = (await response.json().catch(() => ({}))) as Record<string, unknown>;
    if (!response.ok) {
      throw new FoundryRefusal(
        String(body.message || response.statusText),
        body.reason as string | undefined,
        (body.parameters as unknown[] | undefined) ?? []
      );
    }
    return body as T;
  }

  return {
    url: path => `${base}${path}`,
    messages: () => ask<Messages>('/api/messages'),
    decisions: () => ask<Decisions>('/api/decisions'),
    contractChanges: () => ask<{ changes: ContractChange[] }>('/api/contract-changes'),
    microcksApis: () => ask<ImportedApi[]>('/api/microcks/apis'),
    openProposals: () => ask<OpenProposals>('/api/proposals/open'),
    trafficCoverage: () => ask<TrafficCoverage>('/api/traffic/coverage'),
    proposalCoverage: proposalId => ask<ProposalCoverage>(`/api/proposals/${encodeURIComponent(proposalId)}/coverage`),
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
    trafficBindings: () => ask<TrafficBindings>('/api/traffic/bindings'),
    previewTrafficContract: flow => ask<TrafficContractPreview>(`/api/traffic/contracts?flow=${encodeURIComponent(flow)}`),
    trafficContractFile: (flow, digest) =>
      `${base}/api/traffic/contracts/file?flow=${encodeURIComponent(flow)}&previewed=${encodeURIComponent(digest)}`
  };
}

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
