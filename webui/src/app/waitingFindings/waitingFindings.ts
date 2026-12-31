// The findings to handle on the contracts of the team, counted once for the menu and for the Overview: those of the audit, what
// the contracts lack for an agent and the divergences of the traffic, by type as « Quality » lists them.
import type { AgentFindings } from '../../contractScore/ui/useAgentFindings/useAgentFindings';
import type { Divergences } from '../../divergences/ui/useDivergences';
import { levels, sizeOf, typeName } from '../../audit/application/audit';
import { totalOf, typesWith } from '../../audit/application/otherFindings';
import type { WaitingFindings } from '../../overview/application/waiting';
import type { Label } from '../../shared/kernel/labels';
import { agentFindings } from '../QualityScreen/agentFindings';
import { trafficFindings } from '../QualityScreen/trafficFindings';
import type { Audits } from '../useAudits';

export type FindingSources = {
  audits: Pick<Audits, 'overview' | 'failed'>;
  agents: Pick<AgentFindings, 'list' | 'read' | 'failed'>;
  divergences: Pick<Divergences, 'list' | 'followUps' | 'failed'>;
};

export function waitingFindings(label: Label, { audits, agents, divergences }: FindingSources): WaitingFindings {
  const types = typesWith(audits.overview?.types ?? [], [agentFindings(label, agents.list), trafficFindings(label, divergences)]);
  const total = totalOf(types);
  return {
    reading: readingOf({ audits, agents, divergences }),
    audited: (audits.overview?.contracts.length ?? 0) > 0,
    total: sizeOf(total),
    levels: levels(label, total).map(level => level.text).join(' · '),
    types: types.map(tally => ({ type: tally.type, name: typeName(label, tally.type), count: sizeOf(tally) }))
  };
}

function readingOf({ audits, agents, divergences }: FindingSources): WaitingFindings['reading'] {
  if (audits.failed || agents.failed || divergences.failed) {
    return 'partial';
  }
  return audits.overview && agents.read && divergences.list ? 'complete' : 'pending';
}
