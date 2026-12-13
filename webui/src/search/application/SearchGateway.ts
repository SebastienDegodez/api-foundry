import type { CatalogueSearch, ImportedApi } from '../../shared/kernel/foundry';

// What the search asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface SearchGateway {
  microcksApis(): Promise<ImportedApi[]>;
  // The APIs, operations and fields of the catalogue whose name each word typed starts (FR-106).
  searchCatalogue(text: string): Promise<CatalogueSearch>;
}
