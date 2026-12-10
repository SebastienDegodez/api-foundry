import type { Catalogue } from '../../shared/kernel/foundry';

// What the catalogue page asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface CatalogueGateway {
  // The catalogue as the last pass of the projection kept it; the page never reads Microcks.
  catalogue(): Promise<Catalogue>;
}
