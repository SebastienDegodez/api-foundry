import type { OtherTeamClaims } from '../../shared/kernel/foundry';

// What the claims of the other teams ask of Foundry (A4.6), and nothing more: app/ hands it the HTTP adapter. Each answers those left.
export interface ClaimsToValidateGateway {
  otherTeamClaims(): Promise<OtherTeamClaims>;
  validateOtherTeamClaim(id: string): Promise<OtherTeamClaims>;
}
