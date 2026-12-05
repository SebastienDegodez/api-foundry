import {
  FoundryRefusal,
  type ContractChange,
  type Decisions,
  type FoundryApi,
  type Messages,
  type OpenProposals,
  type ProposalCoverage,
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
  async function ask<T>(path: string): Promise<T> {
    const headers = { Accept: 'application/json', 'Accept-Language': language(), ...authorization(await token()) };
    const response = await (fetcher ?? fetch)(`${base}${path}`, { headers });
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
    microcksApis: () => ask<unknown[]>('/api/microcks/apis'),
    openProposals: () => ask<OpenProposals>('/api/proposals/open'),
    trafficCoverage: () => ask<TrafficCoverage>('/api/traffic/coverage'),
    proposalCoverage: proposalId => ask<ProposalCoverage>(`/api/proposals/${encodeURIComponent(proposalId)}/coverage`)
  };
}
