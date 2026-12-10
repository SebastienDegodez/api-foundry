import type { Catalogue, CatalogueFilter } from '../../shared/kernel/foundry';

// What the catalogue page asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface CatalogueGateway {
  // The catalogue as the last pass of the projection kept it, under the filters chosen; the page never reads Microcks.
  catalogue(filter: CatalogueFilter): Promise<Catalogue>;
}
