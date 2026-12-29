import type { ConnectedAgent, WaitingAgents } from '../../shared/kernel/foundry';

// What the page « Connecter un agent » asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface ConnectingGateway {
  waitingAgents(): Promise<WaitingAgents>;
  connectAgent(agent: ConnectedAgent): Promise<void>;
  refuseAgent(client: string): Promise<void>;
  // Where the browser goes once the agent is connected, for API Foundry MCP to receive the token of the person: « asked », what it wrote in the query.
  agentSignIn(asked: string): Promise<string>;
}
