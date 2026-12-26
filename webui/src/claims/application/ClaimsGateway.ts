import type { ApiClaimStanding } from '../../shared/kernel/foundry';

// What the claim of an API without owner asks of Foundry (A4.4), and nothing more: app/ hands it the HTTP adapter. Each answers where the
// last claim of the team space of the person on this API stands.
export interface ClaimsGateway {
  apiClaim(api: string): Promise<ApiClaimStanding>;
  claimApi(api: string): Promise<ApiClaimStanding>;
  withdrawApiClaim(id: string, api: string): Promise<ApiClaimStanding>;
}
