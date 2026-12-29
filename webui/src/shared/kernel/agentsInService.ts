import type { AgentInService } from './foundry';
import type { Label, Refusal } from './labels';
import { dayAndTime } from './written';
// The agents connected as « Mes agents » and the Administration write them (A6.10). Foundry decides what each may do: the pages show its answers.

// The name of a program whose identity provider names none.
const UNNAMED = '-';

export const agentName = (label: Label, { client }: Pick<AgentInService, 'client'>): string => (client === UNNAMED ? label('ui.myAgents.unnamed') : client);

// Up to an hour late: the pages say it beside the list. None kept does not say that the agent never called; unknown says that what was kept
// cannot be read.
export function lastActivity(label: Label, { lastUsedAt, lastUseUnknown }: AgentInService): string {
  if (lastUseUnknown) {
    return label('ui.myAgents.activity.unknown');
  }
  const used = dayAndTime(lastUsedAt);
  return used ? label('ui.myAgents.activity.at', ...used) : label('ui.myAgents.activity.none');
}

// Disconnected elsewhere since the page read it, by its person or an administrator: the list is read again.
export const isGone = ({ reason }: Pick<Refusal, 'reason'>): boolean => reason === 'AgentNotFound';
