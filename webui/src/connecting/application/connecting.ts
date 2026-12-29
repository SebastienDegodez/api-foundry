import type { AgentSpace, WaitingAgents } from '../../shared/kernel/foundry';
// The page « Connecter un agent » (A6.5) as pure functions.

// What API Foundry MCP asked in the address of the page; null when the person opened it by themselves: there is then nowhere to go on to.
export function signInAsked(search: string): string | null {
  return new URLSearchParams(search).has('client_id') ? search.replace(/^\?/, '') : null;
}

// What the page shows: an agent to connect; one already connected, whose person continues; nobody, as when the link is that of somebody else.
export type Standing = 'waiting' | 'connected' | 'nobody';

export function standingOf({ agents, hasConnected }: WaitingAgents): Standing {
  if (agents.length > 0) {
    return 'waiting';
  }
  return hasConnected ? 'connected' : 'nobody';
}

// The two rights of an agent: to propose includes to read.
export type Ticked = { read: boolean; propose: boolean };

// Propose cannot be ticked where the person only reads; to propose or to administer brings the reading with it.
export function given({ read, propose }: Ticked, space: AgentSpace | undefined, administers: boolean): Ticked {
  const mayPropose = propose && space?.mayPropose === true;
  return { read: read || mayPropose || administers, propose: mayPropose };
}

export const countOf = ({ read, propose }: Ticked): number => Number(read) + Number(propose);
