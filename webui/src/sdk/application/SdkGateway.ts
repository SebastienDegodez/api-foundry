import type { ApiPage, Catalogue, CatalogueFilter, ClientGenerator, SdkRepositories } from '../../shared/kernel/foundry';

// What the « SDK » panel of an API asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface SdkGateway {
  // The client generator Foundry pins and the packages of its client, the same for every API (FR-411, EP-004-S02).
  clientGenerator(): Promise<ClientGenerator>;
  // The page of the API: its version in force and the address of its mock, which the generated client aims at.
  apiPage(name: string): Promise<ApiPage>;
  // The catalogue the last pass kept, whose entry of the API carries its dated audit, divergences and verified examples.
  catalogue(filter: CatalogueFilter): Promise<Catalogue>;
  // The SDK repositories an administrator gave to Foundry for the API (EP-007), one per language.
  apiSdkRepositories(name: string): Promise<SdkRepositories>;
  // Its initialisation by its owner team: one pull request of the first code, answered with the repositories of the API.
  initialiseSdkRepository(name: string, language: string): Promise<SdkRepositories>;
}
