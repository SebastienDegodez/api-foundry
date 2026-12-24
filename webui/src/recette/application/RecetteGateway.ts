import type { ApiRecette } from '../../shared/kernel/foundry';

// What the recette address of an API asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface RecetteGateway {
  // The address in force, the owner team the person manages the API for (none for anyone else) and the journal of its decisions.
  apiRecette(name: string): Promise<ApiRecette>;
  // The declaration of its owner team, answering the address as it now is; Foundry refuses anyone else, and any address that is
  // not an absolute https one.
  declareRecette(name: string, address: string): Promise<ApiRecette>;
  // Its withdrawal, by the same team.
  withdrawRecette(name: string): Promise<ApiRecette>;
}
