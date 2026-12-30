// What follows each divergence (PRD §19, divergence detail zone 5 « Who is right? » and Contract vs traffic zone 3;
// E2.6, E2.10, E2.13), read from the HTTP resources: the page sends the person's choice and shows what Foundry answers.
// The rules (treatment, alert, pull request) live in Foundry; Foundry never opens a pull request by itself and never
// runs a test (principles 1 and 7). The resources of the decision, the test proposal and the contract update are in the
// HTTP adapter.
import type { DivergenceFollowUps, DivergenceReference, FieldDivergenceList, FollowUp } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { divergenceRows } from './divergences';

export const CHOICES = ['contract-outdated', 'implementation-suspect'];

type Operation = { apiName: string; apiVersion: string; operation: string };
type Divergence = Pick<DivergenceReference, 'part' | 'location' | 'field' | 'rule'>;

// The divergence as Foundry lists it, the decision names it so.
export function reference(operation: Operation, divergence: Divergence): DivergenceReference {
  return {
    apiName: operation.apiName,
    apiVersion: operation.apiVersion,
    operation: operation.operation,
    part: divergence.part,
    location: divergence.location,
    field: divergence.field,
    rule: divergence.rule
  };
}

function same(left: DivergenceReference, right: DivergenceReference): boolean {
  return (['apiName', 'apiVersion', 'operation', 'part', 'location', 'field', 'rule'] as const).every(key => left[key] === right[key]);
}

// The follow-up of one divergence of an operation, none while unknown.
export function followUpOf(followUps: Pick<DivergenceFollowUps, 'followUps'> | null | undefined, operation: Operation, divergence: Divergence): FollowUp | null {
  const wanted = reference(operation, divergence);
  return (followUps?.followUps ?? []).find(followUp => same(followUp.divergence, wanted)) ?? null;
}

// Whether a divergence is still to follow: everyone, but the one whose rule the team ignores for this API.
export function isOpen(followUp: FollowUp | null): boolean {
  return followUp?.treatment !== 'ignore';
}

// How many divergences are still to follow, the part of the traffic in the figure of the navigation.
export function openCount(list: Pick<FieldDivergenceList, 'apis'> | null, followUps: Pick<DivergenceFollowUps, 'followUps'> | null): number {
  return divergenceRows(list).filter(row => isOpen(followUpOf(followUps, row, row.divergence))).length;
}

// Zone 2 of the detail and zone 3 of the list: « Alert · decision required », « Alert · PR on demand », « PR only »,
// « Ignored ».
export function stateText(label: Label, followUp: FollowUp | null): string {
  if (!followUp) {
    return '';
  }
  if (followUp.treatment === 'ignore') {
    return label('ui.followUp.state.ignored');
  }
  if (followUp.awaitsDecision) {
    return label(followUp.alert ? 'ui.followUp.state.alertDecision' : 'ui.followUp.state.decision');
  }
  const pullRequest = label(`ui.followUp.pr.${followUp.pullRequest}`);
  return followUp.alert ? label('ui.followUp.state.alert', pullRequest) : pullRequest;
}

// « Implementation looks wrong · ines · 2026-12-04 10:02 ».
export function decidedText(label: Label, followUp: FollowUp | null): string {
  if (!followUp || followUp.choice === 'none') {
    return '';
  }
  const at = (followUp.decidedAt ?? '').replace('T', ' ').slice(0, 16);
  return label('ui.followUp.decided', label(`ui.followUp.choice.${followUp.choice}`), followUp.decider ?? '', at);
}

// The follow-ups with this one as Foundry now answers it.
export function replaced<T extends Pick<DivergenceFollowUps, 'followUps'> | null>(followUps: T, answered: FollowUp): T {
  if (!followUps) {
    return followUps;
  }
  const list = followUps.followUps.map(followUp => (same(followUp.divergence, answered.divergence) ? answered : followUp));
  return { ...followUps, followUps: list, alerts: list.filter(followUp => followUp.alert).length };
}

// What a person can choose for a divergence: the two answers of « Who is right? », or to ignore its rule for this API.
export const CONTRACT_OUTDATED = 'contract-outdated';
export const IMPLEMENTATION_SUSPECT = 'implementation-suspect';
export const RULE_IGNORED = 'rule-ignored';

// The address of the Microcks test, only when it is a web address: a link Foundry did not write (a « javascript: » one)
// is never followed.
export function externalAddress(address: string | null | undefined): string | null {
  return /^https?:\/\//i.test(address ?? '') ? (address as string) : null;
}
