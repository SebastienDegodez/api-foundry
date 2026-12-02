import { describe, expect, it } from 'vitest';
import { builtBy, deliveries, latestEntries } from './overview.js';

const value = kind => ({ kind });

describe('the overview (PRD §19, Vue d\'ensemble)', () => {
  it('zone 5 gives the share of values set by algorithms and by AI', () => {
    const items = [{ values: [value('contract'), value('generator'), value('technique')] },
      { values: [value('dictionary'), ...Array(45).fill(value('generator')), value('ai')] }];
    expect(builtBy(items)).toEqual({ algorithms: 98, ai: 2 });
  });

  it('zone 5 says nothing without a value', () => {
    expect(builtBy([])).toBeNull();
    expect(builtBy([{ values: [] }])).toBeNull();
  });

  it('zone 8 lists each delivered archive once, most recent first', () => {
    const archive = name => ({ archiveName: name, href: `/api/proposals/${name}/archive` });
    const entries = [{ delivery: archive('order-api-1.3-examples.zip') }, { delivery: null },
      { delivery: archive('order-api-1.3-examples.zip') }, { delivery: archive('api-pastry-2.0-examples.zip') }];
    expect(deliveries(entries).map(delivery => delivery.archiveName))
      .toEqual(['order-api-1.3-examples.zip', 'api-pastry-2.0-examples.zip']);
  });

  it('zone 9 keeps the four latest decisions', () => {
    expect(latestEntries([1, 2, 3, 4, 5, 6])).toEqual([1, 2, 3, 4]);
    expect(latestEntries([1])).toEqual([1]);
  });
});
