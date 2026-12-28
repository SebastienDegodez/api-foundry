import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiScore, type Catalogue } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useCatalogueViewModel, type CatalogueViewModelInput } from './useCatalogueViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.catalogue.owner.common': 'Sans propriétaire',
  'ui.catalogue.owner.unknown': 'propriétaire inconnu',
  'ui.catalogue.imported': 'importée le {0} à {1}',
  'ui.catalogue.importedUnknown': 'date d\'import inconnue',
  'ui.catalogue.empty': 'Aucune API au catalogue',
  'ui.catalogue.emptyFiltered': 'Aucune API ne correspond à ces filtres.',
  'ui.catalogue.scope.all': 'Toutes',
  'ui.catalogue.scope.mine': 'Mes API',
  'ui.catalogue.scope.common': 'Sans propriétaire',
  'ui.catalogue.protocol.REST': 'REST',
  'ui.catalogue.protocol.EVENT': 'Événements',
  'ui.catalogue.protocol.GRAPHQL': 'GraphQL',
  'ui.catalogue.verified': 'vérifié il y a {0}',
  'ui.catalogue.stale': 'ancienne · {0}',
  'ui.catalogue.age.days': '{0} j',
  'ui.catalogue.age.hours': '{0} h',
  'ui.catalogue.age.minutes': '{0} min',
  'ui.catalogue.recent.line': '{0} {1} → {2} · {3} cassant · {4}',
  'ui.catalogue.recent.empty': 'Aucune version proposée en cours de comparaison pour l\'instant.',
  'ui.catalogue.audit.summary': 'audit : {0}, {1} · audité le {2} à {3}',
  'ui.catalogue.audit.errors.many': '{0} erreurs',
  'ui.catalogue.audit.warnings.many': '{0} avertissements',
  'ui.catalogue.audit.notYet': 'pas encore audité',
  'ui.catalogue.audit.failed': 'audit en échec le {0} à {1}',
  'ui.catalogue.withoutContract': 'sans contrat',
  'ui.catalogue.proposal.inReview': 'contrat proposé : en revue depuis le {0}',
  'ui.catalogue.proposal.accepted': 'contrat proposé : accepté le {0}',
  'ui.catalogue.proposal.rejected': 'contrat proposé : rejeté le {0}',
  'ui.catalogue.state.without-contract': 'Sans contrat',
  'ui.catalogue.state.proposed': 'Contrat proposé',
  'ui.catalogue.state.divergences': 'Avec écarts',
  'ui.changes.change.enum-value.response.removed': '{1} retirée de l\'énumération {0} de la réponse',
  'ui.catalogue.recent.divergence.line': '{0} · {1} · {2} · {3}',
  'ui.audit.rule.value-outside-enum': '{0} : une valeur hors de son enum',
  'ui.catalogue.scope.counted': '{0} · {1}',
  'ui.catalogue.counts': '{0} · {1}',
  'ui.catalogue.count.apis.many': '{0} API',
  'ui.catalogue.count.apis.one': '{0} API',
  'ui.catalogue.count.teams.many': '{0} équipes',
  'ui.catalogue.count.teams.one': '{0} équipe',
  'ui.catalogue.sort.verified': 'dernière vérification',
  'ui.catalogue.sort.name': 'nom',
  'ui.catalogue.sort.agents': 'note pour les agents',
  'ui.catalogue.sort.humans': 'note pour les humains',
  'ui.score.criterion.agents': 'Agents',
  'ui.score.criterion.humans': 'Humains',
  'ui.score.status': '{0} · {1} %',
  'ui.contribution.card': '+{0} avec Foundry et Microcks',
  'ui.score.status.toConfirm': '{0}, à confirmer',
  'ui.score.status.agent-native': 'Agent-native',
  'ui.score.status.ready': 'Prête',
  'ui.score.status.basic': 'Base',
  'ui.catalogue.reliability.trafficConfronted': 'Contrats confrontés au trafic',
  'ui.catalogue.reliability.replayedExamples': 'Exemples rejoués dans Microcks',
  'ui.catalogue.reliability.owned': 'API avec propriétaire',
  'ui.catalogue.reliability.share': '{0} / {1}'
};

const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();

const catalogue: Catalogue = { apis: [
  { name: 'acme-payments', version: '2.3.0', protocol: 'REST', owner: { kind: 'team', teams: ['payments-team'] }, importedAt: local(2026, 12, 9, 10, 12),
    audit: { errors: 2, warnings: 5, auditedAt: local(2026, 12, 9, 10, 20), failedAt: null } },
  { name: 'geo-referential', version: '1.3.0', protocol: 'REST', owner: { kind: 'common', teams: [] }, importedAt: local(2026, 12, 9, 9, 40),
    audit: { errors: null, warnings: null, auditedAt: null, failedAt: local(2026, 12, 9, 10, 20) } },
  { name: 'legacy-invoices', version: '1.0.0', protocol: 'REST', owner: { kind: 'unknown', teams: [] }, importedAt: local(2026, 12, 1, 8, 0),
    audit: { errors: null, warnings: null, auditedAt: null, failedAt: null } }
], verifiedAt: local(2026, 12, 10, 9, 0), ageMinutes: 8, stale: false, protocols: ['REST', 'EVENT', 'GRAPHQL'], recentChanges: [] };

const none = (overrides: Partial<Catalogue> = {}): Catalogue => ({ apis: [], verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST', 'EVENT', 'GRAPHQL'], recentChanges: [], ...overrides });

// The protocols Foundry offers, each under its label on the page (FR-101).
const offered = [{ value: 'REST', label: 'REST', chosen: false }, { value: 'EVENT', label: 'Événements', chosen: false }, { value: 'GRAPHQL', label: 'GraphQL', chosen: false }];

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const onChanges = vi.fn();
  const onOperations = vi.fn();
  const onProposed = vi.fn();
  const api = fakeFoundryApi({ catalogue: async () => catalogue, ...overrides });
  const hook = renderHook((props: Partial<CatalogueViewModelInput>) =>
    useCatalogueViewModel({ api, labels, onRefusal, onChanges, onOperations, onProposed, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal, onChanges, onOperations, onProposed };
}

describe('useCatalogueViewModel', () => {
  it('shows no API until Foundry answers', () => {
    const hook = setup({ catalogue: () => new Promise(() => {}) });
    expect(hook.result.current.rows).toBeNull();
    expect(hook.result.current.empty).toBeNull();
    hook.unmount();
  });

  it('writes each API with its owner, its version, its import date and the dated summary of its audit, « Sans propriétaire » never for an unknown owner', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    expect(hook.result.current.rows?.map(row => [row.name, row.owner, row.version, row.imported, row.audit])).toEqual([
      ['acme-payments', 'payments-team', 'v2.3.0', 'importée le 2026-12-09 à 10:12', 'audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20'],
      ['geo-referential', 'Sans propriétaire', 'v1.3.0', 'importée le 2026-12-09 à 09:40', null],
      ['legacy-invoices', 'propriétaire inconnu', 'v1.0.0', 'importée le 2026-12-01 à 08:00', 'pas encore audité']]);
    expect(hook.result.current.empty).toBeNull();
    hook.unmount();
  });

  // EP-002-S02 (FR-202): the address of the index of the catalogue for an agent, at the root of Foundry, whatever the catalogue says.
  it('gives the address of the index of the catalogue for an agent, before Foundry answers', () => {
    const hook = setup({ catalogue: () => new Promise(() => {}) });
    expect(hook.result.current.indexUrl).toBe('http://foundry/llms.txt');
    hook.unmount();
  });

  it('says that the catalogue lists no API yet', async () => {
    const hook = setup({ catalogue: async () => none() });
    await waitFor(() => expect(hook.result.current.empty).toBe('Aucune API au catalogue'));
    expect(hook.result.current.rows).toEqual([]);
    hook.unmount();
  });

  it('reports the refusal of the reading to the shell', async () => {
    const refusal = new FoundryRefusal('Sign in', 'NotSignedIn');
    const hook = setup({ catalogue: async () => { throw refusal; } });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ message: 'Sign in', reason: 'NotSignedIn' })));
    expect(hook.result.current.rows).toBeNull();
    hook.unmount();
  });

  it('ignores an answer that comes after the screen was left', async () => {
    const late = deferred<Catalogue>();
    const refused = deferred<Catalogue>();
    const hook = setup({ catalogue: () => late.promise });
    const other = setup({ catalogue: () => refused.promise });
    hook.unmount();
    other.unmount();
    late.resolve(catalogue);
    refused.reject(new Error('late'));
    await Promise.resolve();
    expect(hook.result.current.rows).toBeNull();
    expect(other.onRefusal).not.toHaveBeenCalled();
  });

  it('starts again for a new API and drops the answer of the first', async () => {
    const first = deferred<Catalogue>();
    const hook = setup({ catalogue: () => first.promise });
    hook.rerender({ api: fakeFoundryApi({ catalogue: async () => none() }) });
    await waitFor(() => expect(hook.result.current.rows).toEqual([]));
    await act(async () => {
      first.resolve(catalogue);
    });
    expect(hook.result.current.rows).toEqual([]);
    hook.unmount();
  });

  it('reads « Toutes » for every protocol first, and dates the last verification as Foundry found it', async () => {
    const catalogueOf = vi.fn(async () => catalogue);
    const hook = setup({ catalogue: catalogueOf });
    await waitFor(() => expect(hook.result.current.verification).toBe('vérifié il y a 8 min'));
    expect(catalogueOf).toHaveBeenCalledWith({ scope: 'all', protocol: null, state: null, sort: 'verified' });
    expect([hook.result.current.verifiedAt, hook.result.current.verifiedOn]).toEqual([local(2026, 12, 10, 9, 0), '2026-12-10 09:00']);
    expect(hook.result.current.stale).toBe(false);
    expect(hook.result.current.scopes).toEqual([
      { value: 'all', label: 'Toutes', chosen: true },
      { value: 'mine', label: 'Mes API', chosen: false },
      { value: 'common', label: 'Sans propriétaire', chosen: false }]);
    expect([hook.result.current.protocol, hook.result.current.protocols]).toEqual(['', offered]);
    expect(hook.result.current.state).toBe('');
    expect(hook.result.current.states).toEqual([
      { value: 'without-contract', label: 'Sans contrat', chosen: false },
      { value: 'proposed', label: 'Contrat proposé', chosen: false },
      { value: 'divergences', label: 'Avec écarts', chosen: false }]);
    hook.unmount();
  });

  // EP-001-S19 (FR-101): Foundry counts the APIs listed, their teams and the APIs of each scope under the other filters.
  it('writes the APIs and teams Foundry counted in the header and the APIs of each scope on its chip', async () => {
    const hook = setup({ catalogue: async () => ({ ...catalogue, counts: { apis: 24, teams: 6, scopes: { all: 24, mine: 12, common: 5 } } }) });
    await waitFor(() => expect(hook.result.current.counts).toBe('24 API · 6 équipes'));
    expect(hook.result.current.scopes.map(scope => scope.label)).toEqual(['Toutes · 24', 'Mes API · 12', 'Sans propriétaire · 5']);
    hook.unmount();
  });

  it('keeps the counts shown while the catalogue is read under other filters, and writes those Foundry answers then', async () => {
    const next = deferred<Catalogue>();
    const hook = setup({ catalogue: filter => (filter.protocol
      ? next.promise
      : Promise.resolve({ ...catalogue, counts: { apis: 24, teams: 6, scopes: { all: 24, mine: 12, common: 5 } } })) });
    await waitFor(() => expect(hook.result.current.counts).toBe('24 API · 6 équipes'));
    act(() => hook.result.current.chooseProtocol('REST'));
    await waitFor(() => expect(hook.result.current.rows).toBeNull());
    expect(hook.result.current.counts).toBe('24 API · 6 équipes');
    await act(async () => next.resolve({ ...catalogue, counts: { apis: 1, teams: 1, scopes: { all: 21, mine: 11, common: 4 } } }));
    expect([hook.result.current.counts, hook.result.current.scopes.map(scope => scope.label)])
      .toEqual(['1 API · 1 équipe', ['Toutes · 21', 'Mes API · 11', 'Sans propriétaire · 4']]);
    hook.unmount();
  });

  it('writes no count from a Foundry that does not count, the scopes under their names alone', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    expect([hook.result.current.counts, hook.result.current.scopes.map(scope => scope.label)]).toEqual([null, ['Toutes', 'Mes API', 'Sans propriétaire']]);
    hook.unmount();
  });

  // EP-001-S20 (FR-102, FR-104): the « Fiabilité du catalogue » panel, as Foundry counted the whole catalogue.
  it('writes the « Fiabilité du catalogue » panel Foundry counted, and none before the first pass', async () => {
    const hook = setup({ catalogue: async () => ({ ...catalogue, reliability: { trafficConfronted: { count: 21, of: 24 }, replayedExamples: 1312, owned: { count: 19, of: 24 } } }) });
    await waitFor(() => expect(hook.result.current.reliability).not.toBeNull());
    expect(hook.result.current.reliability?.map(line => `${line.label} ${line.value}`))
      .toEqual(['Contrats confrontés au trafic 21 / 24', 'Exemples rejoués dans Microcks 1\u202F312', 'API avec propriétaire 19 / 24']);
    hook.unmount();
    const before = setup();
    await waitFor(() => expect(before.result.current.rows).not.toBeNull());
    expect(before.result.current.reliability).toBeNull();
    before.unmount();
  });

  // EP-001-S19 (FR-101, NFR-03): the order is Foundry's; the page asks it, by last verification first, as the mock-up shows.
  it('asks the APIs by last verification first, then by name when chosen, under the same filters', async () => {
    const catalogueOf = vi.fn(async () => catalogue);
    const hook = setup({ catalogue: catalogueOf });
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    expect([hook.result.current.sort, hook.result.current.sorts]).toEqual(['verified', [
      { value: 'verified', label: 'dernière vérification' }, { value: 'name', label: 'nom' }]]);
    act(() => hook.result.current.chooseScope('mine'));
    act(() => hook.result.current.chooseSort('name'));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'mine', protocol: null, state: null, sort: 'name' }));
    expect(hook.result.current.sort).toBe('name');
    hook.unmount();
  });

  const team = (name: string): Catalogue['apis'][number] => ({ name, version: '1.0.0', protocol: 'REST', owner: { kind: 'team', teams: ['a-team'] }, importedAt: null });
  const scored = none({ apis: ['acme-geo', 'acme-loyalty', 'acme-orders', 'acme-stock'].map(team) });
  const scores: ApiScore[] = [
    { api: 'acme-loyalty', agents: { percent: 51, status: 'machine-readable' }, humans: { percent: 90, status: 'ready', keptUntil: '2027-01-26T12:00:00Z' } },
    { api: 'acme-orders', agents: { percent: 93, status: 'agent-native' }, humans: { percent: 84, status: 'ready' }, contribution: { earned: 0, possible: 45 } }
  ];
  const names = (hook: ReturnType<typeof setup>) => hook.result.current.rows?.map(row => row.name);

  it('writes both statuses of each API that has points, and what Foundry adds once counted, and none for the others', async () => {
    const hook = setup({ catalogue: async () => scored, contractScores: async () => scores });
    await waitFor(() => expect(hook.result.current.rows?.[2]?.scores).toEqual([
      { audience: 'agents', name: 'Agents', status: 'Agent-native · 93 %' }, { audience: 'humans', name: 'Humains', status: 'Prête · 84 %' }]));
    expect(hook.result.current.rows?.[0]?.scores).toEqual([]);
    expect(hook.result.current.rows?.[1]?.scores[1]?.status).toBe('Prête, à confirmer · 90 %');
    expect(hook.result.current.rows?.map(row => row.contribution)).toEqual([null, null, '+0 avec Foundry et Microcks', null]);
    hook.unmount();
  });

  it('puts the best points first for the audience chosen, the APIs without points last by name, and reads the catalogue once for both', async () => {
    const catalogueOf = vi.fn(async () => scored);
    const hook = setup({ catalogue: catalogueOf, contractScores: async () => scores });
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    await waitFor(() => expect(hook.result.current.sorts.slice(2)).toEqual([
      { value: 'agents', label: 'note pour les agents' }, { value: 'humans', label: 'note pour les humains' }]));
    act(() => hook.result.current.chooseSort('agents'));
    await waitFor(() => expect(names(hook)).toEqual(['acme-orders', 'acme-loyalty', 'acme-geo', 'acme-stock']));
    expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'all', protocol: null, state: null, sort: 'name' });
    const readings = catalogueOf.mock.calls.length;
    act(() => hook.result.current.chooseSort('humans'));
    expect(names(hook)).toEqual(['acme-loyalty', 'acme-orders', 'acme-geo', 'acme-stock']);
    expect(catalogueOf).toHaveBeenCalledTimes(readings);
    hook.unmount();
  });

  it('shows the catalogue without any status, nor an order by points, when their reading fails', async () => {
    const hook = setup({ catalogue: async () => scored, contractScores: () => Promise.reject(new Error('down')) });
    await waitFor(() => expect(names(hook)).toHaveLength(4));
    expect(hook.result.current.rows?.flatMap(row => row.scores)).toEqual([]);
    expect(hook.result.current.sorts.map(sort => sort.value)).toEqual(['verified', 'name']);
    expect(hook.onRefusal).not.toHaveBeenCalled();
    hook.unmount();
  });

  it.each([
    [{ ageMinutes: 7 * 24 * 60, stale: false }, 'vérifié il y a 7 j', false],
    [{ ageMinutes: 7 * 24 * 60 + 60, stale: true }, 'ancienne · vérifié il y a 7 j 1 h', true],
    [{ verifiedAt: null, ageMinutes: null, stale: false }, null, false]
  ])('writes the verification %j as « %s », marked stale only when Foundry finds it so', async (verified, text, stale) => {
    const hook = setup({ catalogue: async () => ({ ...catalogue, ...verified }) });
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    expect([hook.result.current.verification, hook.result.current.stale]).toEqual([text, stale]);
    hook.unmount();
  });

  it('reads the catalogue again under each scope, protocol and state chosen, the three adding up', async () => {
    const catalogueOf = vi.fn(async () => catalogue);
    const hook = setup({ catalogue: catalogueOf });
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    act(() => hook.result.current.chooseScope('common'));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'common', protocol: null, state: null, sort: 'verified' }));
    act(() => hook.result.current.chooseProtocol('GRAPHQL'));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'common', protocol: 'GRAPHQL', state: null, sort: 'verified' }));
    act(() => hook.result.current.chooseState('divergences'));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'common', protocol: 'GRAPHQL', state: 'divergences', sort: 'verified' }));
    expect(hook.result.current.state).toBe('divergences');
    act(() => hook.result.current.chooseProtocol(''));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'common', protocol: null, state: 'divergences', sort: 'verified' }));
    act(() => hook.result.current.chooseState(''));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'common', protocol: null, state: null, sort: 'verified' }));
    expect(hook.result.current.scopes.find(scope => scope.chosen)?.value).toBe('common');
    hook.unmount();
  });

  // EP-001-S15 (FR-101, FR-107, NFR-02): the state filter is Foundry's; the page hands it the state chosen and writes the
  // APIs it answers, each « sans contrat » with the dated review of its proposed contract, never a reason.
  it('reads the catalogue again under the state chosen, adding up with the other filters, and every state again for none', async () => {
    const catalogueOf = vi.fn(async () => catalogue);
    const hook = setup({ catalogue: catalogueOf });
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    act(() => hook.result.current.chooseState('proposed'));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'all', protocol: null, state: 'proposed', sort: 'verified' }));
    expect(hook.result.current.state).toBe('proposed');
    act(() => hook.result.current.chooseProtocol('REST'));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'all', protocol: 'REST', state: 'proposed', sort: 'verified' }));
    act(() => hook.result.current.chooseState('without-contract'));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'all', protocol: 'REST', state: 'without-contract', sort: 'verified' }));
    act(() => hook.result.current.chooseState(''));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'all', protocol: 'REST', state: null, sort: 'verified' }));
    hook.unmount();
  });

  // The protocol and state chips of the mock-up: choosing the chip already chosen puts it down, every protocol or state again.
  it('marks the protocol and the state chosen, and puts each down when chosen again', async () => {
    const catalogueOf = vi.fn(async () => catalogue);
    const hook = setup({ catalogue: catalogueOf });
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    act(() => hook.result.current.chooseProtocol('EVENT'));
    act(() => hook.result.current.chooseState('divergences'));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'all', protocol: 'EVENT', state: 'divergences', sort: 'verified' }));
    expect(hook.result.current.protocols.filter(protocol => protocol.chosen).map(protocol => protocol.value)).toEqual(['EVENT']);
    expect(hook.result.current.states.filter(state => state.chosen).map(state => state.value)).toEqual(['divergences']);
    act(() => hook.result.current.chooseProtocol('EVENT'));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'all', protocol: null, state: 'divergences', sort: 'verified' }));
    act(() => hook.result.current.chooseState('divergences'));
    await waitFor(() => expect(catalogueOf).toHaveBeenLastCalledWith({ scope: 'all', protocol: null, state: null, sort: 'verified' }));
    expect([hook.result.current.protocol, hook.result.current.state]).toEqual(['', '']);
    expect(hook.result.current.protocols.some(protocol => protocol.chosen) || hook.result.current.states.some(state => state.chosen)).toBe(false);
    hook.unmount();
  });

  it('says that no API matches the state chosen, not that the catalogue is empty', async () => {
    const hook = setup({ catalogue: async filter => (filter.state ? none({ ageMinutes: 8 }) : catalogue) });
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    act(() => hook.result.current.chooseState('proposed'));
    await waitFor(() => expect(hook.result.current.empty).toBe('Aucune API ne correspond à ces filtres.'));
    hook.unmount();
  });

  it('writes each API without contract « sans contrat » with the dated review of its proposed contract, and opens it', async () => {
    const withoutContract = { protocol: 'REST', importedAt: null, audit: { errors: null, warnings: null, auditedAt: null, failedAt: null } };
    const hook = setup({ catalogue: async () => ({ ...catalogue, apis: [
      { ...withoutContract, name: 'loyalty-points', version: '0.1.0', owner: { kind: 'team' as const, teams: ['loyalty-team'] },
        proposedContract: { state: 'inReview' as const, at: local(2026, 12, 4, 9, 30) } },
      { ...withoutContract, name: 'stock-sync', version: '0.1.0', owner: { kind: 'team' as const, teams: ['logistics-team'] },
        proposedContract: { state: 'accepted' as const, at: local(2026, 12, 5, 11, 0) } },
      { ...withoutContract, name: 'label-printer', version: '0.1.0', owner: { kind: 'team' as const, teams: ['labelling-team'] },
        proposedContract: { state: 'rejected' as const, at: local(2026, 12, 6, 16, 45) } }] }) });
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    expect(hook.result.current.rows?.map(row => [row.name, row.owner, row.version, row.imported, row.proposal])).toEqual([
      ['loyalty-points', 'loyalty-team', 'v0.1.0', 'sans contrat', 'contrat proposé : en revue depuis le 2026-12-04'],
      ['stock-sync', 'logistics-team', 'v0.1.0', 'sans contrat', 'contrat proposé : accepté le 2026-12-05'],
      ['label-printer', 'labelling-team', 'v0.1.0', 'sans contrat', 'contrat proposé : rejeté le 2026-12-06']]);
    hook.result.current.openProposed('loyalty-points');
    expect(hook.onProposed).toHaveBeenCalledWith('loyalty-points');
    expect(hook.onChanges).not.toHaveBeenCalled();
    hook.unmount();
  });

  it('says that no API matches the filters chosen, not that the catalogue is empty', async () => {
    const hook = setup({ catalogue: async filter => (filter.scope === 'mine' ? none({ ageMinutes: 8 }) : catalogue) });
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    act(() => hook.result.current.chooseScope('mine'));
    await waitFor(() => expect(hook.result.current.empty).toBe('Aucune API ne correspond à ces filtres.'));
    expect(hook.result.current.rows).toEqual([]);
    hook.unmount();
  });

  it('drops the answer of filters no longer chosen and keeps the protocols offered while it reads', async () => {
    const all = deferred<Catalogue>();
    const mine = deferred<Catalogue>();
    const hook = setup({ catalogue: async () => catalogue });
    await waitFor(() => expect(hook.result.current.protocols).toEqual(offered));
    hook.rerender({ api: fakeFoundryApi({ catalogue: filter => (filter.scope === 'mine' ? mine.promise : all.promise) }) });
    act(() => hook.result.current.chooseScope('mine'));
    expect(hook.result.current.protocols).toEqual(offered);
    mine.resolve(none());
    await waitFor(() => expect(hook.result.current.rows).toEqual([]));
    await act(async () => {
      all.resolve(catalogue);
    });
    expect(hook.result.current.rows).toEqual([]);
    hook.unmount();
  });

  it('announces each recent change Foundry kept, whatever the filters, and opens the « Changements » page of its API', async () => {
    const recentChanges = [{ api: 'acme-payments', currentVersion: '2.4.1', proposedVersion: '3.0.0', breaking: 1, comparedAt: local(2026, 12, 9, 9, 50) }];
    const hook = setup({ catalogue: async () => ({ ...catalogue, apis: [], recentChanges }) });
    await waitFor(() => expect(hook.result.current.recentChanges).not.toBeNull());
    expect(hook.result.current.recentChanges?.map(line => line.text)).toEqual(['acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09']);
    expect(hook.result.current.recentEmpty).toBeNull();
    hook.result.current.openChanges('acme-payments');
    expect(hook.onChanges).toHaveBeenCalledWith('acme-payments');
    hook.result.current.openOperations('ledger-export');
    expect(hook.onOperations).toHaveBeenCalledWith('ledger-export');
    hook.unmount();
  });

  // EP-001-S21: what each version changes, with the words of the « Changements » page, and the divergences no team accepted.
  it('says what each version proposed changes and lists the divergences no team accepted, the panel then not empty', async () => {
    const recentChanges = [{ api: 'acme-orders', currentVersion: '2.4.1', proposedVersion: '3.0.0', breaking: 1, comparedAt: local(2026, 12, 9, 9, 50),
      headline: { part: 'response', location: ['body', 'status'], kind: 'enum-value', value: 'PENDING', sign: 'removed', verdict: 'breaking' }, otherChanges: 0 }];
    const recentDivergences = [{ api: 'acme-geo', operation: 'GET /zones', rule: 'value-outside-enum', part: '200', field: 'status', seenAt: local(2026, 12, 8, 10, 0) }];
    const hook = setup({ catalogue: async () => ({ ...catalogue, recentChanges, recentDivergences }) });
    await waitFor(() => expect(hook.result.current.recentChanges).not.toBeNull());
    expect(hook.result.current.recentChanges?.map(line => line.said)).toEqual(['PENDING retirée de l\'énumération status de la réponse']);
    expect(hook.result.current.recentDivergences?.map(line => line.text)).toEqual(['acme-geo · GET /zones · status : une valeur hors de son enum · 2026-12-08']);
    hook.unmount();
    const divergencesOnly = setup({ catalogue: async () => ({ ...catalogue, recentDivergences }) });
    await waitFor(() => expect(divergencesOnly.result.current.recentDivergences).toHaveLength(1));
    expect(divergencesOnly.result.current.recentEmpty).toBeNull();
    divergencesOnly.unmount();
  });

  it('says that no proposed version is being compared, and announces nothing before Foundry answers', async () => {
    const pending = setup({ catalogue: () => new Promise(() => {}) });
    expect([pending.result.current.recentChanges, pending.result.current.recentEmpty]).toEqual([null, null]);
    pending.unmount();
    const hook = setup();
    await waitFor(() => expect(hook.result.current.recentEmpty).toBe('Aucune version proposée en cours de comparaison pour l\'instant.'));
    expect(hook.result.current.recentChanges).toEqual([]);
    hook.unmount();
  });
});
