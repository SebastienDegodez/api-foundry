import { describe, expect, it } from 'vitest';
import { countOf, given, signInAsked, standingOf } from './connecting';

const PAYMENTS = { id: 'payments-team', mayPropose: true };
const LOYALTY = { id: 'loyalty', mayPropose: false };

describe('« Connecter un agent »', () => {
  it('reads what API Foundry MCP asked in the address, all of it or nothing', () => {
    expect(signInAsked('?client_id=foundry-mcp&redirect_uri=https%3A%2F%2Fmcp%2Fback&response_type=code&state=7f'))
      .toEqual({ clientId: 'foundry-mcp', redirectUri: 'https://mcp/back', state: '7f' });
    expect(signInAsked('?client_id=foundry-mcp&state=7f')).toBeNull();
    expect(signInAsked('')).toBeNull();
  });

  it('tells an agent that waits, one already connected and nobody', () => {
    const agents = [{ client: 'claude-code', askedAt: '2027-01-12T09:00:00Z' }];
    expect(standingOf({ agents, spaces: [], hasConnected: true })).toBe('waiting');
    expect(standingOf({ agents: [], spaces: [], hasConnected: true })).toBe('connected');
    expect(standingOf({ agents: [], spaces: [], hasConnected: false })).toBe('nobody');
  });

  it('proposes only where the person does, and reads with it', () => {
    expect(given({ read: false, propose: true }, PAYMENTS)).toEqual({ read: true, propose: true });
    expect(given({ read: true, propose: true }, LOYALTY)).toEqual({ read: true, propose: false });
    expect(given({ read: false, propose: true }, undefined)).toEqual({ read: false, propose: false });
    expect([countOf({ read: false, propose: false }), countOf({ read: true, propose: false }), countOf({ read: true, propose: true })]).toEqual([0, 1, 2]);
  });
});
