import type { ApiPage, Catalogue, CatalogueFilter } from '../../shared/kernel/foundry';

// What the page « La CLI de vos API » asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface CliGateway {
  // The catalogue the last pass kept: the APIs the command line calls are those of a team.
  catalogue(filter: CatalogueFilter): Promise<Catalogue>;
  // The page of an API: its operations, and how many reviewed examples each has.
  apiPage(name: string): Promise<ApiPage>;
  // The page of an operation: the fields of its request and its reviewed examples.
  operationPage(name: string, operation: string): Promise<ApiPage>;
}
