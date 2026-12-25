import { describe, expect, it } from 'vitest';
import type { AgentConnection } from '../../shared/kernel/foundry';
import { accessPills, alsoAvailable, connectCommand, toolRows, toolsCount } from './agents';

const labels = {
  'ui.agents.teamContext': "Contexte d'équipe : {0}",
  'ui.agents.permission.catalogue.read': 'lecture du catalogue',
  'ui.agents.permission.proposals.review': 'propositions en revue',
  'ui.agents.tools.count.one': '{0} outil · lecture seule sauf mention',
  'ui.agents.tools.count.many': '{0} outils · lecture seule sauf mention',
  'ui.agents.tool.search_apis': 'Cherche une API du catalogue par besoin, champ ou équipe.',
  'ui.agents.tool.get_operation': 'Lit une opération d’une API.',
  'ui.agents.use.read': 'lecture',
  'ui.agents.use.review': 'revue humaine',
  'ui.agents.also.llms.txt': 'Index du catalogue pour les agents (llms.txt)',
  'ui.agents.also.context.md': 'Contexte Markdown de chaque API, sur sa page'
};

const karim: AgentConnection = {
  address: 'https://foundry.acme.local/mcp/api-foundry/catalogue',
  teamContext: 'checkout-team',
  permissions: ['catalogue.read'],
  tools: [{ name: 'search_apis', use: 'read' }],
  alsoAvailable: ['llms.txt', 'context.md']
};

describe('the page « Pour les agents »', () => {
  it("AC-03: gives the accesses of the agent as pills, « Contexte d'équipe : checkout-team » then the reading of the catalogue", () => {
    expect(accessPills(labels, karim)).toEqual(["Contexte d'équipe : checkout-team", 'lecture du catalogue']);
  });

  it('gives no team context while the person works in no team space, then each permission Foundry grants the agent', () => {
    expect(accessPills(labels, { ...karim, teamContext: null, permissions: ['catalogue.read', 'proposals.review'] }))
      .toEqual(['lecture du catalogue', 'propositions en revue']);
  });

  it('AC-maquette-2: lists only the tools the server exposes, the name in code, what it does and its use', () => {
    expect(toolRows(labels, karim)).toEqual([
      { name: 'search_apis', does: 'Cherche une API du catalogue par besoin, champ ou équipe.', use: 'lecture', review: false }
    ]);
    expect(toolsCount(labels, karim)).toBe('1 outil · lecture seule sauf mention');
  });

  it('lists the tool that reads an operation, in reading', () => {
    expect(toolRows(labels, { ...karim, tools: [{ name: 'get_operation', use: 'read' }] })).toEqual([
      { name: 'get_operation', does: 'Lit une opération d’une API.', use: 'lecture', review: false }
    ]);
  });

  it('marks a tool that writes « revue humaine » and counts the tools in the plural', () => {
    const tools = [{ name: 'search_apis', use: 'read' as const }, { name: 'propose_contract_change', use: 'review' as const }];
    expect(toolRows(labels, { ...karim, tools }).map(row => [row.name, row.use, row.review]))
      .toEqual([['search_apis', 'lecture', false], ['propose_contract_change', 'revue humaine', true]]);
    expect(toolsCount(labels, { ...karim, tools })).toBe('2 outils · lecture seule sauf mention');
  });

  it('AC-maquette-1: shows « Aussi disponible » only for what the portal serves, the index of the catalogue with its address', () => {
    expect(alsoAvailable(labels, karim, 'http://foundry/llms.txt')).toEqual([
      { key: 'llms.txt', text: 'Index du catalogue pour les agents (llms.txt)', address: 'http://foundry/llms.txt' },
      { key: 'context.md', text: 'Contexte Markdown de chaque API, sur sa page', address: null }
    ]);
    expect(alsoAvailable(labels, { ...karim, alsoAvailable: [] }, 'http://foundry/llms.txt')).toEqual([]);
  });

  it('writes the command that adds the server to Claude Code, by its address alone, and none without an address', () => {
    expect(connectCommand(karim)).toBe('claude mcp add --transport http api-foundry https://foundry.acme.local/mcp/api-foundry/catalogue');
    expect(connectCommand({ ...karim, address: null })).toBeNull();
  });
});
