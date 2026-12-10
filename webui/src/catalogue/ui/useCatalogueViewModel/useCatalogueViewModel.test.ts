import { renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type Catalogue } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useCatalogueViewModel, type CatalogueViewModelInput } from './useCatalogueViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.catalogue.owner.common': 'API commune',
  'ui.catalogue.owner.unknown': 'propriétaire inconnu',
  'ui.catalogue.imported': 'importée le {0} à {1}',
  'ui.catalogue.importedUnknown': 'date d\'import inconnue',
  'ui.catalogue.empty': 'Aucune API au catalogue'
};

const local = (year: number, month: number, day: number, hours: number, minutes: number) =>
  new Date(year, month - 1, day, hours, minutes).toISOString();

const catalogue: Catalogue = { apis: [
  { name: 'acme-payments', version: '2.3.0', protocol: 'REST', owner: { kind: 'team', teams: ['payments-team'] }, importedAt: local(2026, 12, 9, 10, 12) },
  { name: 'geo-referential', version: '1.3.0', protocol: 'REST', owner: { kind: 'common', teams: [] }, importedAt: local(2026, 12, 9, 9, 40) },
  { name: 'legacy-invoices', version: '1.0.0', protocol: 'REST', owner: { kind: 'unknown', teams: [] }, importedAt: local(2026, 12, 1, 8, 0) }
] };

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ catalogue: async () => catalogue, ...overrides });
  const hook = renderHook((props: Partial<CatalogueViewModelInput>) => useCatalogueViewModel({ api, labels, onRefusal, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal };
}

describe('useCatalogueViewModel', () => {
  it('shows no API until Foundry answers', () => {
    const hook = setup({ catalogue: () => new Promise(() => {}) });
    expect(hook.result.current.rows).toBeNull();
    expect(hook.result.current.empty).toBeNull();
    hook.unmount();
  });

  it('writes each API with its owner, its version and its import date, « API commune » never for an unknown owner', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.rows).not.toBeNull());
    expect(hook.result.current.rows?.map(row => [row.name, row.owner, row.version, row.imported])).toEqual([
      ['acme-payments', 'payments-team', 'v2.3.0', 'importée le 2026-12-09 à 10:12'],
      ['geo-referential', 'API commune', 'v1.3.0', 'importée le 2026-12-09 à 09:40'],
      ['legacy-invoices', 'propriétaire inconnu', 'v1.0.0', 'importée le 2026-12-01 à 08:00']]);
    expect(hook.result.current.empty).toBeNull();
    hook.unmount();
  });

  it('says that the catalogue lists no API yet', async () => {
    const hook = setup({ catalogue: async () => ({ apis: [] }) });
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
    hook.rerender({ api: fakeFoundryApi({ catalogue: async () => ({ apis: [] }) }) });
    await waitFor(() => expect(hook.result.current.rows).toEqual([]));
    first.resolve(catalogue);
    await Promise.resolve();
    expect(hook.result.current.rows).toEqual([]);
    hook.unmount();
  });
});
