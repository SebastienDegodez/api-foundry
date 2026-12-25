import { act, cleanup, renderHook } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { PartnerMock, PartnerMocks } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { usePartnerMocksViewModel } from './usePartnerMocksViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = { 'ui.partners.mock.preparing': 'mock {0} en préparation', 'ui.partners.mock.imported': 'mock {0} importé', 'ui.partners.mocks.unread': 'Microcks ne répond pas' };
const preparing: PartnerMock = { company: 'lumen-bank', companyName: 'Lumen Bank', mock: 'acme-payments--lumen-bank', standing: 'preparing', at: '2026-12-09T14:00:00Z', served: null };
const imported: PartnerMock = { ...preparing, standing: 'imported', served: { version: '2.3.0', operations: 14, examples: 12 } };
const reading = (...mocks: PartnerMock[]): PartnerMocks => ({ api: 'acme-payments', microcksRead: true, mocks });
const settle = (milliseconds = 0) => act(() => vi.advanceTimersByTimeAsync(milliseconds));

describe('usePartnerMocksViewModel', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });
  afterEach(() => {
    cleanup();
    vi.useRealTimers();
  });

  it('reads the mocks again while one moves, and stops once every one is imported', async () => {
    const partnerMocks = vi.fn<() => Promise<PartnerMocks>>().mockResolvedValueOnce(reading(preparing)).mockResolvedValue(reading(imported));
    const api = fakeFoundryApi({ partnerMocks });
    const { result } = renderHook(() => usePartnerMocksViewModel({ api, name: 'acme-payments', labels, decided: '' }));
    expect(result.current.shown).toBe(false);
    await settle();
    expect(result.current.lines.map(line => line.text)).toEqual(['mock Lumen Bank en préparation']);
    await settle(30_000);
    expect(result.current.lines.map(line => line.text)).toEqual(['mock Lumen Bank importé']);
    await settle(120_000);
    expect(partnerMocks).toHaveBeenCalledTimes(2);
  });

  it('reads them again after a decision, and drops the answer of the reading before', async () => {
    let first: (read: PartnerMocks) => void = () => {};
    const partnerMocks = vi.fn<() => Promise<PartnerMocks>>().mockReturnValueOnce(new Promise(resolve => { first = resolve; })).mockResolvedValue(reading(imported));
    const api = fakeFoundryApi({ partnerMocks });
    const { result, rerender } = renderHook(({ decided }) => usePartnerMocksViewModel({ api, name: 'acme-payments', labels, decided }), { initialProps: { decided: '' } });
    rerender({ decided: 'opening' });
    await settle();
    first(reading());
    await settle();
    expect(result.current.lines).toHaveLength(1);
  });

  it('keeps the last lines when a reading fails, says when Microcks does not answer, and tries again', async () => {
    const partnerMocks = vi.fn<() => Promise<PartnerMocks>>().mockResolvedValueOnce({ ...reading(preparing), microcksRead: false }).mockRejectedValueOnce(new Error('down')).mockResolvedValue(reading(imported));
    const api = fakeFoundryApi({ partnerMocks });
    const { result } = renderHook(() => usePartnerMocksViewModel({ api, name: 'acme-payments', labels, decided: '' }));
    await settle();
    expect(result.current.unread).toBe('Microcks ne répond pas');
    await settle(30_000);
    expect(result.current.lines).toHaveLength(1);
    await settle(30_000);
    expect([result.current.unread, result.current.lines[0]?.imported]).toEqual([null, true]);
  });

  it('shows nothing of the API read before', async () => {
    const api = fakeFoundryApi({ partnerMocks: async () => reading(imported) });
    const { result, rerender } = renderHook(({ name }) => usePartnerMocksViewModel({ api, name, labels, decided: '' }), { initialProps: { name: 'acme-payments' } });
    await settle();
    rerender({ name: 'acme-orders' });
    expect(result.current.shown).toBe(false);
  });
});
