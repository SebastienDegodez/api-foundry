import type { ApiChanges, ApiSubscriptions } from '../../shared/kernel/foundry';

// What the « Changements » page asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface ApiChangesGateway {
  // The comparisons of an API, by its name, as the last pass of the projection kept them; the page never reads Microcks
  // nor the forge.
  apiChanges(name: string): Promise<ApiChanges>;
  // The teams subscribed to the API beside each changed operation, and those of the caller's team (FR-303); declaring or
  // withdrawing a subscription of the caller's team, for the whole API (null) or one operation, answers them again.
  apiSubscriptions(name: string): Promise<ApiSubscriptions>;
  declareSubscription(name: string, operation: string | null): Promise<ApiSubscriptions>;
  withdrawSubscription(name: string, operation: string | null): Promise<ApiSubscriptions>;
  // The address of a path of Foundry, as the page links it: the Markdown of the page for an agent.
  url(path: string): string;
}
