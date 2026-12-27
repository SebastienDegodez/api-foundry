import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import type { ContractScore } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useContractScoreViewModel, type ContractScoreViewModelInput } from './useContractScoreViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.score.agents': 'Agents : {0} / {1}',
  'ui.score.humans': 'Humains : {0} / {1}',
  'ui.score.scored': 'Version {0}, notée le {1}',
  'ui.score.points': '{0} / {1}',
  'ui.score.notCounted': 'non compté',
  'ui.score.criterion.described-fields': 'Champs et paramètres décrits',
  'ui.score.criterion.presentation': 'API présentée',
  'ui.score.criterion.paths-without-verb': 'Chemins sans verbe',
  'ui.score.family.understand': 'Comprendre',
  'ui.score.family.call': 'Appeler sans surprise'
};

const totals: ContractScore = {
  version: '1.0', scoredAt: '2026-12-27T12:00:00Z',
  agents: { earned: 11, possible: 55, criteria: null },
  humans: { earned: 25, possible: 60, criteria: null }
};

const detailed: ContractScore = {
  ...totals,
  agents: { ...totals.agents, criteria: [{ criterion: 'described-fields', family: 'understand', earned: 0, possible: 15 }] },
  humans: { ...totals.humans, criteria: [{ criterion: 'described-fields', family: 'understand', earned: 0, possible: 15 }, { criterion: 'presentation', family: 'understand', earned: 10, possible: 10 }, { criterion: 'paths-without-verb', family: 'call', earned: 5, possible: 10 }] }
};

const setup = (contractScore: ContractScoreViewModelInput['api']['contractScore']) =>
  renderHook((props: ContractScoreViewModelInput) => useContractScoreViewModel(props),
    { initialProps: { api: fakeFoundryApi({ contractScore }), name: 'claims-api', labels } });

describe('useContractScoreViewModel', () => {
  it('writes the points for the agents and for the humans, the version scored and its day (AC-01)', async () => {
    const hook = setup(async () => totals);
    expect(hook.result.current.score).toBeNull();
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    expect(hook.result.current.score).toEqual({
      totals: [{ key: 'agents', text: 'Agents : 11 / 55', width: '20%' }, { key: 'humans', text: 'Humains : 25 / 60', width: `${(25 / 60) * 100}%` }],
      scored: 'Version 1.0, notée le 2026-12-27',
      families: []
    });
    hook.unmount();
  });

  it('writes the points of each criterion for the owner team, « non compté » where the grid does not count it (AC-02)', async () => {
    const hook = setup(async () => detailed);
    await waitFor(() => expect(hook.result.current.score?.families).toEqual([
      { family: 'understand', name: 'Comprendre', criteria: [
        { criterion: 'described-fields', name: 'Champs et paramètres décrits', agents: '0 / 15', humans: '0 / 15' },
        { criterion: 'presentation', name: 'API présentée', agents: 'non compté', humans: '10 / 10' }
      ] },
      { family: 'call', name: 'Appeler sans surprise', criteria: [
        { criterion: 'paths-without-verb', name: 'Chemins sans verbe', agents: 'non compté', humans: '5 / 10' }
      ] }
    ]));
    hook.unmount();
  });

  it('draws an empty bar when nothing in the contract can be counted', async () => {
    const hook = setup(async () => ({ ...totals, agents: { earned: 0, possible: 0, criteria: null } }));
    await waitFor(() => expect(hook.result.current.score?.totals[0]?.width).toBe('0%'));
    hook.unmount();
  });

  it('shows nothing for an API without points, nor when the reading fails (AC-04)', async () => {
    for (const answer of [async () => null, async () => { throw new Error('unreachable'); }]) {
      const hook = setup(answer);
      await act(async () => {});
      expect(hook.result.current.score).toBeNull();
      hook.unmount();
    }
  });

  it('drops the points of an API the screen no longer shows', async () => {
    let answerLate: (score: ContractScore) => void = () => undefined;
    const hook = setup(name => (name === 'claims-api' ? new Promise(resolve => { answerLate = resolve; }) : Promise.resolve(null)));
    hook.rerender({ api: fakeFoundryApi(), name: 'orders-events', labels });
    await act(async () => answerLate(totals));
    expect(hook.result.current.score).toBeNull();
    hook.unmount();
  });
});
