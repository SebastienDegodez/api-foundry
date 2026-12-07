import { describe, expect, it } from 'vitest';
import { diffKind, diffLine, hunks } from './diff';
import type { CorrectionLine } from './foundry';

const unchanged = (text: string): CorrectionLine => ({ kind: 'UNCHANGED', text });

describe('a diff', () => {
  it('writes each line as a unified diff does', () => {
    expect(diffLine({ kind: 'ADDED', text: 'Paris-Brest' })).toBe('+ Paris-Brest');
    expect(diffLine({ kind: 'REMOVED', text: 'confidenceThreshold: 0.80' })).toBe('- confidenceThreshold: 0.80');
    expect(diffLine({ kind: 'UNCHANGED', text: 'name' })).toBe('  name');
    expect(diffKind({ kind: 'UNCHANGED', text: 'name' })).toBe('unchanged');
  });

  it('cuts the diff into hunks with three lines of context, as git numbers them', () => {
    const diff: CorrectionLine[] = [...Array(10).keys()].map((index: number) => unchanged(`line ${index + 1}`));
    diff.splice(5, 1, { kind: 'REMOVED', text: 'line 6' }, { kind: 'ADDED', text: 'line six' });
    diff.push(...[...Array(10).keys()].map((index: number) => unchanged(`tail ${index + 1}`)));
    diff.push({ kind: 'ADDED', text: 'new' });

    const cut = hunks(diff);

    expect(cut.map(hunk => hunk.header)).toEqual(['@@ -3,7 +3,7 @@', '@@ -18,3 +18,4 @@']);
    expect(cut[0]?.lines.map(diffLine)).toEqual(['  line 3', '  line 4', '  line 5', '- line 6', '+ line six',
      '  line 7', '  line 8', '  line 9']);
    expect(cut[1]?.lines.map(diffLine)).toEqual(['  tail 8', '  tail 9', '  tail 10', '+ new']);
  });

  it('keeps two close changes in one hunk and gives none for an unchanged text', () => {
    const diff: CorrectionLine[] = [unchanged('a'), { kind: 'ADDED', text: 'b' }, unchanged('c'), { kind: 'REMOVED', text: 'd' }];

    expect(hunks(diff).map(hunk => hunk.header)).toEqual(['@@ -1,3 +1,3 @@']);
    expect(hunks([unchanged('a')])).toEqual([]);
    expect(hunks([{ kind: 'ADDED', text: 'first' }, unchanged('a')])[0]?.header).toBe('@@ -1,1 +1,2 @@');
  });
});
