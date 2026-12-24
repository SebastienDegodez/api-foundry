import type { RoleHolder, SpaceRole, SpaceRoles, TeamSpaces } from '../../shared/kernel/foundry';

// What the « Droits » screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter. Only an administrator of
// the instance is answered.
export interface RightsGateway {
  teamSpaces(): Promise<TeamSpaces>;
  spaceRoles(space: string): Promise<SpaceRoles>;
  // Each decision answers the roles as they now are.
  giveRole(space: string, holder: RoleHolder, role: SpaceRole): Promise<SpaceRoles>;
  withdrawRole(space: string, holder: RoleHolder): Promise<SpaceRoles>;
}
