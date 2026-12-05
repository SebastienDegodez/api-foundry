// Ported from foundry-app/src/main/webui/src/lib/editor.test.js by scripts/migration/svelte2react.mjs
import { describe, expect, it } from 'vitest';
import { asEdited, blocked, changes, CHECKING, latestOnly, verdictOf } from './editor';

const item = {
  values: [
    { path: 'request.body.price', value: '0.01', kind: 'contract' },
    { path: 'request.body.size', value: '"S"', kind: 'contract' },
    { path: 'request.body.name', value: '"Eclair"', kind: 'dictionary' }
  ]
};

describe('the example editor', () => {
  it('corrects only the values the person changed', () => {
    expect(changes(item, { 'request.body.price': '0.10', 'request.body.size': '"S"', 'request.body.name': '' }))
      .toEqual({ 'request.body.price': '0.10', 'request.body.name': '' });
  });

  it('reads the answer of Foundry as the verdict of the field', () => {
    expect(verdictOf({ conforms: true, findings: [] })).toEqual({ state: 'conforms', messages: [] });
    expect(verdictOf({ conforms: false, findings: [{ message: 'outside the enum S, M, L' }] }))
      .toEqual({ state: 'refused', messages: ['outside the enum S, M, L'] });
  });

  it('blocks saving and accepting while a value is refused or not checked yet', () => {
    expect(blocked({})).toBe(false);
    expect(blocked({ 'request.body.price': verdictOf({ conforms: true, findings: [] }) })).toBe(false);
    expect(blocked({ 'request.body.price': CHECKING })).toBe(true);
    expect(blocked({ 'request.body.size': verdictOf({ conforms: false, findings: [{ message: 'x' }] }) })).toBe(true);
  });

  it('keeps only the answer to the latest keystroke of a field', () => {
    const turns = latestOnly();
    const first = turns.ask('request.body.size');
    const other = turns.ask('request.body.price');
    const second = turns.ask('request.body.size');
    expect(first()).toBe(false);
    expect(second()).toBe(true);
    expect(other()).toBe(true);
  });

  it('shows only the values being edited, from their example value to the typed one', () => {
    expect(asEdited(item, { 'request.body.price': '0.10', 'request.body.size': '"S"' }).values)
      .toEqual([{ path: 'request.body.price', kind: 'technique', value: '0.01 → 0.10' }]);
    expect(item.values[0]?.value).toBe('0.01');
  });

  it('shows the item as it is while nothing changed', () => {
    expect(asEdited(item, { 'request.body.size': '"S"' })).toBe(item);
  });

  it('keeps the turns of the same path on two examples apart', () => {
    const turns = latestOnly();
    const first = turns.ask('PATCH /pastry/{name} price 0.01 request.body.size');
    const other = turns.ask('PATCH /pastry/{name} price 999.99 request.body.size');
    expect(first()).toBe(true);
    expect(other()).toBe(true);
  });
});
