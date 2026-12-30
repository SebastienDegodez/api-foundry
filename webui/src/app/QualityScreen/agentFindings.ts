// What the contracts lack for an agent as findings of « Quality »: the type « Agents », beside those of the audit. The words
// are those of the score, but never its points: they stay on the page of the API, where each finding leads.
import type { AgentFinding } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { OtherFinding, OtherFindings } from '../../audit/application/otherFindings';

type OpenScore = (apiName: string) => void;

export function agentFindings(label: Label, list: AgentFinding[], onScore?: OpenScore): OtherFindings {
  return { type: 'agents', findings: list.map(finding => findingOf(label, finding, onScore)) };
}

function findingOf(label: Label, { apiName, apiVersion, criterion, count, places }: AgentFinding, onScore?: OpenScore): OtherFinding {
  const several = count > 1;
  return {
    key: `agents:${apiName} ${apiVersion}:${criterion}`,
    apiName,
    apiVersion,
    level: 'warning',
    message: label(`ui.score.improve.${criterion}.${several ? 'many' : 'one'}`, count),
    // The message gives the number of places when there are several.
    where: several ? '' : places[0] ?? '',
    why: label(`ui.score.why.${criterion}`),
    places: several ? places : [],
    notes: several && count > places.length && places.length > 0 ? [label('ui.score.improve.more', count - places.length)] : [],
    rule: label('ui.quality.agents.criterion', label(`ui.score.criterion.${criterion}`)),
    more: onScore ? { text: label('ui.quality.agents.score'), open: () => onScore(apiName) } : null,
    settled: false
  };
}

export function agentNotices(label: Label, { failed }: { failed: boolean }): string[] {
  return failed ? [label('ui.quality.agents.failed')] : [];
}
