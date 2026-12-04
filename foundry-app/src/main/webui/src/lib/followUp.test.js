import { describe, expect, it } from 'vitest';
import { CHOICES, DECISIONS, FOLLOW_UPS, MODES, contractUpdatePath, contractUpdatePullRequestPath, decidedText,
  followUpOf, reference, replaced, stateText, testProposalPath } from './followUp.js';
import { labelOf } from './labels.js';

const labels = {
  'ui.followUp.state.ignored': 'Ignored',
  'ui.followUp.state.decision': 'Decision required',
  'ui.followUp.state.alertDecision': 'Alert · decision required',
  'ui.followUp.state.alert': 'Alert · {0}',
  'ui.followUp.pr.on-demand': 'PR on demand',
  'ui.followUp.pr.only': 'PR only',
  'ui.followUp.decided': '{0} · {1} · {2}',
  'ui.followUp.choice.implementation-suspect': 'Implementation looks wrong'
};
const label = (key, ...parameters) => labelOf(labels, key, ...parameters);

const operation = { apiName: 'Order API', apiVersion: '1.3', operation: 'POST /orders' };
const status = { part: '201', location: 'body', field: 'status', rule: 'value-outside-enum' };
const email = { part: 'request', location: 'body', field: 'customer.email', rule: 'required-field-absent' };
const followUp = (divergence, fields) => ({ divergence: reference(operation, divergence), treatment: 'signal',
  alert: true, pullRequest: 'on-demand', awaitsDecision: false, choice: 'none', ...fields });
const followUps = { mode: 'alert-pr-on-demand', followUps: [followUp(status, {}), followUp(email, { alert: false })],
  alerts: 1 };

describe('the follow-up of each divergence', () => {
  it('reads and writes the resources of the follow-ups, the decisions, the test and the update', () => {
    expect([FOLLOW_UPS, DECISIONS, CHOICES, MODES]).toEqual(['/api/traffic/divergences/follow-ups',
      '/api/traffic/divergences/decisions', ['contract-outdated', 'implementation-suspect'],
      ['alert-pr-on-demand', 'alert-and-pr', 'pr-only']]);
    expect(testProposalPath(operation)).toBe(
      '/api/traffic/divergences/test-proposal?api=Order%20API&version=1.3&operation=POST%20%2Forders');
    expect(contractUpdatePath(operation)).toBe('/api/traffic/divergences/contract-update?api=Order%20API&version=1.3');
    expect(contractUpdatePullRequestPath({ apiName: 'Order API', apiVersion: '1.3', digest: 'ab' })).toBe(
      '/api/traffic/divergences/contract-update/pull-request?api=Order%20API&version=1.3&digest=ab');
  });

  it('finds the follow-up of a divergence by its reference', () => {
    expect(followUpOf(followUps, operation, email)).toBe(followUps.followUps[1]);
    expect(followUpOf(followUps, { ...operation, apiVersion: '2.0' }, email)).toBeNull();
    expect(followUpOf(null, operation, email)).toBeNull();
  });

  it('writes each state, ignored first, then a decision awaited, then the pull request', () => {
    expect([
      followUp(status, { treatment: 'ignore', alert: false, pullRequest: 'none' }),
      followUp(status, { treatment: 'require-decision', awaitsDecision: true }),
      followUp(status, { treatment: 'require-decision', awaitsDecision: true, alert: false }),
      followUp(status, {}),
      followUp(status, { alert: false, pullRequest: 'only' }),
      null
    ].map(state => stateText(label, state))).toEqual(['Ignored', 'Alert · decision required', 'Decision required',
      'Alert · PR on demand', 'PR only', '']);
  });

  it('writes who decided and when, nothing before', () => {
    expect(decidedText(label, followUp(email, { choice: 'implementation-suspect', decider: 'ines',
      decidedAt: '2026-12-04T10:02:00Z' }))).toBe('Implementation looks wrong · ines · 2026-12-04 10:02');
    expect(decidedText(label, followUp(email, {}))).toBe('');
    expect(decidedText(label, null)).toBe('');
  });

  it('replaces the follow-up Foundry answered and counts the alerts again', () => {
    const answered = followUp(email, { alert: true, choice: 'implementation-suspect' });
    expect(replaced(followUps, answered)).toEqual({ ...followUps, followUps: [followUps.followUps[0], answered],
      alerts: 2 });
    expect(replaced(null, answered)).toBeNull();
  });
});
