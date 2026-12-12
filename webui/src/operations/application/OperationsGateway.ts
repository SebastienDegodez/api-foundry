import type { ApiPage } from '../../shared/kernel/foundry';

// What the page of an API and of its operations asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface OperationsGateway {
  // The page of an API, by its name: its card, its mock and its operations, as the last pass of the projection kept them.
  apiPage(name: string): Promise<ApiPage>;
  // The page of one of its operations, by its name (its operationId, else « VERB /path »); the page never reads Microcks.
  operationPage(name: string, operation: string): Promise<ApiPage>;
}
