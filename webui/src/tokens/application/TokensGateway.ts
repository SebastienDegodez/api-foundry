import type { CreatedPersonalToken, PersonalTokenRequest, PersonalTokens } from '../../shared/kernel/foundry';

// What the page « Mes jetons » asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface TokensGateway {
  personalTokens(): Promise<PersonalTokens>;
  // Answers the token itself, this once, with the tokens as they now are.
  createPersonalToken(token: PersonalTokenRequest): Promise<CreatedPersonalToken>;
}
