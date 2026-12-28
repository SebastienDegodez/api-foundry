// What is too heavy for an agent, in words: one line for each correction, whatever the API, and under it the heaviest
// operations, each with what it weighs and what to write. Foundry weighs them, the thresholds are its own.
import type { HeavyOperation, ReceivedList, ScoreOverload } from '../../shared/kernel/foundry';

type Label = (key: string, ...parameters: unknown[]) => string;

// « POST /release/definitions », « 307 champs, 7 niveaux »; and what to write, none when the correction tells it for all.
export type HeavyLine = { operation: string; weight: string; fix: string | null };

// « Écrire le maximum de chaque liste », « 3 opérations », why it helps; and how many operations the page does not write.
export type OverloadLine = { correction: string; sent: boolean; text: string; count: string; why: string; operations: HeavyLine[]; more: string | null };

// The operations the page writes: enough to start, the others are told by their number.
const SHOWN = 5;

const LOAD = 'ui.score.load';

export function overloadLines(label: Label, overloads: ScoreOverload[]): OverloadLine[] {
  return overloads.map(({ correction, count, operations }) => {
    const first = operations.slice(0, SHOWN);
    return {
      correction,
      sent: correction === 'lighten-sends',
      text: label(`${LOAD}.${correction}`),
      count: counted(label, 'operations', count),
      why: label(`${LOAD}.why.${correction}`),
      operations: first.map(operation => heavyLine(label, operation)),
      more: count > first.length ? label('ui.score.improve.more', count - first.length) : null
    };
  });
}

const counted = (label: Label, unit: string, count: number) => label(`${LOAD}.${unit}.${count === 1 ? 'one' : 'many'}`, count);

function heavyLine(label: Label, { operation, sent, received }: HeavyOperation): HeavyLine {
  return received
    ? { operation, ...listLine(label, received) }
    : { operation, weight: sent ? `${counted(label, 'fields', sent.fields)}, ${counted(label, 'levels', sent.levels)}` : '', fix: null };
}

function listLine(label: Label, { rowTokens, tooManyRows, maximum, suggestedMaximum }: ReceivedList): Omit<HeavyLine, 'operation'> {
  if (suggestedMaximum === null) {
    return { weight: label(`${LOAD}.row.alone`, rowTokens), fix: label(`${LOAD}.fix.${maximum === null ? 'alone' : 'aloneBounded'}`) };
  }
  return {
    weight: label(`${LOAD}.row.${rowTokens === 1 ? 'one' : 'many'}`, rowTokens, tooManyRows),
    fix: maximum === null ? label(`${LOAD}.fix.write-maximum`, suggestedMaximum) : label(`${LOAD}.fix.lower-maximum`, maximum, suggestedMaximum)
  };
}
