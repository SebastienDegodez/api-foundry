// Who may read an API (A5.2, principle 7) as use cases and pure functions: its level, public, internal or private, the help
// that says who may read it at each level, and the journal of the decisions of its owner team. Foundry keeps each decision
// and refuses anyone but the owner team; the page only writes what it answers.
import type { ApiVisibility, Visibility, VisibilityDecision } from '../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import type { VisibilityGateway } from './VisibilityGateway';

// The three levels, from the widest to the narrowest, in the order the help and the choice list them.
export const LEVELS: readonly Visibility[] = ['public', 'internal', 'private'];

// The visibility of an API: internal before any decision.
export function readApiVisibility(gateway: VisibilityGateway, name: string): Promise<ApiVisibility> {
  return gateway.apiVisibility(name);
}

// Chooses the visibility of an API: only its owner team may, and only an administrator of the instance makes it public.
export function chooseVisibility(gateway: VisibilityGateway, name: string, visibility: Visibility): Promise<ApiVisibility> {
  return gateway.chooseVisibility(name, visibility);
}

// « Publique », « Interne » or « Privée ».
export function levelLabel(labels: Labels, visibility: Visibility): string {
  return labelOf(labels, `ui.visibility.${visibility}`);
}

// The help of the ⓘ icon: who may read the API at each level, the level in force first marked, then why making it public is
// reserved to an administrator. It says that, unless public, neither a person nor an agent reads it without signing in.
export function helpLines(labels: Labels): { level: Visibility; text: string }[] {
  return LEVELS.map(level => ({ level, text: labelOf(labels, `ui.visibility.help.${level}`) }));
}

// « Inès · 2026-12-20 · visibilité : interne → publique »: the day in UTC, as Foundry dates the decision.
export function decisionLine(labels: Labels, decision: VisibilityDecision): string {
  const lower = (visibility: Visibility) => levelLabel(labels, visibility).toLocaleLowerCase();
  return labelOf(labels, 'ui.visibility.decision', decision.person, decision.at.slice(0, 10), lower(decision.from), lower(decision.to));
}
