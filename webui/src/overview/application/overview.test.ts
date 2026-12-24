import { describe, expect, it } from 'vitest';
import type { DecisionEntry, DeliveredExample, TeamPartnerDecision } from '../../shared/kernel/foundry';
import { automaticallyAccepted, automaticallyMerged, builtBy, byTeamRule, clockTime, deliveredExampleRows, deliveries, divergencesToJudge, forgeOf, latestEntries, loadOverview, microcksParts, microcksReading, pullRequests, teamJournal } from './overview';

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

  describe('the journal of the team (zone 9) with the openings of its APIs to partner companies (FR-601)', () => {
    const partner = (at: string, kind: TeamPartnerDecision['kind'] = 'opening'): TeamPartnerDecision =>
      ({ api: 'acme-payments', by: 'Inès', at, company: 'lumen-bank', companyName: 'Lumen Bank', kind });
    const decided = (decidedAt?: string): DecisionEntry => ({ decision: 'accepted', decidedAt });
    const instants = (journal: ReturnType<typeof teamJournal>) =>
      journal.map(line => (line.kind === 'partner' ? `partner ${line.decision.at}` : `decision ${line.entry.decidedAt}`));

    it('merges both journals, the most recent first', () => {
      expect(instants(teamJournal(
        [decided('2026-12-12T09:00:00Z'), decided('2026-12-10T09:00:00Z')],
        [partner('2026-12-13T10:00:00Z', 'closing'), partner('2026-12-11T10:00:00Z'), partner('2026-12-01T10:00:00Z')]
      ))).toEqual(['partner 2026-12-13T10:00:00Z', 'decision 2026-12-12T09:00:00Z', 'partner 2026-12-11T10:00:00Z',
        'decision 2026-12-10T09:00:00Z', 'partner 2026-12-01T10:00:00Z']);
    });

    it('puts a decision on a proposal before an opening of the same instant, and keeps one of unknown instant in its place', () => {
      expect(instants(teamJournal([decided('2026-12-10T10:00:00Z')], [partner('2026-12-10T10:00:00Z')])))
        .toEqual(['decision 2026-12-10T10:00:00Z', 'partner 2026-12-10T10:00:00Z']);
      expect(instants(teamJournal([decided(), decided('2026-12-09T10:00:00Z')], [partner('2026-12-10T10:00:00Z')])))
        .toEqual(['decision undefined', 'partner 2026-12-10T10:00:00Z', 'decision 2026-12-09T10:00:00Z']);
    });

    it('is either journal alone when the other is empty', () => {
      expect(instants(teamJournal([decided('2026-12-10T10:00:00Z')], []))).toEqual(['decision 2026-12-10T10:00:00Z']);
      expect(instants(teamJournal([], [partner('2026-12-10T10:00:00Z')]))).toEqual(['partner 2026-12-10T10:00:00Z']);
    });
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

const refund: DeliveredExample = {
  api: 'acme-payments', version: '2.3.0', operation: 'POST /refunds', example: 'remboursement-partiel-25-eur',
  technique: 'boundary-values', origins: ['traffic'], reviewedBy: 'Claire', openedAt: '2026-12-10T09:00:00Z',
  pullRequest: { address: 'https://github.com/paiements/acme-payments/pull/482', number: '482' }, state: 'merged', delivered: true
};

describe('the delivered examples journal (FR-104)', () => {
  it('keeps each entry as the resource gives it, in its order, with the day the pull request opened in UTC', () => {
    const closed = { ...refund, example: 'remboursement-total-devise-jpy', reviewedBy: null, origins: [], state: 'closed' as const,
      delivered: false, openedAt: '2026-12-11T23:30:00-02:00', pullRequest: { address: 'https://github.com/paiements/acme-payments/pull/488', number: '488' } };
    expect(deliveredExampleRows([closed, refund])).toEqual([
      { key: 'https://github.com/paiements/acme-payments/pull/488 POST /refunds remboursement-total-devise-jpy', api: 'acme-payments',
        version: '2.3.0', operation: 'POST /refunds', example: 'remboursement-total-devise-jpy', technique: 'boundary-values', origins: [],
        reviewedBy: null, openedOn: '2026-12-12', pullRequest: { address: 'https://github.com/paiements/acme-payments/pull/488', number: '488' },
        linked: true, state: 'closed', delivered: false, microcks: [] },
      { key: 'https://github.com/paiements/acme-payments/pull/482 POST /refunds remboursement-partiel-25-eur', api: 'acme-payments',
        version: '2.3.0', operation: 'POST /refunds', example: 'remboursement-partiel-25-eur', technique: 'boundary-values', origins: ['traffic'],
        reviewedBy: 'Claire', openedOn: '2026-12-10', pullRequest: { address: 'https://github.com/paiements/acme-payments/pull/482', number: '482' },
        linked: true, state: 'merged', delivered: true, microcks: [] }
    ]);
  });

  it('links only a pull request at an https address, and leaves an unreadable opening without a day', () => {
    const row = deliveredExampleRows([{ ...refund, openedAt: 'soon', pullRequest: { address: 'javascript:alert(1)', number: '1' } }])[0]!;
    expect([row.linked, row.openedOn]).toEqual([false, '']);
  });

  it('lists nothing without an entry', () => {
    expect(deliveredExampleRows([])).toEqual([]);
  });
});

describe('what Microcks holds of a delivered example (FR-104, NFR-03)', () => {
  it('reads imported with the last test, dated in UTC to the minute', () => {
    expect(microcksParts('2.3.0', { import: 'imported', lastTest: { outcome: 'passed', at: '2027-01-06T09:12:41Z' }, laterVersion: null }))
      .toEqual([{ label: 'imported', args: [] }, { label: 'passed', args: ['2027-01-06', '09:12'] }]);
    expect(microcksParts('2.3.0', { import: 'imported', lastTest: { outcome: 'failed', at: '2027-01-07T15:03:00+01:00' }, laterVersion: null }))
      .toEqual([{ label: 'imported', args: [] }, { label: 'failed', args: ['2027-01-07', '14:03'] }]);
  });

  it('reads never tested, not imported, and not yet in the later version', () => {
    expect(microcksParts('2.3.0', { import: 'imported', lastTest: null, laterVersion: null })).toEqual([{ label: 'neverTested', args: [] }]);
    expect(microcksParts('2.3.0', { import: 'not-imported', lastTest: null, laterVersion: null })).toEqual([{ label: 'notImported', args: [] }]);
    expect(microcksParts('2.3.0', { import: 'not-yet-in-later-version', lastTest: null, laterVersion: '2.4.0' }))
      .toEqual([{ label: 'laterVersion', args: ['2.3.0', '2.4.0'] }]);
  });

  it('reads nothing before the first reading, nor a state it does not know', () => {
    expect(microcksParts('2.3.0', null)).toEqual([]);
    expect(microcksParts('2.3.0', undefined)).toEqual([]);
    expect(microcksParts('2.3.0', { import: 'archived' as 'imported', lastTest: null, laterVersion: null })).toEqual([]);
  });

  it('dates the last reading and tells whether it is stale', () => {
    expect(microcksReading({ microcksReadAt: '2027-01-07T08:00:00Z', stale: true })).toEqual({ readOn: '2027-01-07', stale: true });
    expect(microcksReading({ microcksReadAt: '2027-01-07T08:00:00Z' })).toEqual({ readOn: '2027-01-07', stale: false });
    expect(microcksReading({ microcksReadAt: null, stale: false })).toBeNull();
    expect(microcksReading(null)).toBeNull();
  });
});

describe('loadOverview', () => {
  const traffic = { windowDays: 7, windowHours: 168, apis: [], unreached: [] };
  const followUps = { mode: 'alert-pr-on-demand', update: 'documented-only', rules: [], apis: [], followUps: [], alerts: 0 };
  const proposed = {
    id: 'b6f1d1c0', flow: 'payment-webhooks', proposedAt: '2026-12-09T10:00:00Z', operations: 3, state: 'pending' as const,
    decidedBy: null, decidedAt: null
  };
  const notice = { api: 'acme-payments', currentVersion: '2.4.1', proposedVersion: '3.0.0', noticedAt: '2026-12-09T11:05:00Z',
    operations: [{ operation: 'refunds.create', services: ['checkout-service'] }] };
  const opening = { api: 'acme-payments', by: 'Inès', at: '2026-12-10T10:00:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'opening' as const };
  const masking = { api: 'acme-payments', by: 'Inès', at: '2026-12-14T10:05:00Z', kind: 'masking' as const,
    mask: { operation: 'DELETE /methods/{id}', name: 'methods.delete', field: null, example: null } };
  const recette = { api: 'acme-payments', by: 'Inès', at: '2026-12-12T10:00:00Z', kind: 'withdrawal' as const };
  const answering = {
    url: (path: string) => path,
    messages: async () => ({ messages: {}, language: 'en' }),
    decisions: async () => ({ entries: [{ decision: 'accepted', decidedAt: 'x' }], automaticAcceptance: true, automaticMerge: false }),
    contractChanges: async () => ({ changes: [] }),
    partnerDecisions: async () => ({ decisions: [opening], masks: [masking], recettes: [recette] }),
    deliveredExamples: async () => ({ entries: [refund], microcksReadAt: '2027-01-07T08:00:00Z', stale: true }),
    proposedContracts: async () => ({ contracts: [proposed] }),
    proposedContract: async () => { throw new Error('not asked'); },
    acceptProposedContract: async () => { throw new Error('not asked'); },
    rejectProposedContract: async () => { throw new Error('not asked'); },
    microcksApis: async () => [1, 2, 3],
    openProposals: async () => ({ pendingItems: 4 }),
    trafficCoverage: async () => traffic,
    divergenceFollowUps: async () => followUps,
    proposalCoverage: async () => { throw new Error('not asked'); },
    consumerNotices: async () => ({ notices: [notice] })
  };

  it('reads the ten resources of the overview', async () => {
    expect(await loadOverview(answering)).toEqual({
      entries: [{ decision: 'accepted', decidedAt: 'x' }], partnerDecisions: [masking, recette, opening], teamRule: true, mergeRule: false, changes: [], delivered: [refund],
      reading: { readOn: '2027-01-07', stale: true }, proposed: [proposed], contracts: 3, open: { pendingItems: 4 }, traffic, followUps,
      notices: [notice]
    });
  });

  it('leaves the zone of a resource that does not answer in its empty state', async () => {
    const refusing = async () => {
      throw new Error('down');
    };
    expect(await loadOverview({ ...answering, decisions: refusing, partnerDecisions: refusing, microcksApis: refusing, openProposals: refusing,
      contractChanges: refusing, deliveredExamples: refusing, proposedContracts: refusing, trafficCoverage: refusing, divergenceFollowUps: refusing, consumerNotices: refusing })).toEqual({
      entries: [], partnerDecisions: [], teamRule: false, mergeRule: false, changes: [], delivered: [], reading: null, proposed: null, contracts: null, open: null, traffic: null, followUps: null,
      notices: null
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
