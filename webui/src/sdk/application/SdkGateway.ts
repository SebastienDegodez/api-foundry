import type { ApiPage, ClientGenerator } from '../../shared/kernel/foundry';

// What the « SDK » panel of an API asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface SdkGateway {
  // The client generator Foundry pins and the packages of its client, the same for every API (FR-411, EP-004-S02).
  clientGenerator(): Promise<ClientGenerator>;
  // The page of the API: its version in force and the address of its mock, which the generated client aims at.
  apiPage(name: string): Promise<ApiPage>;
}
