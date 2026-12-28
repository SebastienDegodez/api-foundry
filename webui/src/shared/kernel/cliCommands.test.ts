import { describe, expect, it } from 'vitest';
import { agentDocCommand, callableApis, firstApi } from './cliCommands';
import type { Catalogue, CatalogueApi } from './foundry';

const api = (name: string, protocol = 'REST', kind = 'team', reviewed = 0) => ({ name, protocol, owner: { kind, teams: [] }, examples: { reviewed } }) as unknown as CatalogueApi;

describe('what the pages say of the command line', () => {
  it('calls the REST APIs a team owns, and opens on the first with reviewed examples', () => {
    const apis = callableApis({ apis: [api('events', 'EVENT'), api('common', 'REST', 'common'), api('orders'), api('payments', 'REST', 'team', 3)] } as Catalogue);
    expect(apis.map(found => found.name)).toEqual(['orders', 'payments']);
    expect(firstApi(apis)).toBe('payments');
    expect(firstApi(apis.slice(0, 1))).toBe('orders');
    expect(firstApi([])).toBeNull();
  });

  it('quotes the name of the API for the shell', () => {
    expect(agentDocCommand('acme-payments')).toBe('foundry agent-doc acme-payments');
    expect(agentDocCommand('Order API')).toBe("foundry agent-doc 'Order API'");
  });
});
