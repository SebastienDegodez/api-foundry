// The page « Connecter un agent » (EP-002-S03, FR-206, NFR-04) as pure functions: the accesses an agent the person connects
// receives, the tools API Foundry MCP exposes, what else an agent reads of the portal, and the command that adds the server
// to Claude Code. Foundry decides each of them: the page only writes its answer, and never shows a token.
import type { AgentConnection } from '../../shared/kernel/foundry';
import { agentDocCommand, callableApis, firstApi } from '../../shared/kernel/cliCommands';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import type { AgentsGateway } from './AgentsGateway';

// A tool of the server: its name in code, what it does, its use (« lecture », « revue humaine » when a person reviews what it proposes, or
// « modifie, sur droit donné » when it administers), and whether it writes something.
export type ToolRow = { name: string; does: string; use: string; writes: boolean };
// An item of « Aussi disponible », with its address when it has one of its own (the index of the catalogue).
export type AlsoItem = { key: string; text: string; address: string | null };

// The name under which Claude Code knows the server.
const SERVER_NAME = 'api-foundry';

// The pills of « Accès »: the team context the agent reads (« Contexte d'équipe : checkout-team », that of the team space
// the person works in, none when they work in none), then each permission Foundry grants the agent.
export function accessPills(labels: Labels, connection: AgentConnection): string[] {
  const teamContext = connection.teamContext === null ? [] : [labelOf(labels, 'ui.agents.teamContext', connection.teamContext)];
  return [...teamContext, ...connection.permissions.map(permission => labelOf(labels, `ui.agents.permission.${permission}`))];
}

// One row per tool the server exposes, in the order Foundry gives them.
export function toolRows(labels: Labels, connection: AgentConnection): ToolRow[] {
  return connection.tools.map(tool => ({
    name: tool.name,
    does: labelOf(labels, `ui.agents.tool.${tool.name}`),
    use: labelOf(labels, `ui.agents.use.${tool.use}`),
    writes: tool.use !== 'read'
  }));
}

// « 1 outil · lecture seule sauf mention ».
export function toolsCount(labels: Labels, connection: AgentConnection): string {
  const count = connection.tools.length;
  return labelOf(labels, count === 1 ? 'ui.agents.tools.count.one' : 'ui.agents.tools.count.many', count);
}

// « Aussi disponible »: only what the portal serves; the index of the catalogue links to its address.
export function alsoAvailable(labels: Labels, connection: AgentConnection, index: string): AlsoItem[] {
  return connection.alsoAvailable.map(key => ({
    key,
    text: labelOf(labels, `ui.agents.also.${key}`),
    address: key === 'llms.txt' ? index : null
  }));
}

// The command that adds the server to Claude Code, by its address alone; none while the instance publishes no address.
export function connectCommand(connection: AgentConnection): string | null {
  return connection.address === null ? null : `claude mcp add --transport http ${SERVER_NAME} ${connection.address}`;
}

// The command that writes the sheets of an API for an agent (P5.4), with an API of the catalogue; none when the command line calls none.
export async function readAgentDocCommand(gateway: Pick<AgentsGateway, 'catalogue'>): Promise<string | null> {
  const api = firstApi(callableApis(await gateway.catalogue({ scope: 'all', protocol: null })));
  return api === null ? null : agentDocCommand(api);
}
