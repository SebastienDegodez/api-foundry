// What several pages of the portal say of the command line (FR-501, P5.4), as pure functions: the APIs it calls, the one a page opens on, and
// the command that writes the sheets of an API for an agent.
import type { Catalogue, CatalogueApi } from './foundry';
import { shellWord } from './shell';

// The APIs the command line calls: REST, owned by a team. An API without owner is not called (A4.2).
export function callableApis(catalogue: Catalogue): CatalogueApi[] {
  return catalogue.apis.filter(api => api.protocol === 'REST' && api.owner.kind === 'team');
}

// The API the page opens on: the first with reviewed examples, else the first.
export function firstApi(apis: CatalogueApi[]): string | null {
  return (apis.find(api => (api.examples?.reviewed ?? 0) > 0) ?? apis[0])?.name ?? null;
}

// The command that writes a sheet per group of operations of the API, to give to an agent.
export function agentDocCommand(api: string): string {
  return ['foundry', 'agent-doc', shellWord(api)].join(' ');
}
