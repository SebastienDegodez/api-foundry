import { renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PartnerCatalogue } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { usePartnerCatalogue } from './usePartnerCatalogue';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const catalogue: PartnerCatalogue = { company: 'lumen-bank', name: 'Lumen Bank', apis: [] };

describe('usePartnerCatalogue', () => {
  it('reads, then tells a person of a partner company by the view of their company', async () => {
    const api = fakeFoundryApi({ partnerCatalogue: async () => catalogue });
    const hook = renderHook(() => usePartnerCatalogue(api, true));
    expect(hook.result.current).toEqual({ kind: 'reading' });
    await waitFor(() => expect(hook.result.current).toEqual({ kind: 'partner', catalogue }));
    hook.unmount();
  });

  it('counts as a person of the company anyone Foundry refuses, and any answer that is no view of a company', async () => {
    const refusing = fakeFoundryApi({ partnerCatalogue: async () => { throw new FoundryRefusal('Réservé', 'NotAPartner'); } });
    const refused = renderHook(() => usePartnerCatalogue(refusing, true));
    await waitFor(() => expect(refused.result.current).toEqual({ kind: 'internal' }));
    refused.unmount();
    for (const answer of [{ entries: [] }, null, { company: 'lumen-bank', name: 'Lumen Bank' }, { company: 1, name: 'x', apis: [] }, { company: 'x', name: 2, apis: [] }]) {
      const answering = fakeFoundryApi({ partnerCatalogue: async () => answer as unknown as PartnerCatalogue });
      const other = renderHook(() => usePartnerCatalogue(answering, true));
      await waitFor(() => expect(other.result.current).toEqual({ kind: 'internal' }));
      other.unmount();
    }
  });

  it('asks nothing when not wanted, and drops an answer once the gateway changed', async () => {
    const partnerCatalogue = vi.fn(async () => catalogue);
    const unwanted = fakeFoundryApi({ partnerCatalogue });
    const hook = renderHook(() => usePartnerCatalogue(unwanted, false));
    expect(hook.result.current).toEqual({ kind: 'internal' });
    expect(partnerCatalogue).not.toHaveBeenCalled();
    hook.unmount();
    let late: (answer: PartnerCatalogue) => void = () => {};
    const first = fakeFoundryApi({ partnerCatalogue: () => new Promise(resolve => { late = resolve; }) });
    const second = fakeFoundryApi({ partnerCatalogue: () => new Promise(() => {}) });
    const changing = renderHook(({ api }) => usePartnerCatalogue(api, true), { initialProps: { api: first } });
    changing.rerender({ api: second });
    late(catalogue);
    await new Promise(resolve => setTimeout(resolve, 0));
    expect(changing.result.current).toEqual({ kind: 'reading' });
    changing.unmount();
  });
});
