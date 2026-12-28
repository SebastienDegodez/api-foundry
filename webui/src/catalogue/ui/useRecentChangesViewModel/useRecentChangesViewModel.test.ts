import { cleanup, renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type Catalogue } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useRecentChangesViewModel } from './useRecentChangesViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.tab.changes': 'Changements',
  'ui.catalogue.recent.title': 'Changements récents',
  'ui.catalogue.recent.line': '{0} {1} → {2} · {3} cassant · {4}',
  'ui.catalogue.recent.empty': 'Aucune version proposée en cours de comparaison pour l\'instant.',
  'ui.catalogue.recent.breaking': 'cassant',
  'ui.catalogue.recent.compatible': 'compatible',
  'ui.catalogue.recent.divergence.line': '{0} · {1} · {2} · {3}',
  'ui.audit.rule.value-outside-enum': '{0} : une valeur hors de son enum',
  'ui.changes.change.enum-value.response.removed': '{1} retirée de l\'énumération {0} de la réponse'
};

const aCatalogue = (overrides: Partial<Catalogue> = {}): Catalogue => ({
  apis: [], verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'],
  recentChanges: [{ api: 'acme-payments', currentVersion: '2.4.1', proposedVersion: '3.0.0', breaking: 1, comparedAt: '2026-12-09T09:50:00Z' }],
  ...overrides
});

describe('useRecentChangesViewModel', () => {
  afterEach(() => cleanup());

  it('reads the whole catalogue and shows each comparison Foundry kept, each opening the « Changements » page of its API', async () => {
    const catalogue = vi.fn(async () => aCatalogue());
    const onChanges = vi.fn();
    const { result } = renderHook(() => useRecentChangesViewModel({ api: fakeFoundryApi({ catalogue }), labels, onRefusal: () => {}, onChanges }));
    expect(result.current.title).toBe('Changements');
    expect(result.current.panel).toBe('Changements récents');
    expect(result.current.lines).toBeNull();
    await waitFor(() => expect(result.current.lines).not.toBeNull());
    expect(catalogue).toHaveBeenCalledWith({ scope: 'all', protocol: null, state: null });
    expect(result.current.lines?.map(line => [line.text, line.verdict])).toEqual([['acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09', 'cassant']]);
    expect(result.current.empty).toBeNull();
    result.current.openChanges('acme-payments');
    expect(onChanges).toHaveBeenCalledWith('acme-payments');
  });

  it('says so when Foundry kept no comparison', async () => {
    const { result } = renderHook(() => useRecentChangesViewModel({ api: fakeFoundryApi({ catalogue: async () => aCatalogue({ recentChanges: [] }) }), labels,
      onRefusal: () => {}, onChanges: () => {} }));
    await waitFor(() => expect(result.current.empty).toBe('Aucune version proposée en cours de comparaison pour l\'instant.'));
    expect(result.current.lines).toEqual([]);
  });

  // EP-001-S21: what each version changes, with the words of the « Changements » page, and the divergences no team accepted.
  it('says what each version proposed changes and lists the divergences no team accepted, the page then not empty', async () => {
    const recentChanges = [{ api: 'acme-orders', currentVersion: '2.4.1', proposedVersion: '3.0.0', breaking: 1, comparedAt: '2026-12-09T09:50:00Z',
      headline: { part: 'response', location: ['body', 'status'], kind: 'enum-value', value: 'PENDING', sign: 'removed', verdict: 'breaking' }, otherChanges: 0 }];
    const recentDivergences = [{ api: 'acme-geo', operation: 'GET /zones', rule: 'value-outside-enum', part: '200', field: 'status', seenAt: '2026-12-08T10:00:00Z' }];
    const read = (changes: Partial<Catalogue>) => renderHook(() => useRecentChangesViewModel({
      api: fakeFoundryApi({ catalogue: async () => aCatalogue(changes) }), labels, onRefusal: () => {}, onChanges: () => {} })).result;
    const both = read({ recentChanges, recentDivergences });
    await waitFor(() => expect(both.current.lines?.map(line => line.said)).toEqual(['PENDING retirée de l\'énumération status de la réponse']));
    expect(both.current.divergences?.map(line => line.text)).toEqual(['acme-geo · GET /zones · status : une valeur hors de son enum · 2026-12-08']);
    const divergencesOnly = read({ recentChanges: [], recentDivergences });
    await waitFor(() => expect(divergencesOnly.current.divergences).toHaveLength(1));
    expect(divergencesOnly.current.empty).toBeNull();
  });

  it('hands a refusal to the shell', async () => {
    const onRefusal = vi.fn();
    const refusal = new FoundryRefusal('Not yours', 'NotYours', ['acme']);
    renderHook(() => useRecentChangesViewModel({ api: fakeFoundryApi({ catalogue: async () => { throw refusal; } }), labels, onRefusal, onChanges: () => {} }));
    await waitFor(() => expect(onRefusal).toHaveBeenCalled());
    expect(onRefusal.mock.calls[0]?.[0]).toMatchObject({ reason: 'NotYours' });
  });

  it('drops a refusal that arrives once the page is closed', async () => {
    let refuse: (error: Error) => void = () => {};
    const onRefusal = vi.fn();
    const { unmount } = renderHook(() => useRecentChangesViewModel({
      api: fakeFoundryApi({ catalogue: () => new Promise<Catalogue>((_, reject) => { refuse = reject; }) }), labels, onRefusal, onChanges: () => {}
    }));
    unmount();
    refuse(new FoundryRefusal('Not yours', 'NotYours', ['acme']));
    await new Promise(resolve => setTimeout(resolve, 0));
    expect(onRefusal).not.toHaveBeenCalled();
  });
});
