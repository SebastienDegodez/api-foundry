import type { ConnectedAgent, WaitingAgents } from '../../shared/kernel/foundry';

// What the page « Connecter un agent » asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface ConnectingGateway {
  waitingAgents(): Promise<WaitingAgents>;
  connectAgent(agent: ConnectedAgent): Promise<void>;
  refuseAgent(client: string): Promise<void>;
  // Where the browser goes once the agent is connected, for API Foundry MCP to receive the token of the person.
  agentSignIn(asked: AgentSignInRequest): Promise<string>;
}

// What API Foundry MCP put in the address of the page, which goes on to the identity provider as it is.
export type AgentSignInRequest = { clientId: string; redirectUri: string; state: string };
