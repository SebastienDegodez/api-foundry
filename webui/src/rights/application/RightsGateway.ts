import type { ApiRight, ApiRights, ExplainedApiRights, IssuedTokens, JoinRequests, RoleHolder, SpaceRole, SpaceRoles, TeamSpaces } from '../../shared/kernel/foundry';

// What the « Droits » screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter. The members of
// a team space are answered; its administrators and those of the instance change it.
export interface RightsGateway {
  teamSpaces(): Promise<TeamSpaces>;
  spaceRoles(space: string): Promise<SpaceRoles>;
  // The requests to join a team space that wait for an answer of the person (A2.11), whatever the space shown.
  joinRequests(): Promise<JoinRequests>;
  acceptJoinRequest(id: string, role: SpaceRole): Promise<JoinRequests>;
  refuseJoinRequest(id: string): Promise<JoinRequests>;
  // Each decision answers the roles as they now are.
  giveRole(space: string, holder: RoleHolder, role: SpaceRole): Promise<SpaceRoles>;
  withdrawRole(space: string, holder: RoleHolder): Promise<SpaceRoles>;
  // The rights given on a single API of a team space, each decision on them, and why each one has their right on it.
  apiRights(space: string): Promise<ApiRights>;
  explainedApiRights(space: string, api: string): Promise<ExplainedApiRights>;
  giveApiRight(space: string, holder: RoleHolder, api: string, right: ApiRight): Promise<ApiRights>;
  withdrawApiRight(space: string, holder: RoleHolder, api: string): Promise<ApiRights>;
  // The personal tokens created for a team space, and one revoked, by who administers it (A6.4).
  spaceTokens(space: string): Promise<IssuedTokens>;
  revokePersonalToken(id: string): Promise<void>;
}
