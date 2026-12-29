import type { AdministrationGiven, AgentHistory, AgentsInService, WaitingAgents } from '../../shared/kernel/foundry';

// What the page « Mes agents » asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface MyAgentsGateway {
  myAgents(): Promise<AgentsInService>;
  letAgentPropose(id: string, mayPropose: boolean): Promise<void>;
  giveAgentAdministration(id: string, given: AdministrationGiven): Promise<void>;
  withdrawAgentAdministration(id: string): Promise<void>;
  disconnectAgent(id: string): Promise<void>;
  // What an agent did, a page of it, the first by default (A6.11).
  agentHistory(id: string, page: number): Promise<AgentHistory>;
  waitingAgents(): Promise<WaitingAgents>;
}
