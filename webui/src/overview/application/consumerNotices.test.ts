import { describe, expect, it } from 'vitest';
import type { ConsumerNotice } from '../../shared/kernel/foundry';
import { consumerNoticeLines } from './consumerNotices';

// The French labels of the zone, word for word as the message file writes them.
const french = {
  'ui.overview.consumerNotices.operation': '{0}, appelée par {1},',
  'ui.overview.consumerNotices.and': 'et',
  'ui.overview.consumerNotices.subscribed': '{0}, à laquelle {1} est abonnée,',
  'ui.overview.consumerNotices.one': '{0} {1} → {2} proposée : {3} est touchée · {4} {5}',
  'ui.overview.consumerNotices.many': '{0} {1} → {2} proposée : {3} sont touchées · {4} {5}'
};

const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();

const notice = (overrides: Partial<ConsumerNotice> = {}): ConsumerNotice => ({
  api: 'acme-payments', currentVersion: '2.4.1', proposedVersion: '3.0.0', noticedAt: local(2026, 12, 9, 11, 5),
  operations: [{ operation: 'refunds.create', services: ['checkout-service'] }],
  ...overrides
});

describe('the notices to the consumers (FR-303)', () => {
  it('writes a notice as one dated line naming the operation touched and the service of the team that calls it (AC-02)', () => {
    expect(consumerNoticeLines(french, [notice()])).toEqual([{
      key: '0 acme-payments 3.0.0', api: 'acme-payments',
      text: 'acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, appelée par checkout-service, est touchée · 2026-12-09 11:05'
    }]);
  });

  it('names every operation touched and every service of the team that calls it', () => {
    const [line] = consumerNoticeLines(french, [notice({ operations: [
      { operation: 'refunds.create', services: ['checkout-service', 'checkout-batch'] },
      { operation: 'payments.capture', services: ['checkout-batch'] }] })]);
    expect(line?.text).toBe('acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, appelée par checkout-service, checkout-batch, '
      + 'et payments.capture, appelée par checkout-batch, sont touchées · 2026-12-09 11:05');
  });

  // EP-003-S07 AC-02: the team subscribed without traffic receives the same notice, naming its subscription.
  it('names the team subscribed when no service of it is seen calling the operation', () => {
    const [line] = consumerNoticeLines(french, [notice({ noticedAt: local(2026, 12, 10, 9, 30),
      operations: [{ operation: 'refunds.create', services: [], subscribedTeam: 'checkout-team' }] })]);
    expect(line?.text).toBe('acme-payments v2.4.1 → v3.0.0 proposée : refunds.create, à laquelle checkout-team est abonnée, est touchée · 2026-12-10 09:30');
  });

  it('keeps the order Foundry gave, the most recent first', () => {
    expect(consumerNoticeLines(french, [notice({ proposedVersion: '3.1.0' }), notice()]).map(line => line.key))
      .toEqual(['0 acme-payments 3.1.0', '1 acme-payments 3.0.0']);
  });
});
