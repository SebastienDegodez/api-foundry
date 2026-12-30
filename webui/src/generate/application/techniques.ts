import type { AlgorithmRow } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
// Zone 6 of Generate (E1.2, E1.11): the techniques a contract may be asked for. The messages of an events API get
// those that work on the content of a message alone; the others are left out, and the screen says why.
export type Technique = { code: string; checked: boolean };

export const REST_TECHNIQUES: Technique[] = [
  { code: 'nominal', checked: true },
  { code: 'declared-error', checked: true },
  { code: 'boundary-values', checked: false },
  { code: 'equivalence-partitions', checked: false },
  { code: 'state-transitions', checked: false }
];

export const EVENT_TECHNIQUES: Technique[] = [
  { code: 'nominal', checked: true },
  { code: 'boundary-values', checked: true },
  { code: 'equivalence-partitions', checked: false }
];

// The algorithm a team switches off to stop a technique (GET /api/algorithms, E1.12).
const SWITCHED_BY: Record<string, string> = { 'boundary-values': 'boundary.values', 'equivalence-partitions': 'equivalence.partitions' };

// The codes of the techniques the team stopped.
export const stopped = (algorithms: AlgorithmRow[]) => {
  const off = new Set(algorithms.filter(row => row.state === 'OFF').map(row => row.algorithm));
  return Object.keys(SWITCHED_BY).filter(code => off.has(SWITCHED_BY[code] as string));
};

export const toggled = (techniques: Technique[], code: string) =>
  techniques.map(technique => (technique.code === code ? { ...technique, checked: !technique.checked } : technique));

// The codes sent: those checked, never one the team stopped.
export const asked = (techniques: Technique[], off: string[]) =>
  techniques.filter(technique => technique.checked && !off.includes(technique.code)).map(technique => technique.code);

// Each technique as the screen lists it, one the team stopped unchecked, closed and said so.
export const techniqueRows = (label: Label, techniques: Technique[], off: string[]) =>
  techniques.map(({ code, checked }) => {
    const closed = off.includes(code);
    return { code, label: label(`ui.technique.${code}`), checked: checked && !closed, off: closed ? label('ui.generate.techniques.off') : null };
  });
