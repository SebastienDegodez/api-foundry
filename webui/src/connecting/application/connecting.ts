import type { AgentSpace, WaitingAgents } from '../../shared/kernel/foundry';
import type { AgentSignInRequest } from './ConnectingGateway';
// The page « Connecter un agent » (A6.5) as pure functions.

// What API Foundry MCP asked in the address of the page; null when the person opened it by themselves: there is then nowhere to go on to.
export function signInAsked(search: string): AgentSignInRequest | null {
  const asked = new URLSearchParams(search);
  const [clientId, redirectUri, state] = [asked.get('client_id'), asked.get('redirect_uri'), asked.get('state')];
  return clientId && redirectUri && state ? { clientId, redirectUri, state } : null;
}

// What the page shows: an agent to connect; one already connected, whose person only goes on; nobody, as when the link is that of somebody else.
export type Standing = 'waiting' | 'connected' | 'nobody';

export function standingOf({ agents, hasConnected }: WaitingAgents): Standing {
  if (agents.length > 0) {
    return 'waiting';
  }
  return hasConnected ? 'connected' : 'nobody';
}

// The two rights of an agent: to propose includes to read.
export type Ticked = { read: boolean; propose: boolean };

// Propose cannot be ticked where the person only reads; it brings the reading with it.
export function given({ read, propose }: Ticked, space: AgentSpace | undefined): Ticked {
  const mayPropose = propose && space?.mayPropose === true;
  return { read: read || mayPropose, propose: mayPropose };
}

export const countOf = ({ read, propose }: Ticked): number => Number(read) + Number(propose);
