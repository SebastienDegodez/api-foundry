import type { ApiVisibility, Visibility } from '../../shared/kernel/foundry';

// What the visibility of an API asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface VisibilityGateway {
  // Who may read the API, the owner team of the person (none when they belong to none) and the journal of its decisions.
  apiVisibility(name: string): Promise<ApiVisibility>;
  // The choice of its owner team, answering the visibility as it now is; Foundry refuses anyone else.
  chooseVisibility(name: string, visibility: Visibility): Promise<ApiVisibility>;
}
