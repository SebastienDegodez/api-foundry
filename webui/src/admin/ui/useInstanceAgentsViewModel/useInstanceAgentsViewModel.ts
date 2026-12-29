// The ViewModel of the agents an administrator looks after (A6.10): read, then disconnected one by one. Who may not read them sees nothing of the zone.
import { useCallback, useEffect, useRef, useState } from 'react';
import { administrationText } from '../../../shared/kernel/agentAdministration';
import { agentName, isGone, lastActivity } from '../../../shared/kernel/agentsInService';
import { isNotTheirs } from '../../../shared/application/personalTokens';
import type { AgentInService } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { useAgentHistory, type AgentHistoryViewModel } from '../../../shared/useAgentHistory/useAgentHistory';
import { useTokenRevocation, type RevocableRow, type TokenRevocation } from '../../../shared/useTokenRevocation/useTokenRevocation';
import type { AdminGateway } from '../../application/AdminGateway';

export type InstanceAgentRow = RevocableRow & { person: string; space: string; rights: string; activity: string; history: string };

export type InstanceAgentsViewModel = {
  label: Label;
  // Null when Foundry cannot read them.
  rows: InstanceAgentRow[] | null;
  refusal: string | null;
  disconnection: TokenRevocation;
  history: AgentHistoryViewModel;
};

export function useInstanceAgentsViewModel({ api, labels }: { api: AdminGateway; labels: Labels }): InstanceAgentsViewModel | null {
  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  const [agents, setAgents] = useState<AgentInService[] | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // The last reading asked: a former one that answers later is dropped.
  const asked = useRef(0);

  const reload = useCallback(() => {
    const mine = ++asked.current;
    const told = (read: AgentInService[] | null, refused: Refusal | null) => {
      if (mine === asked.current) {
        setAgents(read);
        setRefusal(refused);
      }
    };
    api.instanceAgents().then(read => told(read.agents, null), (error: unknown) => told(null, refusalOf(error)));
  }, [api]);

  useEffect(() => {
    reload();
    return () => {
      asked.current++;
    };
  }, [reload]);

  const disconnection = useTokenRevocation({ texts: 'ui.myAgents.disconnect', label, labels, source: api, revoke: id => api.disconnectAgent(id), onRevoked: reload, onRefused: refused => isGone(refused) && reload() });
  const rows = agents && agents.map(agent => {
    const name = agentName(label, agent);
    const { space, mayPropose } = agent.rights;
    return {
      id: agent.id, name, person: agent.person, space, rights: [label(mayPropose ? 'ui.myAgents.readsAndProposes' : 'ui.connectAgent.read'), administrationText(label, agent.rights)].filter(Boolean).join(' · '),
      activity: lastActivity(label, agent), revoke: label('ui.myAgents.disconnect.titleOf', name, agent.person),
      history: label('ui.agentHistory.open.titleOf', name, agent.person)
    };
  });
  const history = useAgentHistory({ label, labels, agents: rows, source: api });
  if (!agents && (!refusal || isNotTheirs(refusal.reason))) {
    return null;
  }
  return {
    label,
    rows,
    refusal: refusal && refusalText(labels, refusal),
    disconnection,
    history
  };
}
