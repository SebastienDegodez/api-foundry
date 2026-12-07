import { describe, expect, it } from 'vitest';
import type { DecisionEntry } from '../ports/FoundryApi';
import { automaticallyAccepted, automaticallyMerged, builtBy, byTeamRule, clockTime, deliveries, divergencesToJudge, forgeName, forgeOf, latestEntries, loadOverview, pullRequests } from './overview';

describe('the overview (PRD §19, Vue d\'ensemble)', () => {
  it('zone 5 gives every value of the open proposals to algorithms when no AI set one', () => {
    expect(builtBy({ openProposals: 2, pendingItems: 5, values: 12, aiValues: 0 })).toEqual({ algorithms: 100, ai: 0 });
  });

  it('zone 5 gives the AI the share of the values it set, in whole percents', () => {
    expect(builtBy({ openProposals: 1, pendingItems: 2, values: 8, aiValues: 2 })).toEqual({ algorithms: 75, ai: 25 });
    expect(builtBy({ openProposals: 1, pendingItems: 2, values: 3, aiValues: 2 })).toEqual({ algorithms: 33, ai: 67 });
  });

  it('zone 5 never shows 0 % by AI when an AI set a value', () => {
    expect(builtBy({ openProposals: 1, pendingItems: 1, values: 400, aiValues: 1 })).toEqual({ algorithms: 99, ai: 1 });
  });

  it('zone 5 never shows 0 % by algorithms when an algorithm set a value', () => {
    expect(builtBy({ openProposals: 1, pendingItems: 1, values: 1000, aiValues: 999 })).toEqual({ algorithms: 1, ai: 99 });
    expect(builtBy({ openProposals: 1, pendingItems: 1, values: 4, aiValues: 4 })).toEqual({ algorithms: 0, ai: 100 });
  });

  it('zone 5 says nothing without a value', () => {
    expect(builtBy({ openProposals: 0, pendingItems: 0, values: 0 })).toBeNull();
    expect(builtBy(null)).toBeNull();
  });

  it('zone 8 lists each delivered archive once, most recent first', () => {
    const archive = (name: string) => ({ archiveName: name, href: `/api/proposals/${name}/archive` });
    const entries = [{ delivery: archive('order-api-1.3-examples.zip') }, { delivery: null },
      { delivery: archive('order-api-1.3-examples.zip') }, { delivery: archive('api-pastry-2.0-examples.zip') }];
    expect(deliveries(entries as DecisionEntry[]).map(delivery => delivery.archiveName))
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

describe('the pull requests delivered (zone 8)', () => {
  const address = 'https://github.com/payments/order-api/pull/42';

  it('lists each pull request a person opened once, with its number, forge and kind', () => {
    expect(pullRequests([
      { decision: 'pull_request_opened', reason: address, decidedAt: '2026-12-04T10:00:00Z' },
      { decision: 'pull_request_opened', reason: address, decidedAt: '2026-12-04T10:00:00Z' },
      { decision: 'accepted', reason: '' },
      { decision: 'pull_request_opened', decidedAt: '2026-12-04T09:00:00Z',
        reason: 'https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/7' }]))
      .toEqual([{ address, number: '42', forge: 'github', kind: 'examples', file: '',
        openedAt: '2026-12-04T10:00:00Z', merged: false },
        { address: 'https://dev.azure.com/contoso/Payments/_git/order-api/pullrequest/7', number: '7',
          forge: 'azure-devops', kind: 'examples', file: '', openedAt: '2026-12-04T09:00:00Z', merged: false }]);
  });

  it('marks as merged the pull request the team rule merged, by the address its reason starts with', () => {
    expect(pullRequests([
      { decision: 'automatically_merged', reason: `${address} · 9f2c1ab` },
      { decision: 'pull_request_opened', reason: address, decidedAt: '2026-12-04T10:00:00Z' },
      { decision: 'pull_request_opened', reason: 'https://github.com/payments/order-api/pull/43',
        decidedAt: '2026-12-04T09:00:00Z' }]).map(pullRequest => pullRequest.merged)).toEqual([true, false]);
  });

  it('merges the pull requests of the contract changes with those of the proposals, the most recent first', () => {
    const delivered = pullRequests(
      [{ decision: 'pull_request_opened', reason: address, decidedAt: '2026-12-04T10:00:00Z' }],
      [{ change: 'correction', file: 'openapi.yaml', address: 'https://github.com/o/r/pull/43',
        openedAt: '2026-12-04T11:00:00Z' },
      { change: 'update', file: 'openapi.yaml', address: 'https://github.com/o/r/pull/44',
        openedAt: '2026-12-04T09:00:00Z' }]);
    expect(delivered.map(pullRequest => [pullRequest.number, pullRequest.kind, pullRequest.file]))
      .toEqual([['43', 'correction', 'openapi.yaml'], ['42', 'examples', ''], ['44', 'update', 'openapi.yaml']]);
  });

  it('names a forge it does not know by its host and survives an address it cannot read', () => {
    expect(forgeOf('https://git.example.org/o/r/pull/5')).toBe('git.example.org');
    expect(forgeOf('https://')).toBe('');
  });

  it('tells Azure DevOps by its own host only, never by a host that merely ends like it', () => {
    expect(forgeOf('https://dev.azure.com/contoso/p/_git/r/pullrequest/7')).toBe('azure-devops');
    expect(forgeOf('https://contoso.visualstudio.com/p/_git/r/pullrequest/7')).toBe('azure-devops');
    expect(forgeOf('https://notdev.azure.com/o/r/pull/5')).toBe('notdev.azure.com');
    expect(forgeOf('https://evilvisualstudio.com/o/r/pull/5')).toBe('evilvisualstudio.com');
  });
});

describe('the links of the pull requests delivered (zone 8)', () => {
  it('never links an address that is not https', () => {
    expect(pullRequests([{ decision: 'pull_request_opened', reason: 'javascript:alert(1)//1' },
      { decision: 'pull_request_opened', reason: 'http://forge.example/pull/3' }])).toEqual([]);
  });
});

describe('loadOverview', () => {
  const traffic = { windowDays: 7, windowHours: 168, apis: [], unreached: [] };
  const followUps = { mode: 'alert-pr-on-demand', update: 'documented-only', rules: [], apis: [], followUps: [], alerts: 0 };
  const answering = {
    url: (path: string) => path,
    messages: async () => ({ messages: {}, language: 'en' }),
    decisions: async () => ({ entries: [{ decision: 'accepted', decidedAt: 'x' }], automaticAcceptance: true, automaticMerge: false }),
    contractChanges: async () => ({ changes: [] }),
    microcksApis: async () => [1, 2, 3],
    openProposals: async () => ({ pendingItems: 4 }),
    trafficCoverage: async () => traffic,
    divergenceFollowUps: async () => followUps,
    proposalCoverage: async () => { throw new Error('not asked'); }
  };

  it('reads the six resources of the overview', async () => {
    expect(await loadOverview(answering)).toEqual({
      entries: [{ decision: 'accepted', decidedAt: 'x' }], teamRule: true, mergeRule: false, changes: [],
      contracts: 3, open: { pendingItems: 4 }, traffic, followUps
    });
  });

  it('leaves the zone of a resource that does not answer in its empty state', async () => {
    const refusing = async () => {
      throw new Error('down');
    };
    expect(await loadOverview({ ...answering, decisions: refusing, microcksApis: refusing, openProposals: refusing,
      contractChanges: refusing, trafficCoverage: refusing, divergenceFollowUps: refusing })).toEqual({
      entries: [], teamRule: false, mergeRule: false, changes: [], contracts: null, open: null, traffic: null, followUps: null
    });
  });
});

describe('divergencesToJudge', () => {
  const divergence = { apiName: 'Order API', apiVersion: '1.3', operation: 'POST /orders', part: 'request', location: 'body', field: 'email', rule: 'required-field-absent' };
  const followUp = (awaitsDecision: boolean) => ({
    divergence, treatment: 'require-decision', alert: true, pullRequest: 'on-demand', awaitsDecision, choice: 'none'
  });

  it('counts the divergences that wait for a person to judge them', () => {
    const followUps = { mode: 'alert-pr-on-demand', update: 'documented-only', rules: [], apis: [], alerts: 3,
      followUps: [followUp(true), followUp(false), followUp(true)] };
    expect(divergencesToJudge(followUps)).toBe(2);
  });

  it('gives no figure while the follow-ups are unread', () => {
    expect(divergencesToJudge(null)).toBeNull();
    expect(divergencesToJudge({})).toBeNull();
  });
});

describe('clockTime', () => {
  it('writes hours and minutes on a 24-hour clock', () => {
    expect(clockTime('2026-12-04T10:42:00Z', 'en')).toMatch(/^\d{2}:42$/);
  });
});

describe('forgeName', () => {
  it('names the forge on the opening button', () => {
    expect(forgeName('github')).toBe('GitHub');
    expect(forgeName('azure-devops')).toBe('Azure DevOps');
    expect(forgeName('gitlab')).toBe('gitlab');
  });
});
