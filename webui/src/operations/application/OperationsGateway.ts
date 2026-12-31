import type { ApiPage, EventChannelPage, GraphQlOperationPage, GraphQlOperations, GrpcMethodPage, GrpcMethods, MockAnswer, TrialChanges } from '../../shared/kernel/foundry';

// What the page of an API and of its operations asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface OperationsGateway {
  // The page of an API, by its name: its card, its mock and its operations, as the last pass of the projection kept them.
  apiPage(name: string): Promise<ApiPage>;
  // The page of one of its operations, by its name (its operationId, else « VERB /path »); the page never reads Microcks.
  operationPage(name: string, operation: string): Promise<ApiPage>;
  // The channel of one of the operations of an Events API: its messages, their fields and its servers.
  eventChannel(name: string, operation: string): Promise<EventChannelPage>;
  // The queries and mutations of a GraphQL API with their description, and its subscriptions.
  graphQlOperations(name: string): Promise<GraphQlOperations>;
  // One of them: its arguments, the types of its result and the call to copy.
  graphQlOperation(name: string, operation: string): Promise<GraphQlOperationPage>;
  // The methods of a gRPC service with their description and their streams.
  grpcMethods(name: string): Promise<GrpcMethods>;
  // One of them: its messages, their fields and its call.
  grpcMethod(name: string, method: string): Promise<GrpcMethodPage>;
  // The context of one of its operations for an agent: the same page, written in Markdown (FR-201, FR-206).
  operationContext(name: string, operation: string): Promise<string>;
  // Where its contract in force is downloaded, as Microcks imported it.
  contractUrl(name: string): string;
  // The trial of one of its reviewed examples on the mock of the API, relayed by Foundry to the mock and nowhere else
  // (EP-001-S08, FR-104, FR-105): the answer of the mock as it is, whatever its status, or « unreachable » when the mock
  // does not answer, an outcome of the trial and not a refusal; a refusal of Foundry is thrown as FoundryRefusal.
  tryExample(name: string, operation: string, example: string, changes?: TrialChanges): Promise<MockAnswer | 'unreachable'>;
}
