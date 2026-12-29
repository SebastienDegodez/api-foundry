import { describe, expect, it } from 'vitest';
import { countOf, given, signInAsked, standingOf } from './connecting';

const PAYMENTS = { id: 'payments-team', mayPropose: true, managesRoles: false, managedApis: [] };
const LOYALTY = { id: 'loyalty', mayPropose: false, managesRoles: false, managedApis: [] };

describe('« Connecter un agent »', () => {
  it('reads what API Foundry MCP asked in the address, as it wrote it', () => {
    expect(signInAsked('?client_id=foundry-mcp&redirect_uri=https%3A%2F%2Fmcp%2Fback&code_challenge=x')).toBe('client_id=foundry-mcp&redirect_uri=https%3A%2F%2Fmcp%2Fback&code_challenge=x');
    expect(signInAsked('')).toBeNull();
  });

  it('tells an agent that waits, one already connected and nobody', () => {
    const agents = [{ client: 'claude-code', askedAt: '2027-01-12T09:00:00Z' }];
    expect(standingOf({ agents, spaces: [], hasConnected: true })).toBe('waiting');
    expect(standingOf({ agents: [], spaces: [], hasConnected: true })).toBe('connected');
    expect(standingOf({ agents: [], spaces: [], hasConnected: false })).toBe('nobody');
  });

  it('proposes only where the person does, and reads with it', () => {
    expect(given({ read: false, propose: true }, PAYMENTS, false)).toEqual({ read: true, propose: true });
    expect(given({ read: true, propose: true }, LOYALTY, false)).toEqual({ read: true, propose: false });
    expect(given({ read: false, propose: true }, undefined, false)).toEqual({ read: false, propose: false });
    expect(given({ read: false, propose: false }, LOYALTY, true)).toEqual({ read: true, propose: false });
    expect([countOf({ read: false, propose: false }), countOf({ read: true, propose: false }), countOf({ read: true, propose: true })]).toEqual([0, 1, 2]);
  });
});
