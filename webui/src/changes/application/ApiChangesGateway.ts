import type { ApiChanges } from '../../shared/kernel/foundry';

// What the « Changements » page asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface ApiChangesGateway {
  // The comparisons of an API, by its name, as the last pass of the projection kept them; the page never reads Microcks
  // nor the forge.
  apiChanges(name: string): Promise<ApiChanges>;
  // The address of a path of Foundry, as the page links it: the Markdown of the page for an agent.
  url(path: string): string;
}
