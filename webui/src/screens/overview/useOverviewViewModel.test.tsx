import { renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useOverviewViewModel } from './useOverviewViewModel';

const labels = {
  'ui.overview.contracts.microcks': '{0} from Microcks',
  'ui.overview.builtBy.share': '{0}% by AI',
  'ui.overview.log.teamRule': 'Team rule',
  'ui.overview.log.accepted': 'accepted {0}',
  'ui.overview.log.teamRuleSummary': 'auto-accepted {0} examples',
  'ui.overview.log.teamRuleOn': 'on',
  'ui.overview.log.teamRuleOff': 'off',
  'ui.overview.log.mergeRuleSummary': 'auto-merged {0} pull requests',
  'ui.overview.log.mergeRuleOff': 'merge off',
  'ui.overview.deliveries.kind.examples': 'examples',
  'ui.overview.deliveries.opened': 'Opened',
  'ui.overview.deliveries.merged': 'Merged automatically'
};
const address = 'https://github.com/o/r/pull/42';

describe('useOverviewViewModel', () => {
  it('shapes what the resources answer', async () => {
    const api = fakeFoundryApi({
      decisions: async () => ({
        automaticAcceptance: true,
        entries: [
          { decision: 'accepted', reviewer: 'Ada', itemName: 'getOrder', operation: 'GET /orders', decidedAt: '2026-12-04T10:00:00Z' },
          { decision: 'automatically_accepted', itemName: 'x', decidedAt: '2026-12-04T09:00:00Z' },
          { decision: 'pull_request_opened', reason: address, decidedAt: '2026-12-04T08:00:00Z' }
        ]
      }),
      microcksApis: async () => [{}, {}, {}],
      openProposals: async () => ({ pendingItems: 5, values: 4, aiValues: 1 })
    });
    const { result } = renderHook(() => useOverviewViewModel({ api, labels, language: 'en' }));
    await waitFor(() => expect(result.current.pending).toBe(5));
    const vm = result.current;
    expect(vm.contractsFigure).toBe('3');
    expect(vm.contractsHint).toBe('3 from Microcks');
    expect([vm.builtByFigure, vm.builtByHint]).toEqual(['75%', '25% by AI']);
    expect(vm.log.map(row => [row.who, row.what])).toEqual([['Ada', 'accepted getOrder'], ['Team rule', 'ui.overview.log.automatically_accepted'], ['', 'ui.overview.log.pull_request_opened']]);
    expect(vm.pullRequests).toEqual([{ address, forge: 'GitHub', number: '42', kind: 'examples', file: '', status: 'Opened' }]);
    expect(vm.teamRule).toEqual({ title: 'Team rule', summary: 'auto-accepted 1 examples', state: 'on' });
    expect(vm.mergeRule).toEqual({ title: 'Team rule', summary: 'auto-merged 0 pull requests', state: 'merge off' });
    expect(vm.noDelivery).toBe(false);
  });

  it('shows empty states, never an invented figure, when nothing answers', async () => {
    const down = async () => {
      throw new Error('down');
    };
    const api = fakeFoundryApi({ decisions: down, contractChanges: down, microcksApis: down, openProposals: down });
    const { result } = renderHook(() => useOverviewViewModel({ api, labels, language: 'en' }));
    await waitFor(() => expect(result.current.contractsFigure).toBe('—'));
    expect(result.current).toMatchObject({ pending: 0, builtByFigure: '—', noDelivery: true, log: [], pullRequests: [] });
  });
});
