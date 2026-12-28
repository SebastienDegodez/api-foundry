import { act, cleanup, renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiScore, type Catalogue } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useQualityViewModel } from './useQualityViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.catalogue.verified': 'vérifié il y a {0}', 'ui.catalogue.age.minutes': '{0} min', 'ui.catalogue.reliability.share': '{0} / {1}',
  'ui.catalogue.sort.name': 'nom', 'ui.catalogue.sort.agents': 'note pour les agents', 'ui.catalogue.sort.humans': 'note pour les humains',
  'ui.quality.empty': 'Aucune API à comparer'
};
const team = (name: string): Catalogue['apis'][number] => ({ name, version: '1.0.0', protocol: 'REST', owner: { kind: 'team', teams: ['a-team'] }, importedAt: null });
const catalogue: Catalogue = {
  apis: [team('acme-geo'), team('acme-orders')], verifiedAt: '2026-12-10T09:00:00Z', ageMinutes: 8, stale: false, protocols: ['REST'], recentChanges: [],
  reliability: { trafficConfronted: { count: 2, of: 4 }, replayedExamples: 15, owned: { count: 3, of: 7 } }
};
const scores: ApiScore[] = [{ api: 'acme-orders', agents: { percent: 60, status: 'machine-readable' }, humans: { percent: 72, status: 'basic' } }];

const setup = (overrides: Parameters<typeof fakeFoundryApi>[0] = {}) => {
  const onRefusal = vi.fn();
  const onQuality = vi.fn();
  const api = fakeFoundryApi({ catalogue: async () => catalogue, contractScores: async () => scores, ...overrides });
  return { onRefusal, onQuality, ...renderHook(() => useQualityViewModel({ api, labels, onRefusal, onQuality })) };
};

describe('useQualityViewModel', () => {
  afterEach(cleanup);

  it('reads the whole catalogue by name, dates it and counts it, and opens the quality of an API', async () => {
    const read = vi.fn(async () => catalogue);
    const { result, onQuality } = setup({ catalogue: read });
    expect([result.current.rows, result.current.verification, result.current.reliability]).toEqual([null, null, null]);
    await waitFor(() => expect(result.current.rows?.map(row => row.name)).toEqual(['acme-geo', 'acme-orders']));
    expect(read).toHaveBeenCalledWith({ scope: 'all', protocol: null, state: null, sort: 'name' });
    expect([result.current.verification, result.current.stale, result.current.verifiedAt]).toEqual(['vérifié il y a 8 min', false, '2026-12-10T09:00:00Z']);
    expect(result.current.reliability?.map(line => line.value)).toEqual(['2 / 4', '15', '3 / 7']);
    expect(result.current.empty).toBeNull();
    result.current.openQuality('acme-geo');
    expect(onQuality).toHaveBeenCalledWith('acme-geo');
  });

  it('puts the best points first for the audience chosen, without reading again', async () => {
    const read = vi.fn(async () => catalogue);
    const { result } = setup({ catalogue: read });
    await waitFor(() => expect(result.current.orders.map(order => order.label)).toEqual(['nom', 'note pour les agents', 'note pour les humains']));
    act(() => result.current.chooseOrder('agents'));
    expect(result.current.order).toBe('agents');
    expect(result.current.rows?.map(row => row.name)).toEqual(['acme-orders', 'acme-geo']);
    expect(read).toHaveBeenCalledTimes(1);
  });

  it('compares the APIs without their points, nor an order by them, when their reading fails', async () => {
    const { result, onRefusal } = setup({ contractScores: () => Promise.reject(new Error('down')) });
    await waitFor(() => expect(result.current.rows).toHaveLength(2));
    expect(result.current.rows?.map(row => row.agents)).toEqual([null, null]);
    expect(result.current.orders.map(order => order.value)).toEqual(['name']);
    expect(onRefusal).not.toHaveBeenCalled();
  });

  it('says that there is no API to compare', async () => {
    const { result } = setup({ catalogue: async () => ({ ...catalogue, apis: [] }) });
    await waitFor(() => expect(result.current.empty).toBe('Aucune API à comparer'));
  });

  it('hands a refusal to the shell, and drops it once the page is closed', async () => {
    const refusal = new FoundryRefusal('Not yours', 'NotYours', ['acme']);
    const { onRefusal } = setup({ catalogue: async () => { throw refusal; } });
    await waitFor(() => expect(onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'NotYours' })));
    let refuse: (error: Error) => void = () => {};
    const closed = setup({ catalogue: () => new Promise<Catalogue>((_, reject) => { refuse = reject; }) });
    closed.unmount();
    refuse(refusal);
    await new Promise(resolve => setTimeout(resolve, 0));
    expect(closed.onRefusal).not.toHaveBeenCalled();
  });
});
