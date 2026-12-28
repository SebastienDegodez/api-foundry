import type { ApiAgentCard } from '../../shared/kernel/foundry';

// What the tab « Agent » asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface AgentCardGateway {
  // The card of the agent that serves an API, and, for its owner team, what to correct in the one that is not published.
  apiAgentCard(name: string): Promise<ApiAgentCard>;
}
