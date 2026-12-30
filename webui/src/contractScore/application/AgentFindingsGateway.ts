import type { AgentFinding } from '../../shared/kernel/foundry';

// What the list of the findings for the agents asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface AgentFindingsGateway {
  // What the contracts of the team space lack for an agent, that their audit does not tell.
  agentFindings(): Promise<AgentFinding[]>;
}
