// Ported from foundry-app/src/main/webui/src/lib/editor.js by scripts/migration/svelte2react.mjs
import type { Conformance } from '../ports/FoundryApi';
// The example editor of the Review screen (E5.5): what the person changed,
// what the contract says of each value typed, and whether the example can be
// saved or accepted. The verdicts come from Foundry, which holds every value
// against the schema of the contract: no business rule here.

// The values the person changed, by path: only those are corrected.
type Valued = { values: { path: string; value: string }[] };

export function changes(item: Valued, edits: Record<string, string>): Record<string, string> {
  return Object.fromEntries(item.values.filter(value => value.path in edits && edits[value.path] !== value.value)
    .map(value => [value.path, edits[value.path]])) as Record<string, string>;
}

// The item as the person is editing it: only the values changed, each from
// its example value to the text typed (price = 0.01 → 0.10), so that the class
// of zone 3 follows the editor; the item as it is while nothing changed.
export function asEdited<T extends { values: { path: string; value: string; kind: string }[] }>(item: T, edits: Record<string, string>): T {
  const changed = changes(item, edits);
  const edited = item.values.filter(value => value.path in changed);
  return edited.length === 0
    ? item
    : { ...item, values: edited.map(value => ({ ...value, kind: 'technique', value: `${value.value} → ${changed[value.path]}` })) };
}

// The verdict of one field, as Foundry answered it: conforms, or refused
// with the message of each broken constraint; checking while the answer to
// the last keystroke is on its way.
export type Verdict = { state: 'conforms' | 'refused' | 'checking'; messages: string[] };

export function verdictOf(answer: { conforms: boolean; findings: Pick<Conformance['findings'][number], 'message'>[] }): Verdict {
  return answer.conforms
    ? { state: 'conforms', messages: [] }
    : { state: 'refused', messages: answer.findings.map(finding => finding.message) };
}

export const CHECKING: Verdict = Object.freeze({ state: 'checking', messages: [] });

// A refused value, or one whose verdict has not come yet, blocks saving and
// accepting the example.
export function blocked(verdicts: Record<string, Verdict>): boolean {
  return Object.values(verdicts).some(verdict => verdict.state !== 'conforms');
}

// Keeps only the answer to the latest keystroke of each field: an answer to
// an older one, arriving late, is dropped.
export function latestOnly() {
  const asked = new Map<string, number>();
  return {
    ask(path: string): () => boolean {
      const turn = (asked.get(path) ?? 0) + 1;
      asked.set(path, turn);
      return () => asked.get(path) === turn;
    }
  };
}
