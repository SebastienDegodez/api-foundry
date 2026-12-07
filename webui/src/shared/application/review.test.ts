import { describe, expect, it } from 'vitest';
import { labelOf } from '../kernel/labels';
import { aiGenerated, automaticAcceptance, automaticMerge, automaticMergeLine, clockTime, confidenceOf, corrected, fieldOf, latestDecisions, numbered, observedCallsText, originKinds, outsideContractFields, pullRequestUnavailable, shown, tally, techniqueFilters, techniqueSubtitle, valuesByOrigin, wrapPoints } from './review';

const item = (operation: string, itemName: string, technique: string, decision = 'pending', kinds: string[] = []) => ({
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
    expect(originKinds(pastry[2]!)).toEqual(['contract', 'generator']);
  });

  it('keeps the most recent decision of each item, the journal listing it first', () => {
    const latest = latestDecisions([
      { operation: 'GET /x', itemName: 'a', decision: 'accepted', reviewer: 'Claire' },
      { operation: 'GET /x', itemName: 'a', decision: 'corrected', reviewer: 'Karim' },
      { operation: 'GET /x', itemName: 'b', decision: 'rejected', reviewer: 'Karim' }
    ]);
    expect(latest.get('GET /x a')?.reviewer).toBe('Claire');
    expect(latest.get('GET /x b')?.decision).toBe('rejected');
  });

  it('knows an item a reviewer corrected by the origin of one of its values', () => {
    expect(corrected(item('GET /x', 'a', 'nominal', 'pending', ['contract', 'reviewer']))).toBe(true);
    expect(corrected(pastry[0]!)).toBe(false);
  });

  it('counts the accepted, rejected and pending items of the delivery bar', () => {
    expect(tally(pastry)).toEqual({ accepted: 1, rejected: 1, withdrawn: 0, pending: 1 });
  });

  it('shows the time of a decision on a 24-hour clock in English as in French', () => {
    const afternoon = new Date(2026, 11, 2, 14, 5).toISOString();
    expect(clockTime(afternoon, 'en')).toBe('14:05');
    expect(clockTime(afternoon, 'fr')).toBe('14:05');
  });

  it('lists the origins of an item in the order of the value sources, whatever the order of its values', () => {
    expect(originKinds(item('GET /a', 'n', 'nominal', 'pending', ['reviewer', 'technique', 'dictionary', 'contract'])))
      .toEqual(['contract', 'dictionary', 'technique', 'reviewer']);
    expect(originKinds(item('GET /a', 'arazzo', 'arazzo', 'pending', ['reviewer', 'arazzo', 'generator'])))
      .toEqual(['generator', 'arazzo', 'reviewer']);
    expect(originKinds(item('GET /a', 'n', 'nominal', 'pending', ['unknown', 'gherkin']))).toEqual(['gherkin', 'unknown']);
  });

  it('lists the Microcks expressions of a traffic item after the value sources and before what a person corrected', () => {
    expect(originKinds(item('GET /a', 'traffic-1', 'traffic', 'pending', ['reviewer', 'expression', 'generator'])))
      .toEqual(['generator', 'expression', 'reviewer']);
  });

  it('names the class of an item by the values its technique set and a status that is not a success', () => {
    const boundary = { values: [{ path: 'request.body.price', value: '0.01', kind: 'technique' },
      { path: 'request.body.name', value: '"Eclair"', kind: 'dictionary' }] };
    expect(techniqueSubtitle(boundary, '200')).toBe('price = 0.01');
    expect(techniqueSubtitle({ values: [] }, '404')).toBe('→ 404');
    expect(techniqueSubtitle({ values: [] }, null)).toBe('');
    expect(fieldOf('response.body[0].name')).toBe('name');
    expect(fieldOf('response.body[0]')).toBe('body');
  });

  it('names a value the technique set once, though request and response both carry it', () => {
    const echoed = { values: [{ path: 'request.body.price', value: '999.99', kind: 'technique' },
      { path: 'response.body.price', value: '999.99', kind: 'technique' }] };
    expect(techniqueSubtitle(echoed, '200')).toBe('price = 999.99');
  });

  it('groups the fields of an item by the origin of their values, each field once', () => {
    const values = [{ path: 'request.body.name', kind: 'dictionary' }, { path: 'request.body.size', kind: 'contract' },
      { path: 'response.body.name', kind: 'dictionary' }, { path: 'request.body.price', kind: 'technique' },
      { path: 'response.body.size', kind: 'contract' }];
    expect(valuesByOrigin({ values })).toEqual([{ kind: 'contract', fields: ['size'] },
      { kind: 'dictionary', fields: ['name'] }, { kind: 'technique', fields: ['price'] }]);
  });

  it('reads the calls a traffic item stands for in its « Traced from » cell, nothing for another item', () => {
    const label = (key: string, ...values: unknown[]) => labelOf({ 'ui.review.observedCalls.one': '{0} call',
      'ui.review.observedCalls.many': '{0} calls' }, key, ...values);
    expect([{ observedCalls: 120 }, { observedCalls: 1 }, { observedCalls: null }, {}]
      .map(item => observedCallsText(label, item))).toEqual(['120 calls', '1 call', '', '']);
  });

  it('names the fields of an item outside the contract once each, by their last name', () => {
    expect(outsideContractFields({ notes: [
      { path: 'response.body.amount', reason: 'OutsideContract' },
      { path: 'response.body', reason: 'IncompleteExchange' },
      { path: 'request.parameters.amount', reason: 'OutsideContract' },
      { path: 'request.body.size', reason: 'OutsideContract' }] })).toEqual(['amount', 'size']);
    expect(outsideContractFields({})).toEqual([]);
  });

  it('flags an item holding a value an AI filled, and only it', () => {
    expect(aiGenerated({ values: [{ kind: 'contract' }, { kind: 'ai' }] })).toBe(true);
    expect(aiGenerated({ values: [{ kind: 'generator' }, { kind: 'dictionary' }] })).toBe(false);
    expect(aiGenerated({ values: [] })).toBe(false);
  });

  it('gives an item its confidence score as Foundry computes it, and none for a Foundry that gives no score', () => {
    const confidence = { score: '0.64', belowThreshold: true, shares: [{ kind: 'ai', values: 1, weight: '0.40', contribution: '0.08' }] };

    expect(confidenceOf({ confidence })).toBe(confidence);
    expect(confidenceOf({})).toEqual({ score: null, belowThreshold: false, shares: [] });
  });
});

describe('the team rule of automatic acceptance (zone 1)', () => {
  it('is on from the threshold, paused while the threshold is not valid, off otherwise', () => {
    expect(automaticAcceptance({ automaticAcceptance: true, thresholdInvalid: false })).toBe('on');
    expect(automaticAcceptance({ automaticAcceptance: true, thresholdInvalid: true })).toBe('paused');
    expect(automaticAcceptance({ automaticAcceptance: false, thresholdInvalid: false })).toBe('off');
    expect(automaticAcceptance(null)).toBe('off');
  });

  it('counts an example the team rule accepted as accepted', () => {
    expect(tally([{ decision: 'automatically_accepted' }, { decision: 'accepted' }, { decision: 'pending' }]))
      .toEqual({ accepted: 2, rejected: 0, withdrawn: 0, pending: 1 });
  });

  it('counts a withdrawn example apart, neither accepted nor pending', () => {
    expect(tally([{ decision: 'withdrawn' }, { decision: 'automatically_accepted' }]))
      .toEqual({ accepted: 1, rejected: 0, withdrawn: 1, pending: 0 });
  });

  it('reads the decision of an item past the entries of an automatic merge', () => {
    const latest = latestDecisions([
      { operation: 'GET /a', itemName: 'n', decision: 'automatically_merged', reviewer: 'team rule' },
      { operation: 'GET /a', itemName: 'n', decision: 'automatic_merge_stopped', reviewer: 'team rule' },
      { operation: 'GET /a', itemName: 'n', decision: 'automatically_accepted', reviewer: 'team rule', reason: '0.95 ≥ 0.90' }
    ]);
    expect(latest.get('GET /a n')?.decision).toBe('automatically_accepted');
  });

  it('zone 1 reads the automatic merge on only when the team allows it', () => {
    expect(automaticMerge({ allowed: true, state: 'none' })).toBe('on');
    expect(automaticMerge({ allowed: false, state: 'merged' })).toBe('off');
    expect(automaticMerge(null)).toBe('off');
  });

  it('says where the automatic merge of the pull request stands, nothing before Foundry took it', () => {
    expect(automaticMergeLine(null)).toBeNull();
    expect(automaticMergeLine({ state: 'none' })).toBeNull();
    expect(automaticMergeLine({ state: 'merged', address: 'https://github.com/o/r/pull/42', detail: '9f8e7d6c5b' }))
      .toEqual({ state: 'merged', key: 'ui.review.autoMerge.merged', parameters: ['https://github.com/o/r/pull/42', '9f8e7d6'] });
    expect(automaticMergeLine({ state: 'awaiting', address: 'https://github.com/o/r/pull/42', detail: null }))
      .toEqual({ state: 'awaiting', key: 'ui.review.autoMerge.awaiting', parameters: ['https://github.com/o/r/pull/42', ''] });
    expect(automaticMergeLine({ state: 'stopped', cause: 'forge-refused', detail: 'Review required' }))
      .toEqual({ state: 'stopped', key: 'ui.review.autoMerge.stopped',
        parameters: ['ui.review.autoMerge.cause.forge-refused', 'Review required'] });
  });
});

describe('the delivery bar (zone 6)', () => {
  const target = [{ forge: 'github', name: 'payments/order-api' }];

  it('offers the pull request once an example is accepted and a repository is named', () => {
    expect(pullRequestUnavailable({ accepted: 1 }, target)).toBeNull();
  });

  it('offers only the ZIP without an accepted example', () => {
    expect(pullRequestUnavailable({ accepted: 0 }, target)).toBe('ui.review.pullRequest.noAccepted');
  });

  it('says so when the team space names no repository', () => {
    expect(pullRequestUnavailable({ accepted: 2 }, [])).toBe('ui.review.pullRequest.noRepository');
  });

  it('keeps the opening of a pull request apart from the decisions of an item', () => {
    const latest = latestDecisions([
      { operation: 'POST /orders', itemName: 'nominal', decision: 'pull_request_opened' },
      { operation: 'POST /orders', itemName: 'nominal', decision: 'accepted' }]);
    expect(latest.get('POST /orders nominal')?.decision).toBe('accepted');
  });
});

describe('the long references of an example row (zone 3)', () => {
  it('wraps an operation before each slash and a scenario reference after each dot and colon, never inside a word', () => {
    expect(wrapPoints('GET /payments/{paymentId}')).toEqual(['GET ', '/payments', '/{paymentId}']);
    expect(wrapPoints('payments.feature:Pay an unknown payment')).toEqual(['payments.', 'feature:', 'Pay an unknown payment']);
    expect(wrapPoints('—')).toEqual(['—']);
  });
});
