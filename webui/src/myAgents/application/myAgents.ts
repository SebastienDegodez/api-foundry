import { administrationText } from '../../shared/kernel/agentAdministration';
import { agentName, lastActivity } from '../../shared/kernel/agentsInService';
import type { AgentInService } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { dayAndTime } from '../../shared/kernel/written';
// The page « Mes agents » (A6.10) as pure functions.

export type AgentRow = {
  id: string;
  name: string;
  // « payments-team · droits donnés le 2027-01-12 ».
  given: string;
  activity: string;
  mayPropose: boolean;
  // Whether it proposes, in a word, and what the button does about it: « Retirer à claude-code : Proposer des exemples et des changements de contrat ».
  proposes: string;
  change: string;
  changeTitle: string;
  // « Gérer cart-api, jusqu'au 2027-01-19 »; null when it administers nothing. Then what the buttons do about it.
  administers: string | null;
  space: string;
  withdrawAdministration: string;
  giveAdministration: string;
  // « Déconnecter claude-code ».
  revoke: string;
  // « Ce que claude-code a fait ».
  history: string;
};

// The agents of the person; « spaceOf » writes a team space.
export const agentRows = (label: Label, agents: AgentInService[], spaceOf: (space: string) => string): AgentRow[] => agents.map(agent => {
  const { space, mayPropose, givenAt } = agent.rights;
  const name = agentName(label, agent);
  const change = mayPropose ? 'withdraw' : 'give';
  return {
    id: agent.id,
    name,
    given: label('ui.myAgents.given', spaceOf(space), dayAndTime(givenAt)?.[0]),
    activity: label('ui.myAgents.activity.line', lastActivity(label, agent)),
    mayPropose,
    proposes: label(mayPropose ? 'ui.myAgents.held' : 'ui.myAgents.notHeld'),
    change: label(`ui.myAgents.${change}`),
    changeTitle: label(`ui.myAgents.${change}.title`, name),
    administers: administrationText(label, agent.rights),
    space,
    withdrawAdministration: label('ui.myAgents.administration.withdraw.title', name),
    giveAdministration: label('ui.myAgents.administration.give.title', name),
    revoke: label('ui.myAgents.disconnect.title', name),
    history: label('ui.agentHistory.open.title', name)
  };
});

// « 1 agent attend votre réponse »; null when none waits.
export function waitingText(label: Label, count: number): string | null {
  if (count === 0) {
    return null;
  }
  return count === 1 ? label('ui.myAgents.waiting.one') : label('ui.myAgents.waiting.many', count);
}
