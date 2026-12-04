import { describe, expect, it } from 'vitest';
import { coveragePath, share, techniqueRows, transitionRow } from './coverage.js';

describe('coverage', () => {
  it('asks the coverage of the proposal, its identifier escaped', () => {
    expect(coveragePath('a b/c')).toBe('/api/proposals/a%20b%2Fc/coverage');
  });

  it('fills a bar with the share covered, nothing for an empty total', () => {
    expect(share(18, 24)).toBe(0.75);
    expect(share(0, 0)).toBe(0);
    expect(share(3, 2)).toBe(1);
  });

  it('gives each technique the contract operations as its total, in the answer order', () => {
    const rows = techniqueRows({
      operationCount: 24,
      techniques: [
        { technique: 'equivalence-partitions', covered: 18 },
        { technique: 'boundary-values', covered: 15 }
      ]
    });
    expect(rows).toEqual([
      { technique: 'equivalence-partitions', covered: 18, total: 24, share: 0.75 },
      { technique: 'boundary-values', covered: 15, total: 24, share: 0.625 }
    ]);
  });

  it('counts the state transitions covered on those possible and names each one missing', () => {
    expect(transitionRow({ transitions: { covered: 2, possible: 3,
      missing: [{ field: 'status', from: 'PENDING', to: 'CANCELLED' }] } })).toEqual({
      covered: 2, possible: 3, share: 2 / 3, missing: [{ field: 'status', from: 'PENDING', to: 'CANCELLED' }]
    });
  });

  it('counts no transition on none when the answer has none', () => {
    expect(transitionRow({})).toEqual({ covered: 0, possible: 0, share: 0, missing: [] });
    expect(transitionRow(null)).toEqual({ covered: 0, possible: 0, share: 0, missing: [] });
  });
});
