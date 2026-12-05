import { FoundryRefusal } from '../ports/FoundryApi';

export type Labels = Record<string, string>;

// A label of the page: its key, then the parameters written {0}, {1}...
export type Label = (key: string, ...parameters: unknown[]) => string;

// The labels of the page come from the message file of the person's language (/api/messages); their parameters are
// written {0}, {1}...
export function labelOf(labels: Labels, key: string, ...parameters: unknown[]): string {
  const pattern = labels[key] ?? key;
  return pattern.replace(/\{(\d+)\}/g, (_placeholder, index: string) => String(parameters[Number(index)] ?? ''));
}

// A refusal as the person reads it in the language they have now, written again from its reason and parameters
// (ui.refusal.<reason>); the message Foundry wrote when the page does not know the reason.
export type Refusal = { message: string; reason?: string | undefined; parameters?: unknown[] };

export function refusalText(labels: Labels, refusal: Refusal | null): string {
  if (!refusal) {
    return '';
  }
  const key = `ui.refusal.${refusal.reason ?? ''}`;
  return refusal.reason && key in labels ? labelOf(labels, key, ...(refusal.parameters ?? [])) : refusal.message;
}

// What Foundry wrote in the language of a request, written again by the page in the language the person has now: the
// label of the key when the page has one, else the text Foundry sent (an unknown reason, an older Foundry).
export function textOf(label: Label, labels: Labels, key: string, sent: string, ...parameters: unknown[]): string {
  return key in labels ? label(key, ...parameters) : sent;
}

// A technique as the person reads it, never its code (« Boundary values », not « boundary-values »); an unknown code is
// shown as it is.
export function techniqueLabel(labels: Labels, technique: string): string {
  return labels[`ui.technique.${technique}`] ?? technique;
}

// The technique a person reads, then its versioned algorithm when it has one.
export function citation(labels: Labels, entry: { technique: string; algorithm?: string | null }): string {
  const technique = techniqueLabel(labels, entry.technique);
  return entry.algorithm ? `${technique}, ${entry.algorithm}` : technique;
}

// What went wrong, as the page shows it: a refusal of Foundry keeps its reason and parameters to be written again in
// another language; any other error shows its message.
export function refusalOf(error: unknown): Refusal {
  if (error instanceof FoundryRefusal) {
    return { message: error.message, reason: error.reason, parameters: error.parameters };
  }
  return { message: error instanceof Error ? error.message : String(error) };
}
