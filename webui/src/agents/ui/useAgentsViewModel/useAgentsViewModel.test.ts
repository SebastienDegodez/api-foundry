import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type AgentConnection, type Catalogue } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useAgentsViewModel, type AgentsViewModelInput } from './useAgentsViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.agents.teamContext': "Contexte d'équipe : {0}",
  'ui.agents.permission.catalogue.read': 'lecture du catalogue',
  'ui.agents.tools.count.one': '{0} outil · lecture seule sauf mention',
  'ui.agents.tool.search_apis': 'Cherche une API du catalogue.',
  'ui.agents.use.read': 'lecture',
  'ui.agents.also.llms.txt': 'Index du catalogue pour les agents (llms.txt)'
};

const karim: AgentConnection = {
  address: 'https://foundry.acme.local/mcp/api-foundry/catalogue',
  teamContext: 'checkout-team',
  permissions: ['catalogue.read'],
  tools: [{ name: 'search_apis', use: 'read' }],
  alsoAvailable: ['llms.txt']
};

const catalogue = { apis: [{ name: 'acme-payments', version: '2.3.0', protocol: 'REST', owner: { kind: 'team', teams: ['payments-team'] } }], verifiedAt: null, ageMinutes: null, stale: false, protocols: [], recentChanges: [] } as Catalogue;

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>(done => { resolve = done; });
  return { promise, resolve };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, copyText = vi.fn(async () => undefined)) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ agentConnection: async () => karim, catalogue: async () => catalogue, ...overrides });
  const hook = renderHook((props: Partial<AgentsViewModelInput>) =>
    useAgentsViewModel({ api, labels, onRefusal, onCli: vi.fn(), copyText, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal, copyText };
}

describe('useAgentsViewModel', () => {
  it('AC-01: reads the address of API Foundry MCP, the command that connects Claude Code, the accesses and the tools', async () => {
    const { result } = setup();

    expect(result.current.page).toBeNull();
    await waitFor(() => expect(result.current.page).not.toBeNull());
    expect(result.current.page).toEqual({
      address: 'https://foundry.acme.local/mcp/api-foundry/catalogue',
      command: 'claude mcp add --transport http api-foundry https://foundry.acme.local/mcp/api-foundry/catalogue',
      pills: ["Contexte d'équipe : checkout-team", 'lecture du catalogue'],
      tools: [{ name: 'search_apis', does: 'Cherche une API du catalogue.', use: 'lecture', writes: false }],
      count: '1 outil · lecture seule sauf mention',
      also: [{ key: 'llms.txt', text: 'Index du catalogue pour les agents (llms.txt)', address: 'http://foundry/llms.txt' }]
    });
  });

  it('copies the address where the person pastes it, then says it is copied', async () => {
    const { result, copyText } = setup();
    await waitFor(() => expect(result.current.page).not.toBeNull());

    expect(result.current.copied).toBe(false);
    act(() => result.current.copy());

    await waitFor(() => expect(result.current.copied).toBe(true));
    expect(copyText).toHaveBeenCalledWith('https://foundry.acme.local/mcp/api-foundry/catalogue');
  });

  it('gives the command that writes the sheets of an API, copied apart from the address (P5.4, AC-06)', async () => {
    const { result, copyText } = setup();
    act(() => result.current.copyAgentDoc());
    expect(copyText).not.toHaveBeenCalled();
    await waitFor(() => expect(result.current.agentDoc).toBe('foundry agent-doc acme-payments'));

    act(() => result.current.copyAgentDoc());
    await waitFor(() => expect(result.current.agentDocCopied).toBe(true));
    expect(copyText).toHaveBeenCalledExactlyOnceWith('foundry agent-doc acme-payments');
    expect(result.current.copied).toBe(false);
  });

  it('leaves the command out, and nothing else, when the catalogue has no API to call or cannot be read', async () => {
    const empty = setup({ catalogue: async () => ({ ...catalogue, apis: [] }) });
    const unread = setup({ catalogue: async () => { throw new FoundryRefusal('indisponible', 'Unavailable'); } });
    for (const { result, onRefusal } of [empty, unread]) {
      await waitFor(() => expect(result.current.page).not.toBeNull());
      expect(result.current.agentDoc).toBeNull();
      expect(onRefusal).not.toHaveBeenCalled();
    }
  });

  it('without an address published, gives none to copy and no command', async () => {
    const { result, copyText } = setup({ agentConnection: async () => ({ ...karim, address: null }) });
    await waitFor(() => expect(result.current.page).not.toBeNull());

    expect(result.current.page?.address).toBeNull();
    expect(result.current.page?.command).toBeNull();
    act(() => result.current.copy());
    expect(copyText).not.toHaveBeenCalled();
  });

  it('hands a refusal to the shell and shows no page', async () => {
    const refusal = new FoundryRefusal('réservé', 'Forbidden');
    const { result, onRefusal } = setup({ agentConnection: async () => { throw refusal; } });

    await waitFor(() => expect(onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'Forbidden' })));
    expect(result.current.page).toBeNull();
  });

  it('drops a catalogue that arrives after a new gateway', async () => {
    const late = deferred<Catalogue>();
    const { result, rerender } = setup({ catalogue: () => late.promise });
    const orders = { ...catalogue, apis: catalogue.apis.map(api => ({ ...api, name: 'acme-orders' })) };

    rerender({ api: fakeFoundryApi({ agentConnection: async () => karim, catalogue: async () => orders }) });
    await waitFor(() => expect(result.current.agentDoc).toBe('foundry agent-doc acme-orders'));
    await act(async () => late.resolve(catalogue));
    expect(result.current.agentDoc).toBe('foundry agent-doc acme-orders');
  });

  it('drops an answer that arrives after a new gateway', async () => {
    const late = deferred<AgentConnection>();
    const { result, rerender } = setup({ agentConnection: () => late.promise });
    const second = fakeFoundryApi({ agentConnection: async () => ({ ...karim, teamContext: 'claims-team' }) });

    rerender({ api: second });
    await waitFor(() => expect(result.current.page?.pills[0]).toBe("Contexte d'équipe : claims-team"));
    await act(async () => late.resolve(karim));
    expect(result.current.page?.pills[0]).toBe("Contexte d'équipe : claims-team");
  });
});
