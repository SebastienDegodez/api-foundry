import type { AgentConnection } from '../../shared/kernel/foundry';

// What the page « Pour les agents » asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface AgentsGateway {
  // The address of API Foundry MCP the instance publishes, the accesses an agent the person connects receives, the tools
  // the server exposes and what else an agent reads of the portal; never a token.
  agentConnection(): Promise<AgentConnection>;
  // Where the index of the catalogue for agents (llms.txt) is read.
  catalogueIndexUrl(): string;
}
