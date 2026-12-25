import type { AiProviders, AiUsage, BuiltFile, Catalogue, CatalogueFilter, PartnerCompanies, PartnerCompanyDeclaration, PartnerCompanyForm, PartnerCompanyImported, SandboxRepository, SdkRepositories, TeamSpaces } from '../../shared/kernel/foundry';

// What the Administration screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface AdminGateway {
  // Only an administrator reads them.
  aiProviders(): Promise<AiProviders>;
  aiUsage(): Promise<AiUsage>;
  // Every SDK repository given to Foundry, and the gift of one for an API in a language (EP-007).
  sdkRepositories(): Promise<SdkRepositories>;
  giveSdkRepository(name: string, language: string, given: { forge: string; repository: string }): Promise<SdkRepositories>;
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
  // The catalogue, whose APIs are those an SDK repository is given for.
  catalogue(filter: CatalogueFilter): Promise<Catalogue>;
}
