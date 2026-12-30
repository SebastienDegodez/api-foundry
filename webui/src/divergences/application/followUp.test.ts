import { describe, expect, it } from 'vitest';
import type { FollowUp } from '../../shared/kernel/foundry';
import { CHOICES, CONTRACT_OUTDATED, IMPLEMENTATION_SUSPECT, RULE_IGNORED, decidedText, externalAddress, followUpOf, isOpen, openCount, reference, replaced, stateText } from './followUp';
import { labelOf } from '../../shared/kernel/labels';
import { aDivergenceFollowUps, aDivergenceList } from '../../testing/fakeFoundryApi';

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
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);

const operation = { apiName: 'Order API', apiVersion: '1.3', operation: 'POST /orders' };
const status = { part: '201', location: 'body', field: 'status', rule: 'value-outside-enum' };
const email = { part: 'request', location: 'body', field: 'customer.email', rule: 'required-field-absent' };
const followUp = (divergence: typeof status, fields: Partial<FollowUp>): FollowUp => ({ divergence: reference(operation, divergence), treatment: 'signal',
  alert: true, pullRequest: 'on-demand', awaitsDecision: false, choice: 'none', ...fields });
const followUps = { mode: 'alert-pr-on-demand', followUps: [followUp(status, {}), followUp(email, { alert: false })],
  alerts: 1 };

describe('the follow-up of each divergence', () => {
  it('names the choices of a decision', () => {
    expect(CHOICES).toEqual(['contract-outdated', 'implementation-suspect']);
  });

  it('finds the follow-up of a divergence by its reference', () => {
    expect(followUpOf(followUps, operation, email)).toBe(followUps.followUps[1]);
    expect(followUpOf(followUps, { ...operation, apiVersion: '2.0' }, email)).toBeNull();
    expect(followUpOf(null, operation, email)).toBeNull();
  });

  it('counts the divergences still to follow: all but those whose rule is ignored', () => {
    expect([isOpen(null), isOpen(followUp(status, {})), isOpen(followUp(status, { treatment: 'ignore' }))]).toEqual([true, true, false]);
    const [first, ...others] = aDivergenceFollowUps().followUps;
    expect(openCount(aDivergenceList(), aDivergenceFollowUps())).toBe(3);
    expect(openCount(aDivergenceList(), { followUps: [{ ...first!, treatment: 'ignore' }, ...others] })).toBe(2);
    expect(openCount(aDivergenceList(), null)).toBe(3);
    expect(openCount(null, null)).toBe(0);
  });

  it('writes each state, ignored first, then a decision awaited, then the pull request', () => {
    expect([
      followUp(status, { treatment: 'ignore', alert: false, pullRequest: 'none' }),
      followUp(status, { treatment: 'require-decision', awaitsDecision: true }),
      followUp(status, { treatment: 'require-decision', awaitsDecision: true, alert: false }),
      followUp(status, {}),
      followUp(status, { alert: false, pullRequest: 'only' }),
      null
    ].map((state: any) => stateText(label, state))).toEqual(['Ignored', 'Alert · decision required', 'Decision required',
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

describe('the choices and the address of the Microcks test', () => {
  it('names the two answers of « Who is right? » and the rule ignored', () => {
    expect([CONTRACT_OUTDATED, IMPLEMENTATION_SUSPECT, RULE_IGNORED]).toEqual(['contract-outdated', 'implementation-suspect', 'rule-ignored']);
    expect(CHOICES).toEqual([CONTRACT_OUTDATED, IMPLEMENTATION_SUSPECT]);
  });

  it('follows only a web address, never a script or a relative one', () => {
    expect(externalAddress('https://microcks.acme.test/#/tests')).toBe('https://microcks.acme.test/#/tests');
    expect(externalAddress('HTTP://microcks.acme.test')).toBe('HTTP://microcks.acme.test');
    expect([externalAddress('javascript:alert(1)'), externalAddress('/tests'), externalAddress(''), externalAddress(null)]).toEqual([null, null, null, null]);
  });
});
