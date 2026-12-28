import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type Catalogue } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useCatalogueViewModel, type CatalogueViewModelInput } from './useCatalogueViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.catalogue.owner.common': 'Sans propriétaire',
  'ui.catalogue.owner.unknown': 'propriétaire inconnu',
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
  'ui.catalogue.withoutContract': 'sans contrat',
  'ui.catalogue.state.without-contract': 'Sans contrat',
  'ui.catalogue.state.proposed': 'Contrat proposé',
  'ui.catalogue.state.divergences': 'Avec écarts',
  'ui.catalogue.counts': '{0} · {1}',
  'ui.catalogue.count.apis.many': '{0} API',
  'ui.catalogue.count.apis.one': '{0} API',
  'ui.catalogue.count.teams.many': '{0} équipes',
  'ui.catalogue.count.teams.one': '{0} équipe',
  'ui.catalogue.sort.verified': 'dernière vérification',
  'ui.catalogue.sort.name': 'nom'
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
  const onOpen = vi.fn();
  const api = fakeFoundryApi({ catalogue: async () => catalogue, ...overrides });
  const hook = renderHook((props: Partial<CatalogueViewModelInput>) =>
    useCatalogueViewModel({ api, labels, onRefusal, onOpen, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal, onOpen };
}

describe('useCatalogueViewModel', () => {
  it('shows no API until Foundry answers', () => {
    const hook = setup({ catalogue: () => new Promise(() => {}) });
    expect(hook.result.current.rows).toBeNull();
    expect(hook.result.current.empty).toBeNull();
    hook.unmount();
  });

  it('writes each API with its owner, and its version, « Sans propriétaire » never for an unknown owner', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    expect(hook.result.current.rows?.map(row => [row.name, row.owner, row.version])).toEqual([
      ['acme-payments', 'payments-team', 'v2.3.0'],
      ['geo-referential', 'Sans propriétaire', 'v1.3.0'],
      ['legacy-invoices', 'propriétaire inconnu', 'v1.0.0']]);
    expect(hook.result.current.empty).toBeNull();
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

  it('reads « Toutes » for every protocol first', async () => {
    const catalogueOf = vi.fn(async () => catalogue);
    const hook = setup({ catalogue: catalogueOf });
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    expect(catalogueOf).toHaveBeenCalledWith({ scope: 'all', protocol: null, state: null, sort: 'verified' });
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

  // EP-001-S19 (FR-101): Foundry counts the APIs listed and their teams.
  it('writes the APIs and teams Foundry counted in the header', async () => {
    const hook = setup({ catalogue: async () => ({ ...catalogue, counts: { apis: 24, teams: 6, scopes: { all: 24, mine: 12, common: 5 } } }) });
    await waitFor(() => expect(hook.result.current.counts).toBe('24 API · 6 équipes'));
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
    expect(hook.result.current.counts).toBe('1 API · 1 équipe');
    hook.unmount();
  });

  it('writes no count from a Foundry that does not count', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    expect(hook.result.current.counts).toBeNull();
    hook.unmount();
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

  it.each([
    [{ ageMinutes: 7 * 24 * 60, stale: false }, null],
    [{ ageMinutes: 7 * 24 * 60 + 60, stale: true }, 'ancienne · vérifié il y a 7 j 1 h'],
    [{ verifiedAt: null, ageMinutes: null, stale: false }, null]
  ])('warns of a catalogue verified as %j with « %s », only when Foundry finds it stale', async (verified, text) => {
    const hook = setup({ catalogue: async () => ({ ...catalogue, ...verified }) });
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    expect(hook.result.current.staleness).toBe(text);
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
    expect(hook.result.current.refined).toBe(0);
    act(() => hook.result.current.chooseProtocol('EVENT'));
    expect(hook.result.current.refined).toBe(1);
    act(() => hook.result.current.chooseState('divergences'));
    expect(hook.result.current.refined).toBe(2);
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

  it('opens the page of an API its card asks for', () => {
    const hook = setup();
    hook.result.current.open('proposed', 'loyalty-points');
    expect(hook.onOpen).toHaveBeenCalledWith('proposed', 'loyalty-points');
    hook.unmount();
  });
});
