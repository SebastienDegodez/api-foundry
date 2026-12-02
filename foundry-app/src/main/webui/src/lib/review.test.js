import { describe, expect, it } from 'vitest';
import { clockTime, corrected, latestDecisions, numbered, originKinds, shown, tally, techniqueFilters } from './review.js';

const item = (operation, itemName, technique, decision = 'pending', kinds = []) => ({
  operation, itemName, technique, decision, values: kinds.map((kind, index) => ({ path: `p${index}`, kind }))
});

const pastry = [
  item('GET /pastries/{name}', 'Millefeuille found', 'equivalence-partitions', 'accepted', ['gherkin', 'dictionary']),
  item('GET /pastries/{name}', 'Unknown pastry', 'equivalence-partitions', 'rejected', ['contract']),
  item('PATCH /pastries/{name}', 'Price at minimum', 'boundary-values', 'pending', ['contract', 'generator', 'contract'])
];

describe('the Review screen', () => {
  it('numbers the items by their place in the proposal, as the CLI takes them, whatever the filter', () => {
    const boundary = shown(numbered(pastry), 'boundary-values');
    expect(boundary.map(entry => [entry.number, entry.itemName])).toEqual([[3, 'Price at minimum']]);
  });

  it('offers every item, then each technique with its count, in the order the proposal shows them', () => {
    expect(techniqueFilters(pastry)).toEqual([
      { technique: null, count: 3 },
      { technique: 'equivalence-partitions', count: 2 },
      { technique: 'boundary-values', count: 1 }
    ]);
  });

  it('shows every item when no technique is chosen', () => {
    expect(shown(pastry, null)).toHaveLength(3);
  });

  it('shows each kind of origin of an item once, in the order of its values', () => {
    expect(originKinds(pastry[2])).toEqual(['contract', 'generator']);
  });

  it('keeps the most recent decision of each item, the journal listing it first', () => {
    const latest = latestDecisions([
      { operation: 'GET /x', itemName: 'a', decision: 'accepted', reviewer: 'Claire' },
      { operation: 'GET /x', itemName: 'a', decision: 'corrected', reviewer: 'Karim' },
      { operation: 'GET /x', itemName: 'b', decision: 'rejected', reviewer: 'Karim' }
    ]);
    expect(latest.get('GET /x a').reviewer).toBe('Claire');
    expect(latest.get('GET /x b').decision).toBe('rejected');
  });

  it('knows an item a reviewer corrected by the origin of one of its values', () => {
    expect(corrected(item('GET /x', 'a', 'nominal', 'pending', ['contract', 'reviewer']))).toBe(true);
    expect(corrected(pastry[0])).toBe(false);
  });

  it('counts the accepted, rejected and pending items of the delivery bar', () => {
    expect(tally(pastry)).toEqual({ accepted: 1, rejected: 1, pending: 1 });
  });

  it('shows the time of a decision on a 24-hour clock in English as in French', () => {
    const afternoon = new Date(2026, 11, 2, 14, 5).toISOString();
    expect(clockTime(afternoon, 'en')).toBe('14:05');
    expect(clockTime(afternoon, 'fr')).toBe('14:05');
  });
});
