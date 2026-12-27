import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import type { Contribution } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useContributionViewModel, type ContributionViewModelInput } from './useContributionViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.contribution.title': 'Avec Foundry et Microcks : +{0}',
  'ui.contribution.outOf': 'Sur {0} points possibles.',
  'ui.contribution.compared': 'Dernier trafic comparé au contrat : le {0} à {1}.',
  'ui.score.points': '{0} / {1}',
  'ui.score.bonus': '+{0}',
  'ui.score.moves.same': 'même total',
  'ui.score.moves.when': '{0} à {1}',
  'ui.score.moves.short.standing': '{0} → {1}',
  'ui.score.moves.criterion': '{0} : {1}',
  'ui.contribution.moves.cause': 'Foundry ou Microcks',
  'ui.contribution.need.owner': 'Équipe propriétaire connue'
};

const total: Contribution = { earned: 5, possible: 40, needs: null, trafficComparedAt: null };

const setup = (contribution: ContributionViewModelInput['api']['contribution']) =>
  renderHook((props: ContributionViewModelInput) => useContributionViewModel(props),
    { initialProps: { api: fakeFoundryApi({ contribution }), name: 'claims-api', labels } });

describe('useContributionViewModel', () => {
  it('writes the total for who reads it alone (AC-01)', async () => {
    const hook = setup(async () => total);
    expect(hook.result.current.contribution).toBeNull();
    await waitFor(() => expect(hook.result.current.contribution).toEqual({ title: 'Avec Foundry et Microcks : +5', outOf: 'Sur 40 points possibles.', compared: null, needs: null, moves: [] }));
    hook.unmount();
  });

  it('writes when the traffic was last compared with the contract', async () => {
    const at = new Date(2026, 11, 26, 9, 5).toISOString();
    const hook = setup(async () => ({ ...total, trafficComparedAt: at }));
    await waitFor(() => expect(hook.result.current.contribution?.compared).toBe('Dernier trafic comparé au contrat : le 2026-12-26 à 09:05.'));
    hook.unmount();
  });

  it('writes the points of each need for the owner team', async () => {
    const hook = setup(async () => ({ ...total, needs: [{ need: 'owner', earned: 5, possible: 5 }] }));
    await waitFor(() => expect(hook.result.current.contribution?.needs).toEqual([{ need: 'owner', name: 'Équipe propriétaire connue', points: '5 / 5' }]));
    hook.unmount();
  });

  it('writes why the total moved, with each need that did for the owner team alone (#980 AC-02)', async () => {
    const at = new Date(2026, 11, 28, 10, 0).toISOString();
    const move = { at, from: { earned: 5, possible: 40 }, to: { earned: 0, possible: 40 }, needs: null };
    const hook = setup(async () => ({ ...total, moves: [{ ...move, needs: [{ need: 'owner', from: { earned: 5, possible: 5 }, to: { earned: 0, possible: 5 } }] }, move] }));
    const line = { at, title: '2026-12-28 à 10:00 · Foundry ou Microcks', short: '+5 → +0' };
    await waitFor(() => expect(hook.result.current.contribution?.moves).toEqual([{ ...line, needs: ['Équipe propriétaire connue : −5'] }, { ...line, needs: [] }]));
    hook.unmount();
  });

  it.each([[45, '5 / 40 → 5 / 45'], [40, 'même total']])('tells what moved when the points earned did not, out of %i', async (possible, short) => {
    const hook = setup(async () => ({ ...total, moves: [{ at: '2026-12-28T10:00:00Z', from: { earned: 5, possible: 40 }, to: { earned: 5, possible }, needs: null }] }));
    await waitFor(() => expect(hook.result.current.contribution?.moves[0]?.short).toBe(short));
    hook.unmount();
  });

  it('shows nothing, and never +0, when there is nothing to read or when the reading fails', async () => {
    for (const answer of [async () => null, async () => { throw new Error('unreachable'); }]) {
      const hook = setup(answer);
      await act(async () => {});
      expect(hook.result.current.contribution).toBeNull();
      hook.unmount();
    }
  });

  it('drops the answer about an API the screen no longer shows', async () => {
    let answerLate: (contribution: Contribution) => void = () => undefined;
    const hook = setup(name => (name === 'claims-api' ? new Promise(resolve => { answerLate = resolve; }) : Promise.resolve(null)));
    hook.rerender({ api: fakeFoundryApi(), name: 'orders-events', labels });
    await act(async () => answerLate(total));
    expect(hook.result.current.contribution).toBeNull();
    hook.unmount();
  });
});
