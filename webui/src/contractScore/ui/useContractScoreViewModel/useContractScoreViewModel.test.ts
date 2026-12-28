import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import type { ContractScore } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useContractScoreViewModel, type ContractScoreViewModelInput } from './useContractScoreViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.score.status': '{0} · {1} %',
  'ui.score.status.human-only': 'Human-only',
  'ui.score.status.not-ready': 'Pas prête',
  'ui.score.status.basic': 'Base',
  'ui.score.limit.broken-reference': 'Une référence ne mène à rien.',
  'ui.score.limit.encrypted-calls': 'Un serveur est en http.',
  'ui.score.scored': 'Version {0}, notée le {1}',
  'ui.score.points': '{0} / {1}',
  'ui.score.share': '{0} % · {1} / {2}',
  'ui.score.gain': '+{0}',
  'ui.score.status.toConfirm': '{0}, à confirmer',
  'ui.score.grace.one': '« {0} » jusqu’au {1}, il manque 1 point.',
  'ui.score.grace.many': '« {0} » jusqu’au {1}, il manque {2} points.',
  'ui.score.grace.limits': '« {0} » jusqu’au {1}, à corriger :',
  'ui.score.moves.others.one': 'Voir l’autre changement',
  'ui.score.moves.others.many': 'Voir les {0} autres changements',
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
  'ui.score.state.earned': 'Acquis',
  'ui.score.state.partial': 'Partiel',
  'ui.score.state.todo': 'À faire',
  'ui.score.criterion.declared-errors': 'Erreurs attendues déclarées',
  'ui.score.family.toDo.one': '1 à corriger',
  'ui.score.family.toDo.many': '{0} à corriger',
  'ui.score.family.earned': 'Acquis',
  'ui.score.family.recover': 'Se rattraper après une erreur',
  'ui.score.criterion.contact': 'Contact',
  'ui.score.family.follow': 'Suivre l’évolution',
  'ui.score.criterion.agents': 'Agents',
  'ui.score.criterion.humans': 'Humains',
  'ui.score.criterion.conforming-examples': 'Exemples conformes',
  'ui.score.criterion.guide': 'Guide',
  'ui.score.why.presentation': 'On sait à quoi sert l’API.',
  'ui.score.source': 'Voir la source',
  'ui.score.source.newWindow': '(nouvelle fenêtre)',
  'ui.score.proof.conforming-examples': 'Mesuré par une étude',
  'ui.score.source.conforming-examples': 'https://docs.example.test/fr/preuves#added-examples',
  'ui.score.proof.guide': 'Usage, sans preuve directe',
  'ui.score.why.conforming-examples': 'Un exemple montre la forme d’un appel.',
  'ui.score.criterion.described-fields': 'Champs et paramètres décrits',
  'ui.score.criterion.presentation': 'API présentée',
  'ui.score.criterion.paths-without-verb': 'Chemins sans verbe',
  'ui.score.family.understand': 'Comprendre',
  'ui.score.family.call': 'Appeler sans surprise'
};

const AGENTS = { audience: 'agents' as const, name: 'Agents' };
const HUMANS = { audience: 'humans' as const, name: 'Humains' };

const totals: ContractScore = {
  version: '1.0', scoredAt: '2026-12-27T12:00:00Z',
  agents: { earned: 11, possible: 55, percent: 20, status: 'human-only', limits: ['broken-reference', 'encrypted-calls'], families: [{ family: 'understand', earned: 11, possible: 55 }], criteria: null },
  humans: { earned: 25, possible: 60, percent: 41, status: 'basic', limits: [], families: [{ family: 'understand', earned: 23, possible: 56 }, { family: 'follow', earned: 2, possible: 4 }], criteria: null },
  improvements: null,
  moves: []
};

const toDo = (criterion: string, agents: number, humans: number, count = 1, places: string[] = []) => ({ criterion, agents, humans, count, places });
const examples = toDo('conforming-examples', 10, 20, 8, ['POST /claims › 201', 'GET /claims › 200']);
const errors = toDo('declared-errors', 4, 4, 1, ['POST /claims/{claimId}/close']);
const guide = toDo('guide', 0, 2);

// What the owner team reads: the examples and the errors to correct, and a guide to add.
const detailed: ContractScore = {
  ...totals,
  humans: { ...totals.humans,
    families: [{ family: 'understand', earned: 10, possible: 32 }, { family: 'call', earned: 10, possible: 10 }, { family: 'recover', earned: 6, possible: 10 }, { family: 'follow', earned: 2, possible: 2 }],
    criteria: [
      { criterion: 'conforming-examples', family: 'understand', earned: 0, possible: 20 }, { criterion: 'presentation', family: 'understand', earned: 10, possible: 10 }, { criterion: 'guide', family: 'understand', earned: 0, possible: 2 },
      { criterion: 'paths-without-verb', family: 'call', earned: 10, possible: 10 }, { criterion: 'declared-errors', family: 'recover', earned: 6, possible: 10 },
      { criterion: 'contact', family: 'follow', earned: 2, possible: 2 }
    ] },
  improvements: [examples, errors, guide]
};

const setup = (contractScore: ContractScoreViewModelInput['api']['contractScore']) =>
  renderHook((props: ContractScoreViewModelInput) => useContractScoreViewModel(props),
    { initialProps: { api: fakeFoundryApi({ contractScore }), name: 'claims-api', labels } });

describe('useContractScoreViewModel', () => {
  it.each([[3, null], [4, 'Voir l’autre changement'], [5, 'Voir les 2 autres changements']])('shows the three last moves first, of %i, the others folded', async (count, others) => {
    const { criteria: _, limits: __, families: ___, ...standing } = totals.agents;
    const audience = { from: standing, to: { ...standing, earned: 12 }, criteria: null };
    const moves = Array.from({ length: count }, (_, day) => ({ at: `2026-12-1${9 - day}T12:00:00Z`, version: '1.0', cause: 'contract' as const, agents: audience, humans: audience }));
    const hook = setup(async () => ({ ...totals, moves }));
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    expect(hook.result.current.score?.moves?.first.map(move => move.key.slice(0, 10))).toEqual(['2026-12-19', '2026-12-18', '2026-12-17']);
    expect(hook.result.current.score?.moves?.others?.text ?? null).toBe(others);
    hook.unmount();
  });

  it.each([['nothing is too heavy', [], null], ['an older Foundry says nothing of it', undefined, null], ['a list has no maximum',
    [{ correction: 'write-maximum' as const, count: 1, operations: [{ operation: 'GET /claims', sent: null, received: { rowTokens: 490, tooManyRows: 21, maximum: null, suggestedMaximum: 20 } }] }], ['GET /claims']]
  ])('tells what is too heavy for an agent when %s (#1021 AC-06)', async (_, overloads, operations) => {
    const hook = setup(async () => (overloads ? { ...detailed, overloads } : detailed));
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    expect(hook.result.current.score?.overloads?.flatMap(line => line.operations.map(one => one.operation)) ?? null).toEqual(operations);
    hook.unmount();
  });

  it('writes where each audience stands, what holds its status, the points of each family, the version scored and its day (AC-01, AC-02)', async () => {
    const hook = setup(async () => totals);
    expect(hook.result.current.score).toBeNull();
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    expect(hook.result.current.score).toEqual({
      standings: [
        { ...AGENTS, status: 'Human-only', share: '20 % · 11 / 55', width: '20%' },
        { ...HUMANS, status: 'Base', share: '41 % · 25 / 60', width: '41%' }
      ],
      reasons: [{ text: 'Une référence ne mène à rien.', audiences: [AGENTS] }, { text: 'Un serveur est en http.', audiences: [AGENTS] }],
      scored: 'Version 1.0, notée le 2026-12-27',
      first: null,
      overloads: null,
      moves: null,
      families: [
        { family: 'understand', name: 'Comprendre', points: [{ ...AGENTS, points: '11 / 55', width: '20%' }, { ...HUMANS, points: '23 / 56', width: '41%' }], detail: null },
        { family: 'follow', name: 'Suivre l’évolution', points: [{ ...HUMANS, points: '2 / 4', width: '50%' }], detail: null }
      ],
      withheld: true
    });
    hook.unmount();
  });

  it('tells once a reason that holds the status of both audiences', async () => {
    const hook = setup(async () => ({ ...totals, humans: { ...totals.humans, limits: ['encrypted-calls'] } }));
    await waitFor(() => expect(hook.result.current.score?.reasons).toEqual([
      { text: 'Une référence ne mène à rien.', audiences: [AGENTS] }, { text: 'Un serveur est en http.', audiences: [AGENTS, HUMANS] }]));
    hook.unmount();
  });

  it.each([[0, 'à corriger :'], [1, 'il manque 1 point.'], [4, 'il manque 4 points.']])('says until when a status is kept since the grid changed, and what it takes to keep it, for %i missing points (#979)', async (missingPoints, asked) => {
    const hook = setup(async () => ({ ...totals, humans: { ...totals.humans, limits: ['broken-reference'], grace: { until: '2027-01-26T12:00:00Z', missingPoints } }, agents: { ...totals.agents, limits: [] } }));
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    expect(hook.result.current.score?.standings[1]?.status).toBe('Base, à confirmer');
    expect(hook.result.current.score?.reasons.map(({ text }) => text)).toEqual([`« Base » jusqu’au 2027-01-26, ${asked}`, 'Une référence ne mène à rien.']);
    hook.unmount();
  });

  it('shows no move when an older Foundry gives none', async () => {
    const { moves: _, ...older } = totals;
    const hook = setup(async () => older);
    await waitFor(() => expect(hook.result.current.score).not.toBeNull());
    expect(hook.result.current.score?.moves).toBeNull();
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

  describe('what the owner team reads (#976, #995, #998)', () => {
    const read = async (score: ContractScore = detailed, input: Partial<ContractScoreViewModelInput> = {}) => {
      const api = fakeFoundryApi({ contractScore: async () => score });
      const { result } = renderHook(() => useContractScoreViewModel({ api, name: 'claims-api', labels, ...input }));
      await waitFor(() => expect(result.current.score).not.toBeNull());
      const family = (name: string) => result.current.score?.families.find(one => one.family === name)?.detail;
      const criterion = (name: string) => result.current.score?.families.flatMap(({ detail }) => detail?.criteria ?? []).find(one => one.criterion === name);
      const open = () => result.current.score?.families.flatMap(({ family, detail }) =>
        [...(detail?.open ? [family] : []), ...(detail?.criteria ?? []).filter(one => one.open).map(one => one.criterion)]);
      return { score: () => result.current.score, family, criterion, open };
    };

    it('says on each family what is left to correct, and on each criterion how it stands, all closed at first', async () => {
      const { score, open } = await read();
      expect(score()?.withheld).toBe(false);
      expect(score()?.families.map(({ name, points, detail }) => [name, points.at(-1)?.points, points.at(-1)?.width, detail?.summary, detail?.earned])).toEqual([
        ['Comprendre', '10 / 32', '31%', '2 à corriger', false],
        ['Appeler sans surprise', '10 / 10', '100%', 'Acquis', true],
        ['Se rattraper après une erreur', '6 / 10', '60%', '1 à corriger', false],
        ['Suivre l’évolution', '2 / 2', '100%', 'Acquis', true]
      ]);
      expect(score()?.families.flatMap(({ detail }) => detail?.criteria ?? []).map(({ name, stateText, points }) => [name, stateText, points[0]?.points])).toEqual([
        ['Exemples conformes', 'À faire', '0 / 20'],
        ['Guide', 'À faire', '0 / 2'],
        ['API présentée', 'Acquis', '10 / 10'],
        ['Chemins sans verbe', 'Acquis', '10 / 10'],
        ['Erreurs attendues déclarées', 'Partiel', '6 / 10'],
        ['Contact', 'Acquis', '2 / 2']
      ]);
      expect(open()).toEqual([]);
    });

    it('names first what brings the most, whose criterion opens in its family', async () => {
      const { score, open } = await read();
      expect(score()?.first).toMatchObject({ criterion: 'conforming-examples', text: 'Ajouter 8 exemples', gains: [{ ...AGENTS, points: '+10' }, { ...HUMANS, points: '+20' }] });
      act(() => score()?.first?.show());
      expect(open()).toEqual(['understand', 'conforming-examples']);
    });

    it('says « Acquis » of a family only once every point of it is', async () => {
      const full = await read({ ...detailed, improvements: [], humans: { ...detailed.humans, criteria: [{ criterion: 'presentation', family: 'understand', earned: 10, possible: 10 }] } });
      expect(full.family('understand')).toMatchObject({ summary: 'Acquis', earned: true });
    });

    it('opens one family and one criterion at a time, and closes what the person closes', async () => {
      const { family, criterion, open } = await read();
      act(() => family('understand')?.toggle(true));
      act(() => criterion('conforming-examples')?.toggle(true));
      act(() => family('recover')?.toggle(true));
      act(() => criterion('declared-errors')?.toggle(true));
      expect(open()).toEqual(['recover', 'declared-errors']);
      // The browser tells that the first ones closed after the others opened.
      act(() => family('understand')?.toggle(false));
      act(() => criterion('conforming-examples')?.toggle(false));
      expect(open()).toEqual(['recover', 'declared-errors']);
      act(() => criterion('declared-errors')?.toggle(false));
      act(() => family('recover')?.toggle(false));
      expect(open()).toEqual([]);
    });

    it('writes the first five places of a criterion, then how many more', async () => {
      const places = Array.from({ length: 12 }, (_, index) => `Claim › field${index + 1}`);
      const { criterion } = await read({ ...detailed, improvements: [{ ...examples, count: 12, places }] });
      expect(criterion('conforming-examples')?.correction).toMatchObject({ places: places.slice(0, 5), more: 'et 7 de plus' });
    });

    it('writes on each criterion why it counts, what to do, the points that brings and where', async () => {
      const { criterion } = await read();
      expect(criterion('conforming-examples')).toMatchObject({ why: 'Un exemple montre la forme d’un appel.', correction: {
        text: 'Ajouter 8 exemples', gains: [{ ...AGENTS, points: '+10' }, { ...HUMANS, points: '+20' }], unlocks: null, places: ['POST /claims › 201', 'GET /claims › 200'], more: 'et 6 de plus', help: null
      } });
      expect(criterion('declared-errors')?.correction?.more).toBeNull();
      expect(criterion('guide')?.correction).toMatchObject({ gains: [{ ...HUMANS, points: '+2' }], places: [], more: null });
      expect(criterion('presentation')).toMatchObject({ why: 'On sait à quoi sert l’API.', correction: null });
    });

    it('tells how each criterion is proven, with the source it rests on, none for a usage (#1020)', async () => {
      const { criterion } = await read();
      expect(criterion('conforming-examples')?.proof).toEqual({
        text: 'Mesuré par une étude', source: { address: 'https://docs.example.test/fr/preuves#added-examples', text: 'Voir la source', newWindow: '(nouvelle fenêtre)' }
      });
      expect(criterion('guide')?.proof).toEqual({ text: 'Usage, sans preuve directe', source: null });
    });

    it('leads to Generate for the examples and to the Audit for the errors, on the version scored (AC-02, AC-03)', async () => {
      const onGenerate = vi.fn();
      const onAudit = vi.fn();
      const { criterion } = await read(detailed, { onGenerate, onAudit });
      const help = (name: string) => criterion(name)?.correction?.help;
      expect(help('conforming-examples')).toMatchObject({ note: 'Ils comptent dans l’apport de Foundry.', text: 'Générer les exemples' });
      expect(help('declared-errors')).toMatchObject({ note: null, text: 'Voir le constat de l’audit' });
      expect(help('guide')).toBeNull();
      help('conforming-examples')?.open();
      expect(onGenerate).toHaveBeenCalledWith({ name: 'claims-api', version: '1.0' });
      expect(onAudit).not.toHaveBeenCalled();
      help('declared-errors')?.open();
      expect(onAudit).toHaveBeenCalledWith({ name: 'claims-api', version: '1.0' });
    });

    it('says what a status waits for', async () => {
      const agents = { ...detailed.agents, criteria: [{ criterion: 'encrypted-calls', family: 'secure' as const, earned: 0, possible: 5 }] };
      const { score, criterion } = await read({ ...detailed, agents, improvements: [toDo('encrypted-calls', 5, 0)] });
      const expected = { text: 'Passer 1 serveur en https', gains: [{ ...AGENTS, points: '+5' }], unlocks: 'Débloque le statut' };
      expect(score()?.first).toMatchObject(expected);
      expect(criterion('encrypted-calls')?.correction).toMatchObject(expected);
    });

    it('names nothing first when nothing is left to earn (AC-04)', async () => {
      expect((await read({ ...detailed, improvements: [] })).score()?.first).toBeNull();
    });
  });
});
