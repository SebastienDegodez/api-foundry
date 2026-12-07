// A diff as Foundry sends it, line by line, written as a unified diff (the team folder, a corrected contract, the links of
// a workflow).
import type { CorrectionLine } from './foundry';

// One line of the diff, as a unified diff writes it: « + Paris-Brest ».
export function diffLine(line: CorrectionLine): string {
  return `${{ ADDED: '+', REMOVED: '-', UNCHANGED: ' ' }[line.kind]} ${line.text}`;
}

// The class of a diff line, the same as on the delivery preview.
export function diffKind(line: CorrectionLine): string {
  return line.kind.toLowerCase();
}

export type Hunk = { header: string; lines: (CorrectionLine & { before: number; after: number })[] };

// Zone 3 of the preview: the diff cut into hunks, each with `context` unchanged lines around its changes and a header
// `@@ -24,7 +24,7 @@` as git writes it.
export function hunks(diff: CorrectionLine[], context = 3): Hunk[] {
  const numbered: Hunk['lines'] = [];
  let before = 0;
  let after = 0;
  for (const line of diff) {
    if (line.kind !== 'ADDED') before += 1;
    if (line.kind !== 'REMOVED') after += 1;
    numbered.push({ ...line, before, after });
  }
  const changed = numbered.map((line, index) => (line.kind === 'UNCHANGED' ? -1 : index)).filter(index => index >= 0);
  const groups: { from: number; to: number }[] = [];
  for (const index of changed) {
    const last = groups[groups.length - 1];
    if (last && index - last.to <= 2 * context + 1) {
      last.to = index;
    } else {
      groups.push({ from: index, to: index });
    }
  }
  return groups.map(group => {
    const lines = numbered.slice(Math.max(0, group.from - context), Math.min(numbered.length, group.to + context + 1));
    const first = lines[0] as Hunk['lines'][number];
    const start = (side: 'before' | 'after') => (first.kind === (side === 'before' ? 'ADDED' : 'REMOVED') ? first[side] + 1 : first[side]);
    const count = (kind: string) => lines.filter(line => line.kind !== kind).length;
    return { header: `@@ -${start('before')},${count('ADDED')} +${start('after')},${count('REMOVED')} @@`, lines };
  });
}
