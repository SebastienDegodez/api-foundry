import type { ApiScore, Catalogue, CatalogueFilter } from '../../shared/kernel/foundry';

// What the catalogue page asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface CatalogueGateway {
  // The catalogue as the last pass of the projection kept it, under the filters chosen; the page never reads Microcks.
  catalogue(filter: CatalogueFilter): Promise<Catalogue>;
  // The status of every API whose points the person may read, for its card.
  contractScores(): Promise<ApiScore[]>;
  // The address of a path of Foundry as the browser reaches it: the index of the catalogue for an agent (EP-002-S02).
  url(path: string): string;
}
