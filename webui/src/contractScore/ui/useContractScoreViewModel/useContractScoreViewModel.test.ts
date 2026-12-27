import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import type { ContractScore } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useContractScoreViewModel, type ContractScoreViewModelInput } from './useContractScoreViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.score.agents': 'Agents : {0} / {1}',
  'ui.score.humans': 'Humains : {0} / {1}',
  'ui.score.status': '{0} · {1} %',
  'ui.score.status.not-ready': 'Pas prête',
  'ui.score.status.basic': 'Base',
  'ui.score.limit.broken-reference': 'Une référence ne mène à rien.',
  'ui.score.limit.encrypted-calls': 'Un serveur est en http.',
  'ui.score.scored': 'Version {0}, notée le {1}',
  'ui.score.points': '{0} / {1}',
  'ui.score.bonus': '+{0}',
  'ui.score.status.toConfirm': '{0}, à confirmer',
  'ui.score.grace.one': '« {0} » jusqu’au {1}, il manque 1 point.',
  'ui.score.grace.many': '« {0} » jusqu’au {1}, il manque {2} points.',
  'ui.score.grace.limits': '« {0} » jusqu’au {1}, à corriger :',
  'ui.score.moves.others.one': 'Voir l’autre changement',
  'ui.score.moves.others.many': 'Voir les {0} autres changements',
  'ui.score.improve.agents': 'Agents +{0}',
  'ui.score.improve.humans': 'Humains +{0}',
  'ui.score.improve.more': 'et {0} de plus',
  'ui.score.improve.status': 'Débloque le statut',
  'ui.score.improve.encrypted-calls.one': 'Passer 1 serveur en https',
  'ui.score.improve.others.one': 'Voir l’autre',
  'ui.score.improve.others.many': 'Voir les {0} autres',
  'ui.score.improve.generate': 'Générer les exemples',
  'ui.score.improve.generate.note': 'Ils comptent dans l’apport de Foundry.',
  'ui.score.improve.audit': 'Voir le constat de l’audit',
  'ui.score.improve.conforming-examples.many': 'Ajouter {0} exemples',
  'ui.score.improve.declared-errors.one': 'Déclarer les erreurs de 1 opération',
  'ui.score.improve.contact.one': 'Ajouter un contact',
  'ui.score.improve.guide.one': 'Ajouter un guide',
  'ui.score.improve.terms-of-use.one': 'Ajouter une licence',
  'ui.score.criterion.contact': 'Contact',
  'ui.score.family.bonus': 'Bonus',
  'ui.score.notCounted': 'non compté',
  'ui.score.criterion.described-fields': 'Champs et paramètres décrits',
  'ui.score.criterion.presentation': 'API présentée',
  'ui.score.criterion.paths-without-verb': 'Chemins sans verbe',
  'ui.score.family.understand': 'Comprendre',
  'ui.score.family.call': 'Appeler sans surprise'
};

const totals: ContractScore = {
  version: '1.0', scoredAt: '2026-12-27T12:00:00Z',
  agents: { earned: 11, possible: 55, percent: 20, status: 'not-ready', limits: ['broken-reference', 'encrypted-calls'], criteria: null },
  humans: { earned: 25, possible: 60, percent: 41, status: 'basic', limits: [], criteria: null },
  improvements: null,
  moves: []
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
  it.each([[3, null], [4, 'Voir l’autre changement'], [5, 'Voir les 2 autres changements']])('shows the three last moves first, of %i, the others folded', async (count, others) => {
    const { criteria: _, limits: __, ...standing } = totals.agents;
    const audience = { from: standing, to: { ...standing, earned: 12 }, criteria: null };
    const moves = Array.from({ length: count }, (_, day) => ({ at: `2026-12-1${9 - day}T12:00:00Z`, version: '1.0', cause: 'contract' as const, agents: audience, humans: audience }));
    const hook = setup(async () => ({ ...totals, moves }));
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    expect(hook.result.current.score?.moves?.first.map(move => move.key.slice(0, 10))).toEqual(['2026-12-19', '2026-12-18', '2026-12-17']);
    expect(hook.result.current.score?.moves?.others?.text ?? null).toBe(others);
    hook.unmount();
  });

  it('writes the points for the agents and for the humans, their status and its limits, the version scored and its day (AC-01)', async () => {
    const hook = setup(async () => totals);
    expect(hook.result.current.score).toBeNull();
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    expect(hook.result.current.score).toEqual({
      totals: [
        { key: 'agents', text: 'Agents : 11 / 55', status: 'Pas prête · 20 %', grace: null, limits: ['Une référence ne mène à rien.', 'Un serveur est en http.'], width: '20%' },
        { key: 'humans', text: 'Humains : 25 / 60', status: 'Base · 41 %', grace: null, limits: [], width: '41%' }
      ],
      scored: 'Version 1.0, notée le 2026-12-27',
      improvements: null,
      moves: null,
      families: []
    });
    hook.unmount();
  });

  it.each([[0, 'à corriger :'], [1, 'il manque 1 point.'], [4, 'il manque 4 points.']])('says until when a status is kept since the grid changed, and what it takes to keep it, for %i missing points (#979)', async (missingPoints, asked) => {
    const hook = setup(async () => ({ ...totals, humans: { ...totals.humans, grace: { until: '2027-01-26T12:00:00Z', missingPoints } } }));
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    expect(hook.result.current.score?.totals[1]).toMatchObject({ status: 'Base, à confirmer · 41 %', grace: `« Base » jusqu’au 2027-01-26, ${asked}` });
    hook.unmount();
  });

  it('shows no move when an older Foundry gives none', async () => {
    const { moves: _, ...older } = totals;
    const hook = setup(async () => older);
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    expect(hook.result.current.score?.moves).toBeNull();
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

  it('writes the points a bonus adds, without any possible ones', async () => {
    const hook = setup(async () => ({ ...detailed, humans: { ...totals.humans, criteria: [{ criterion: 'contact', family: 'bonus', earned: 2, possible: 0 }] } }));
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    expect(hook.result.current.score?.families.at(-1)).toEqual({
      family: 'bonus', name: 'Bonus', criteria: [{ criterion: 'contact', name: 'Contact', agents: 'non compté', humans: '+2' }]
    });
    hook.unmount();
  });

  describe('how to earn points (#976)', () => {
    const examples = { criterion: 'conforming-examples', agents: 10, humans: 20, count: 8, places: ['POST /claims › 201', 'GET /claims › 200'] };
    const errors = { criterion: 'declared-errors', agents: 4, humans: 4, count: 1, places: ['POST /claims/{claimId}/close'] };
    const extra = (criterion: string) => ({ criterion, agents: 0, humans: 2, count: 1, places: [] });
    const read = async (improvements: ContractScore['improvements'], input: Partial<ContractScoreViewModelInput> = {}) => {
      const api = fakeFoundryApi({ contractScore: async () => ({ ...detailed, improvements }) });
      const { result } = renderHook(() => useContractScoreViewModel({ api, name: 'claims-api', labels, ...input }));
      await waitFor(() => expect(result.current.score).not.toBeNull());
      return result.current.score?.improvements;
    };

    it('writes what to do, the points it brings and where, the first three apart from the others (AC-01)', async () => {
      const shown = await read([examples, errors, extra('contact'), extra('guide'), extra('terms-of-use')]);
      expect(shown?.first).toEqual([
        { criterion: 'conforming-examples', text: 'Ajouter 8 exemples', gain: 'Agents +10 · Humains +20', where: 'POST /claims › 201, GET /claims › 200 et 6 de plus', help: null },
        { criterion: 'declared-errors', text: 'Déclarer les erreurs de 1 opération', gain: 'Agents +4 · Humains +4', where: 'POST /claims/{claimId}/close', help: null },
        { criterion: 'contact', text: 'Ajouter un contact', gain: 'Humains +2', where: null, help: null }
      ]);
      expect(shown?.others).toEqual({ text: 'Voir les 2 autres', lines: [
        { criterion: 'guide', text: 'Ajouter un guide', gain: 'Humains +2', where: null, help: null },
        { criterion: 'terms-of-use', text: 'Ajouter une licence', gain: 'Humains +2', where: null, help: null }
      ] });
    });

    it('leads to Generate for the examples and to the Audit for the errors, on the version scored (AC-02, AC-03)', async () => {
      const onGenerate = vi.fn();
      const onAudit = vi.fn();
      const shown = await read([examples, errors, extra('contact')], { onGenerate, onAudit });
      expect(shown?.first.map(line => line.help && { note: line.help.note, text: line.help.text })).toEqual([
        { note: 'Ils comptent dans l’apport de Foundry.', text: 'Générer les exemples' }, { note: null, text: 'Voir le constat de l’audit' }, null
      ]);
      shown?.first[0]?.help?.open();
      expect(onGenerate).toHaveBeenCalledWith({ name: 'claims-api', version: '1.0' });
      expect(onAudit).not.toHaveBeenCalled();
      shown?.first[1]?.help?.open();
      expect(onAudit).toHaveBeenCalledWith({ name: 'claims-api', version: '1.0' });
    });

    it('says what the status waits for, even without a point to gain', async () => {
      const shown = await read([{ criterion: 'encrypted-calls', agents: 0, humans: 0, count: 1, places: ['http://claims.test'] }]);
      expect(shown?.first[0]).toMatchObject({ text: 'Passer 1 serveur en https', gain: 'Débloque le statut', where: 'http://claims.test' });
    });

    it('shows no list to another team, nor when nothing is left to earn (AC-04)', async () => {
      expect(await read(null)).toBeNull();
      expect(await read([])).toBeNull();
      expect((await read([examples, errors, extra('contact')]))?.others).toBeNull();
      expect((await read([examples, errors, extra('contact'), extra('guide')]))?.others?.text).toBe('Voir l’autre');
    });
  });
});
