import type { AiProviders, AiUsage, Catalogue, CatalogueFilter, SdkRepositories } from '../../shared/kernel/foundry';

// What the Administration screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface AdminGateway {
  // Only an administrator reads them.
  aiProviders(): Promise<AiProviders>;
  aiUsage(): Promise<AiUsage>;
  // Every SDK repository given to Foundry, and the gift of one for an API in a language (EP-007).
  sdkRepositories(): Promise<SdkRepositories>;
  giveSdkRepository(name: string, language: string, repository: string): Promise<SdkRepositories>;
  // The catalogue, whose APIs are those an SDK repository is given for.
  catalogue(filter: CatalogueFilter): Promise<Catalogue>;
}
