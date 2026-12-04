import { describe, expect, it } from 'vitest';
import { automaticallyAccepted, automaticallyMerged, builtBy, byTeamRule, deliveries, latestEntries } from './overview.js';

describe('the overview (PRD §19, Vue d\'ensemble)', () => {
  it('zone 5 gives every value of the open proposals to algorithms, AI being no source yet', () => {
    expect(builtBy({ openProposals: 2, pendingItems: 5, values: 12 })).toEqual({ algorithms: 100, ai: 0 });
  });

  it('zone 5 says nothing without a value', () => {
    expect(builtBy({ openProposals: 0, pendingItems: 0, values: 0 })).toBeNull();
    expect(builtBy(null)).toBeNull();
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

describe('the decision log (zone 9)', () => {
  it('counts the examples the team rule accepted on its own, not those a person accepted or a cancellation', () => {
    expect(automaticallyAccepted([{ decision: 'automatically_accepted' }, { decision: 'accepted' },
      { decision: 'acceptance_cancelled' }, { decision: 'automatically_accepted' }])).toBe(2);
    expect(automaticallyAccepted([])).toBe(0);
  });

  it('zone 9 counts each pull request the team rule merged once, whatever its items', () => {
    expect(automaticallyMerged([{ decision: 'automatically_merged', proposalId: 'a' },
      { decision: 'automatically_merged', proposalId: 'a' }, { decision: 'automatically_merged', proposalId: 'b' },
      { decision: 'automatic_merge_stopped', proposalId: 'c' }])).toBe(2);
    expect(automaticallyMerged([])).toBe(0);
  });

  it('zone 9 names the team rule as the author of its acceptances, merges and stops', () => {
    expect(['automatically_accepted', 'automatically_merged', 'automatic_merge_stopped', 'accepted']
      .map(decision => byTeamRule({ decision }))).toEqual([true, true, true, false]);
  });
});
