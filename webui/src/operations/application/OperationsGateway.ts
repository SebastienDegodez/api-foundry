import type { ApiPage, MockAnswer } from '../../shared/kernel/foundry';

// What the page of an API and of its operations asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface OperationsGateway {
  // The page of an API, by its name: its card, its mock and its operations, as the last pass of the projection kept them.
  apiPage(name: string): Promise<ApiPage>;
  // The page of one of its operations, by its name (its operationId, else « VERB /path »); the page never reads Microcks.
  operationPage(name: string, operation: string): Promise<ApiPage>;
  // The context of one of its operations for an agent: the same page, written in Markdown (FR-201, FR-206).
  operationContext(name: string, operation: string): Promise<string>;
  // The trial of one of its examples on the mock of the API, by their names only (EP-001-S08, FR-105): Foundry sends the
  // request of the example to the mock and gives back its answer as it is, or 'unreachable' when the mock does not answer.
  tryExample(name: string, operation: string, example: string): Promise<MockAnswer | 'unreachable'>;
}
