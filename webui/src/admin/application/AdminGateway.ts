import type { AgentHistory, AgentsInService, AiProviders, AiUsage, ApiAssignments, ApiClaims, ApiDeletions, BuiltFile, Catalogue, CatalogueFilter, ClientGenerator, IdentityProvider, IssuedTokens, OtherTeamValidation, PartnerCompanies, PartnerCompanyDeclaration, PartnerCompanyForm, PartnerCompanyImported, SandboxRepository, SdkRepositories, SpaceArchives, SpaceRestored, SpaceRepositories, TeamSpaces, TokenPolicyChange, TokenPolicyJournal, TrustedForges, TrustedPipelines } from '../../shared/kernel/foundry';

// What the Administration screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface AdminGateway {
  // Only an administrator reads them.
  aiProviders(): Promise<AiProviders>;
  aiUsage(): Promise<AiUsage>;
  // Every SDK repository given to Foundry, and the gift of one for an API in a language (EP-007).
  sdkRepositories(): Promise<SdkRepositories>;
  giveSdkRepository(name: string, language: string, given: { forge: string; repository: string }): Promise<SdkRepositories>;
  // The languages the instance offers, those of the SDK repositories among them.
  clientGenerator(): Promise<ClientGenerator>;
  // Every partner company, and the declaration of one by its identity issuer and its administrator (FR-603).
  partnerCompanies(): Promise<PartnerCompanies>;
  declarePartnerCompany(company: PartnerCompanyDeclaration): Promise<PartnerCompanies>;
  // The change and the withdrawal of a declared one, named by its slug, as it was read at that revision.
  changePartnerCompany(company: string, form: PartnerCompanyForm): Promise<PartnerCompanies>;
  withdrawPartnerCompany(company: string, revision: string): Promise<PartnerCompanies>;
  // The file of a declared one and of the APIs open to it, then that file, as it is, to declare it again: its openings are proposed
  // to the teams that own the APIs (FR-601).
  exportPartnerCompany(company: string): Promise<BuiltFile>;
  importPartnerCompany(file: Blob): Promise<PartnerCompanyImported>;
  // The git repository the mocks of the partner companies come through, on GitHub, and its declaration (FR-604).
  sandboxRepository(): Promise<SandboxRepository>;
  declareSandboxRepository(repository: string): Promise<SandboxRepository>;
  // Every team space, and the creation and the name of one (A2.2).
  teamSpaces(): Promise<TeamSpaces>;
  createTeamSpace(space: string, name: string): Promise<TeamSpaces>;
  renameTeamSpace(space: string, name: string): Promise<TeamSpaces>;
  // The repositories of a team space (A2.8), and one attached to it or detached from it, by an administrator of the instance: each
  // answers them as they now are. A repository of other spaces is refused with their names until « confirmed » gives them, and one whose
  // detachment takes APIs away from partners with these, then with the keys that « confirmed » gives back.
  spaceRepositories(space: string): Promise<SpaceRepositories>;
  attachRepository(space: string, repository: { forge: string; repository: string }, confirmed: string[]): Promise<SpaceRepositories>;
  detachRepository(space: string, repository: { forge: string; repository: string }, confirmed: string[]): Promise<SpaceRepositories>;
  // The team spaces archived (A2.2), one archived and one restored, by an administrator of the instance: each answers them as they now are.
  // A space that owns APIs is refused with their names.
  spaceArchives(): Promise<SpaceArchives>;
  archiveSpace(space: string): Promise<SpaceArchives>;
  restoreSpace(space: string): Promise<SpaceRestored>;
  // The assignments of the APIs to the team spaces (A4.1), one made, or moved to another space, and one withdrawn, by an administrator
  // of the instance: each answers them as they now are. An API open to partner companies is refused with their names until
  // « confirmed » gives the slug of each.
  apiAssignments(): Promise<ApiAssignments>;
  assignApi(api: string, space: string, confirmed: string[]): Promise<ApiAssignments>;
  withdrawApiAssignment(api: string, confirmed: string[]): Promise<ApiAssignments>;
  // The claims of the team spaces on the APIs without owner (A4.5), one validated, which gives the API to its space, and one refused: each
  // answers those left. An API open to partner companies is refused with their names until « confirmed » gives the slug of each.
  apiClaims(): Promise<ApiClaims>;
  validateApiClaim(id: string, confirmed: string[]): Promise<ApiClaims>;
  refuseApiClaim(id: string): Promise<ApiClaims>;
  // Whether a person of another team may validate a claim (A4.7), and the decision about it: each answers it with its journal.
  otherTeamValidation(): Promise<OtherTeamValidation>;
  decideOtherTeamValidation(active: boolean): Promise<OtherTeamValidation>;
  // The APIs deleted from the catalogue (A2.9), one deleted and one restored, by an administrator of the instance: each answers them as they
  // now are. An API partner companies read, or will read again, is refused with their names until « confirmed » gives the slug of each.
  apiDeletions(): Promise<ApiDeletions>;
  deleteApi(api: string, confirmed: string[]): Promise<ApiDeletions>;
  restoreApi(api: string, confirmed: string[]): Promise<ApiDeletions>;
  // The identity provider and what it sent of the person who asks, for an administrator of the instance (A1.7).
  identityProvider(): Promise<IdentityProvider>;
  // The organisations of Azure DevOps whose pipelines Foundry trusts (EP-007), one declared by its name and its identifier, once its
  // issuer answered, and one withdrawn, by an administrator of the instance: each answers them as they now are.
  trustedForges(): Promise<TrustedForges>;
  declareForge(name: string, organisation: string): Promise<TrustedForges>;
  withdrawForge(organisation: string): Promise<TrustedForges>;
  // The pipelines trusted with the contract of every API (EP-007), and that of a repository of GitHub authorised for an API or revoked.
  trustedPipelines(): Promise<TrustedPipelines>;
  authorisePipeline(name: string, repository: string): Promise<TrustedPipelines>;
  revokePipeline(name: string, repository: string): Promise<TrustedPipelines>;
  // What the instance allows its personal tokens (A6.2), and a change of what it names alone: each answers the policy and its journal.
  tokenPolicy(): Promise<TokenPolicyJournal>;
  changeTokenPolicy(change: TokenPolicyChange): Promise<TokenPolicyJournal>;
  // Every personal token of the instance, and one revoked (A6.4).
  instanceTokens(): Promise<IssuedTokens>;
  // The agents connected to the instance and whose each is, and one of them disconnected (A6.10).
  instanceAgents(): Promise<AgentsInService>;
  disconnectAgent(id: string): Promise<void>;
  // What an agent did, a page of it, the first by default (A6.11).
  agentHistory(id: string, page: number): Promise<AgentHistory>;
  revokePersonalToken(id: string): Promise<void>;
  // The catalogue, whose APIs are those an SDK repository is given for.
  catalogue(filter: CatalogueFilter): Promise<Catalogue>;
}
