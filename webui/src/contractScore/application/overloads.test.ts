import { describe, expect, it } from 'vitest';
import type { HeavyOperation } from '../../shared/kernel/foundry';
import { overloadLines } from './overloads';

const label = (key: string, ...parameters: unknown[]) => [key.replace('ui.score.', ''), ...parameters].join(' ');
const sent = (operation: string, fields: number, levels: number): HeavyOperation => ({ operation, sent: { fields, levels }, received: null });
const list = (operation: string, rowTokens: number, maximum: number | null, suggestedMaximum: number | null): HeavyOperation =>
  ({ operation, sent: null, received: { rowTokens, tooManyRows: 21, maximum, suggestedMaximum } });

describe('overloadLines', () => {
  it('tells for each correction how many operations need it, and what each one weighs (#1021 AC-05)', () => {
    expect(overloadLines(label, [
      { correction: 'lighten-sends', count: 2, operations: [sent('PUT /releases', 748, 8), sent('POST /flat', 1, 1)] },
      { correction: 'write-maximum', count: 1, operations: [list('GET /payments', 490, null, 20)] }
    ])).toEqual([
      { correction: 'lighten-sends', sent: true, text: 'load.lighten-sends', count: 'load.operations.many 2', why: 'load.why.lighten-sends', more: null, operations: [
        { operation: 'PUT /releases', weight: 'load.fields.many 748, load.levels.many 8', fix: null },
        { operation: 'POST /flat', weight: 'load.fields.one 1, load.levels.one 1', fix: null }
      ] },
      { correction: 'write-maximum', sent: false, text: 'load.write-maximum', count: 'load.operations.one 1', why: 'load.why.write-maximum', more: null, operations: [
        { operation: 'GET /payments', weight: 'load.row.many 490 21', fix: 'load.fix.write-maximum 20' }
      ] }
    ]);
  });

  it.each([
    ['a maximum to lower', list('GET /a', 25, 1000, 100), 'load.row.many 25 21', 'load.fix.lower-maximum 1000 100'],
    ['a row of one token', list('GET /a', 1, null, 100), 'load.row.one 1 21', 'load.fix.write-maximum 100'],
    ['a single row too long', list('GET /a', 12000, null, null), 'load.row.alone 12000', 'load.fix.alone'],
    ['a single row too long under a maximum', list('GET /a', 12000, 5, null), 'load.row.alone 12000', 'load.fix.aloneBounded']
  ])('tells what to do with %s', (_, operation, weight, fix) => {
    expect(overloadLines(label, [{ correction: 'lower-maximum', count: 1, operations: [operation] }])[0]?.operations).toEqual([{ operation: 'GET /a', weight, fix }]);
  });

  it.each([[5, 5, null], [6, 5, 'improve.more 1'], [60, 5, 'improve.more 55']])('writes the first five of %i operations, the others by their number', (count, shown, more) => {
    const operations = Array.from({ length: Math.min(count, 50) }, (_, index) => list(`GET /${index}`, 10, null, 100));
    const [line] = overloadLines(label, [{ correction: 'write-maximum', count, operations }]);
    expect([line?.operations.length, line?.more]).toEqual([shown, more]);
  });
});
