import type { ImportedApi } from '../../shared/kernel/foundry';

// What the search asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface SearchGateway {
  microcksApis(): Promise<ImportedApi[]>;
}
