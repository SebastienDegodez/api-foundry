import type { AgentsInService, WaitingAgents } from '../../shared/kernel/foundry';

// What the page « Mes agents » asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface MyAgentsGateway {
  myAgents(): Promise<AgentsInService>;
  letAgentPropose(id: string, mayPropose: boolean): Promise<void>;
  disconnectAgent(id: string): Promise<void>;
  waitingAgents(): Promise<WaitingAgents>;
}
