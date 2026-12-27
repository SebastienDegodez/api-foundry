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
  'ui.score.criterion.agents': 'Agents',
  'ui.score.criterion.humans': 'Humains',
  'ui.score.criterion.points': '{0} {1}',
  'ui.score.criterion.conforming-examples': 'Exemples conformes',
  'ui.score.criterion.guide': 'Guide',
  'ui.score.detail.madeUp': 'Vos bonus compensent.',
  'ui.score.state.earned': 'Acquis',
  'ui.score.state.partial': 'Partiel',
  'ui.score.state.todo': 'À faire',
  'ui.score.state.extra': 'En plus',
  'ui.score.why.presentation': 'On sait à quoi sert l’API.',
  'ui.score.why.conforming-examples': 'Un exemple montre la forme d’un appel.',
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
      start: [],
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

  it('writes the points of each family and of each criterion for the owner team, open where something is to do', async () => {
    const describe22 = { criterion: 'described-fields', agents: 15, humans: 15, count: 22, places: ['id'] };
    const hook = setup(async () => ({ ...detailed, improvements: [describe22] }));
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    const families = hook.result.current.score?.families ?? [];
    expect(families.map(({ name, points, open }) => ({ name, points, open }))).toEqual([
      { name: 'Comprendre', open: true, points: [
        { key: 'agents', audience: 'Agents', points: '0 / 15', bar: { width: '0%', full: false } },
        { key: 'humans', audience: 'Humains', points: '10 / 25', bar: { width: '40%', full: false } }
      ] },
      { name: 'Appeler sans surprise', open: false, points: [{ key: 'humans', audience: 'Humains', points: '5 / 10', bar: { width: '50%', full: false } }] }
    ]);
    expect(families.flatMap(({ criteria }) => criteria.map(({ name, stateText, points, open }) => [name, stateText, points, open]))).toEqual([
      ['Champs et paramètres décrits', 'À faire', ['Agents 0 / 15', 'Humains 0 / 15'], false],
      ['API présentée', 'Acquis', ['Humains 10 / 10'], false],
      ['Chemins sans verbe', 'Partiel', ['Humains 5 / 10'], false]
    ]);
    expect(families[0]?.criteria[1]).toMatchObject({ why: 'On sait à quoi sert l’API.', toDo: null, madeUp: null });
    // Points are missing, and none is left to gain there: the bonuses fill the total.
    expect(families[1]?.criteria[0]).toMatchObject({ toDo: null, madeUp: 'Vos bonus compensent.' });
    expect(families[0]?.criteria[0]?.madeUp).toBeNull();
    hook.unmount();
  });

  it('keeps a family earned in full closed, and what the person opens or closes', async () => {
    const earned: ContractScore = { ...totals, humans: { ...totals.humans, criteria: [{ criterion: 'presentation', family: 'understand', earned: 10, possible: 10 }] } };
    const hook = setup(async () => earned);
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    const family = () => hook.result.current.score?.families[0];
    expect([family()?.open, family()?.points[0]?.bar]).toEqual([false, { width: '100%', full: true }]);
    act(() => family()?.toggle(true));
    act(() => family()?.criteria[0]?.toggle(true));
    expect([family()?.open, family()?.criteria[0]?.open]).toEqual([true, true]);
    act(() => family()?.toggle(false));
    expect([family()?.open, family()?.criteria[0]?.open]).toEqual([false, true]);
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

  it('writes the points a bonus adds, without a bar, and those it could add, the family closed', async () => {
    const hook = setup(async () => ({ ...detailed,
      humans: { ...totals.humans, criteria: [{ criterion: 'contact', family: 'bonus', earned: 2, possible: 0 }] },
      improvements: [{ criterion: 'guide', agents: 0, humans: 2, count: 1, places: [] }] }));
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    const bonus = hook.result.current.score?.families.at(-1);
    expect(bonus).toMatchObject({ name: 'Bonus', open: false, points: [{ key: 'humans', audience: 'Humains', points: '+2', bar: null }] });
    expect(bonus?.criteria.map(({ name, stateText, points, toDo }) => [name, stateText, points, toDo?.gain ?? null])).toEqual([
      ['Guide', 'En plus', [], 'Humains +2'], ['Contact', 'Acquis', ['Humains +2'], null]
    ]);
    hook.unmount();
  });

  describe('how to earn points (#976)', () => {
    const examples = { criterion: 'conforming-examples', agents: 10, humans: 20, count: 8, places: ['POST /claims › 201', 'GET /claims › 200'] };
    const errors = { criterion: 'declared-errors', agents: 4, humans: 4, count: 1, places: ['POST /claims/{claimId}/close'] };
    const extra = (criterion: string) => ({ criterion, agents: 0, humans: 2, count: 1, places: [] });
    const missing: ContractScore = { ...totals, humans: { ...totals.humans, criteria: [
      { criterion: 'conforming-examples', family: 'understand', earned: 0, possible: 20 },
      { criterion: 'declared-errors', family: 'recover', earned: 6, possible: 10 }
    ] } };
    const read = async (improvements: ContractScore['improvements'], input: Partial<ContractScoreViewModelInput> = {}) => {
      const api = fakeFoundryApi({ contractScore: async () => ({ ...missing, improvements }) });
      const { result } = renderHook(() => useContractScoreViewModel({ api, name: 'claims-api', labels, ...input }));
      await waitFor(() => expect(result.current.score).not.toBeNull());
      const criterion = (name: string) => result.current.score?.families.flatMap(({ criteria }) => criteria).find(one => one.criterion === name);
      return { result, criterion };
    };

    it('starts with the three that bring the most (AC-01)', async () => {
      const { result } = await read([examples, errors, extra('contact'), extra('guide')]);
      expect(result.current.score?.start.map(({ criterion, text, gain }) => [criterion, text, gain])).toEqual([
        ['conforming-examples', 'Ajouter 8 exemples', 'Agents +10 · Humains +20'],
        ['declared-errors', 'Déclarer les erreurs de 1 opération', 'Agents +4 · Humains +4'],
        ['contact', 'Ajouter un contact', 'Humains +2']
      ]);
    });

    it('opens the criterion chosen, and its family', async () => {
      const { result, criterion } = await read([examples, errors, extra('contact')]);
      act(() => result.current.score?.start[2]?.show());
      expect([result.current.score?.families.at(-1)?.open, criterion('contact')?.open, criterion('declared-errors')?.open]).toEqual([true, true, false]);
    });

    it('writes on each criterion why it counts, what to do, the points it brings and where', async () => {
      const { criterion } = await read([examples, errors]);
      expect(criterion('conforming-examples')).toMatchObject({
        why: 'Un exemple montre la forme d’un appel.',
        toDo: { text: 'Ajouter 8 exemples', gain: 'Agents +10 · Humains +20', places: ['POST /claims › 201', 'GET /claims › 200'], more: 'et 6 de plus', help: null }
      });
      expect(criterion('declared-errors')?.toDo?.more).toBeNull();
    });

    it('leads to Generate for the examples and to the Audit for the errors, on the version scored (AC-02, AC-03)', async () => {
      const onGenerate = vi.fn();
      const onAudit = vi.fn();
      const { criterion } = await read([examples, errors, extra('contact')], { onGenerate, onAudit });
      const help = (name: string) => criterion(name)?.toDo?.help;
      expect(help('conforming-examples')).toMatchObject({ note: 'Ils comptent dans l’apport de Foundry.', text: 'Générer les exemples' });
      expect(help('declared-errors')).toMatchObject({ note: null, text: 'Voir le constat de l’audit' });
      expect(help('contact')).toBeNull();
      help('conforming-examples')?.open();
      expect(onGenerate).toHaveBeenCalledWith({ name: 'claims-api', version: '1.0' });
      expect(onAudit).not.toHaveBeenCalled();
      help('declared-errors')?.open();
      expect(onAudit).toHaveBeenCalledWith({ name: 'claims-api', version: '1.0' });
    });

    it('says what the status waits for, even without a point to gain', async () => {
      const { result } = await read([{ criterion: 'encrypted-calls', agents: 0, humans: 0, count: 1, places: ['http://claims.test'] }]);
      expect(result.current.score?.start[0]).toMatchObject({ text: 'Passer 1 serveur en https', gain: 'Débloque le statut' });
    });

    it('starts nowhere for another team, nor when nothing is left to earn (AC-04)', async () => {
      expect((await read(null)).result.current.score?.start).toEqual([]);
      expect((await read([])).result.current.score?.start).toEqual([]);
    });
  });
});
