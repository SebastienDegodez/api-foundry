// The divergences of the traffic as findings of « Quality »: the type « Traffic », beside those of the audit. Foundry found
// and classified each of them; what the team decided comes with it, and one it ignores is no longer to follow.
import type { DivergenceFollowUps, FieldDivergenceList } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { OtherFinding, OtherFindings } from '../../audit/application/otherFindings';
import { divergenceRows, findingText, impactText, observedText, placeText, type DivergenceRow } from '../../divergences/application/divergences';
import { followUpOf, isOpen, stateText } from '../../divergences/application/followUp';

type Reading = { list: FieldDivergenceList | null; followUps: DivergenceFollowUps | null };

export function trafficFindings(label: Label, { list, followUps }: Reading): OtherFindings {
  return { type: 'traffic', findings: divergenceRows(list).map(row => ({
    ...findingOf(label, row, followUps), rule: label('ui.quality.traffic.rule', row.divergence.rule, list?.algorithm ?? '')
  })) };
}

function findingOf(label: Label, row: DivergenceRow, followUps: DivergenceFollowUps | null): Omit<OtherFinding, 'rule'> {
  const { divergence } = row;
  const followUp = followUpOf(followUps, row, divergence);
  const state = stateText(label, followUp);
  return {
    key: row.key,
    apiName: row.apiName,
    apiVersion: row.apiVersion,
    level: levelOf(divergence.level),
    message: findingText(label, divergence),
    where: row.operation,
    why: label('ui.quality.traffic.why', placeText(divergence), observedText(label, divergence), impactText(label, divergence)),
    notes: [
      ...(state ? [label('ui.quality.traffic.followUp', state)] : []),
      ...(row.unreadCalls > 0 ? [label('ui.divergence.unread', row.unreadCalls)] : [])
    ],
    settled: !isOpen(followUp)
  };
}

function levelOf(level: string): OtherFinding['level'] {
  return level === 'error' || level === 'warning' ? level : 'info';
}

// What the traffic could not tell: that it did not answer, and the sources whose contracts were not compared.
export function trafficNotices(label: Label, { list, failed }: { list: FieldDivergenceList | null; failed: boolean }): string[] {
  return [
    ...(failed ? [label('ui.quality.traffic.failed')] : []),
    ...(list?.unreached ?? []).map(source => label('ui.divergences.unreached', source))
  ];
}
