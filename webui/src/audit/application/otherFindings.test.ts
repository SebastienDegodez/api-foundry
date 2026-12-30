import { describe, expect, it } from 'vitest';
import { anAuditOverview } from '../../testing/fakeFoundryApi';
import { foundContracts, typesWith, type OtherFinding } from './otherFindings';

const [payments, refunds] = anAuditOverview().contracts as [ReturnType<typeof anAuditOverview>['contracts'][number], ReturnType<typeof anAuditOverview>['contracts'][number]];
const divergence = (overrides: Partial<OtherFinding> = {}): OtherFinding => ({
  key: 'd1', apiName: 'Payments API', apiVersion: '1.0.0', level: 'error', message: 'email absent', where: 'POST /payments', why: '', notes: [], rule: '', settled: false, ...overrides
});
const traffic = (...findings: OtherFinding[]) => [{ type: 'traffic', findings }];

describe('the findings of another part of Foundry, beside those of the audit', () => {
  it('counts them in the contract they are about, under their own type', () => {
    const [found, other] = foundContracts([payments, refunds], traffic(divergence(), divergence({ key: 'd2', level: 'info' })));
    expect(found).toMatchObject({ key: payments.key, audited: payments, errors: 2, warnings: 2, infos: 1 });
    expect(found?.types.at(-1)).toEqual({ type: 'traffic', errors: 1, warnings: 0, infos: 1 });
    expect(other).toMatchObject({ key: refunds.key, errors: 0, types: [], others: [] });
  });

  it('gives them once to an API audited twice, on its primary source', () => {
    const copy = { ...payments, key: 'git:payments.yaml', source: 'git', role: 'secondary' };
    for (const audited of [[payments, copy], [copy, payments]]) {
      expect(foundContracts(audited, traffic(divergence())).filter(contract => contract.others.length > 0).map(contract => contract.key)).toEqual([payments.key]);
    }
  });

  it('lists an API known only by them after the contracts audited', () => {
    const found = foundContracts([refunds], traffic(divergence(), divergence({ key: 'd2' })));
    expect(found.map(contract => [contract.key, contract.audited === null, contract.errors])).toEqual([[refunds.key, false, 0], ['unaudited:Payments API 1.0.0', true, 2]]);
  });

  it('keeps the settled ones with their contract, and counts them nowhere', () => {
    const settled = traffic(divergence({ settled: true }));
    expect(foundContracts([refunds], settled)[1]).toMatchObject({ errors: 0, warnings: 0, infos: 0, types: [], others: settled });
    expect(typesWith([], settled)).toEqual([]);
  });
});
