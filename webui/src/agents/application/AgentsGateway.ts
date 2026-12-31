import type { AgentConnection, Catalogue, CatalogueFilter } from '../../shared/kernel/foundry';

// What the page « Connecter un agent » asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface AgentsGateway {
  // The address of API Foundry MCP the instance publishes, the accesses an agent the person connects receives, the tools
  // the server exposes and what else an agent reads of the portal; never a token.
  agentConnection(): Promise<AgentConnection>;
  // The catalogue the last pass kept: the API whose sheets the page gives the command of.
  catalogue(filter: CatalogueFilter): Promise<Catalogue>;
  // Where the index of the catalogue for agents (llms.txt) is read.
  catalogueIndexUrl(): string;
}
