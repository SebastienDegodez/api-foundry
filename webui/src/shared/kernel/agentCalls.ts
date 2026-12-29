import type { AgentCall } from './foundry';
import type { Label, Labels } from './labels';
import { dayAndTime } from './written';
// What an agent did as the pages write it (A6.11).

export type AgentCallRow = { key: string; when: string; action: string; target: string; right: string; outcome: AgentCall['outcome']; result: string };

const RIGHTS = { reading: 'ui.connectAgent.read', generation: 'ui.connectAgent.propose', administration: 'ui.agentAdministration.title' };

// The label of an operation: « GET /api/portal/apis/{name}/context.md » is ui.agentCall.get.portal.apis.name.context.md.
const keyOf = (operation: string) => `ui.agentCall.${operation.toLowerCase().replace(' /api/', '.').replace(/[^a-z0-9]+/g, '.').replace(/\.$/, '')}`;

// An operation no agent is given has no name of its own: it is written as the contract writes it.
function actionText(label: Label, labels: Labels, operation: string): string {
  if (operation === 'unknown') {
    return label('ui.agentHistory.unknown');
  }
  const key = keyOf(operation);
  return key in labels ? label(key) : label('ui.agentHistory.other', operation);
}

export const agentCallRows = (label: Label, labels: Labels, calls: AgentCall[]): AgentCallRow[] => calls.map(({ at, operation, target, right, outcome }, index) => ({
  key: `${at}-${index}`,
  when: label('ui.myAgents.activity.at', ...(dayAndTime(at) ?? [at, ''])),
  action: actionText(label, labels, operation),
  target: target ?? label('ui.agentHistory.noTarget'),
  right: label(right ? RIGHTS[right] : 'ui.agentHistory.noRight'),
  outcome,
  result: label(`ui.agentHistory.${outcome}`)
}));
