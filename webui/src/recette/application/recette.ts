// The recette address of an API (FR-502) as use cases and pure functions: where `foundry call --target recette` sends its
// calls, declared by the owner team, and the journal of its decisions. Foundry checks the address, keeps each decision and
// never calls the address; the page only writes what it answers.
import type { ApiRecette, RecetteDecision } from '../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import type { RecetteGateway } from './RecetteGateway';

// The recette address of an API, none before its owner team declares it.
export function readApiRecette(gateway: RecetteGateway, name: string): Promise<ApiRecette> {
  return gateway.apiRecette(name);
}

// Declares or changes the address, without the spaces a copy brings around it.
export function declareRecette(gateway: RecetteGateway, name: string, address: string): Promise<ApiRecette> {
  return gateway.declareRecette(name, address.trim());
}

export function withdrawRecette(gateway: RecetteGateway, name: string): Promise<ApiRecette> {
  return gateway.withdrawRecette(name);
}

// The environment variable the command line reads the secret of the person in, one per API: as RecetteSecretVariable names it.
export function secretVariable(name: string): string {
  return `FOUNDRY_RECETTE_SECRET_${name.replace(/[^A-Za-z0-9]/g, '_').toUpperCase()}`;
}

// A piece of a sentence: a text, or the option or the variable a person copies, shown as code.
export type SentencePart = { text: string; kind?: 'option' | 'variable' };

const OPTION = '--target recette';

// The sentence cut around the option and this variable, so that the page shows each as code and never breaks the option in two.
export function cutCode(sentence: string, variable: string): SentencePart[] {
  const kinds: Record<string, SentencePart['kind']> = { [OPTION]: 'option', [variable]: 'variable' };
  return sentence.split(new RegExp(`(${OPTION}|${variable})`)).filter(text => text !== '').map(text => (kinds[text] ? { text, kind: kinds[text] } : { text }));
}

// « Inès · 2026-12-20 · aucune → https://… »: the day in UTC, as Foundry dates the decision.
export function decisionLine(labels: Labels, decision: RecetteDecision): string {
  const shown = (address: string | null) => address ?? labelOf(labels, 'ui.recette.none.short');
  return labelOf(labels, 'ui.recette.decision', decision.person, decision.at.slice(0, 10), shown(decision.from), shown(decision.to));
}
