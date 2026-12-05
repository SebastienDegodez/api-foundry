export type Labels = Record<string, string>;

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

// A technique as the person reads it, never its code (« Boundary values », not « boundary-values »); an unknown code is
// shown as it is.
export function techniqueLabel(labels: Labels, technique: string): string {
  return labels[`ui.technique.${technique}`] ?? technique;
}
