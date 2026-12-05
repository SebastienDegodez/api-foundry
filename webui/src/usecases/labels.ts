export type Labels = Record<string, string>;

// The labels of the page come from the message file of the person's language (/api/messages); their parameters are
// written {0}, {1}...
export function labelOf(labels: Labels, key: string, ...parameters: unknown[]): string {
  const pattern = labels[key] ?? key;
  return pattern.replace(/\{(\d+)\}/g, (_placeholder, index: string) => String(parameters[Number(index)] ?? ''));
}
