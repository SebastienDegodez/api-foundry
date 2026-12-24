import { act, renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { PartnerPortalAddress } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { usePartnerPortal } from './usePartnerPortal';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

async function follow(hash: string) {
  await act(async () => {
    window.history.replaceState(null, '', `/${hash}`);
    window.dispatchEvent(new HashChangeEvent('hashchange'));
  });
}

afterEach(() => window.history.replaceState(null, '', '/'));

describe('usePartnerPortal', () => {
  it('asks nothing away from the address of a portal, nor where it is not wanted', async () => {
    const partnerPortal = vi.fn(async () => ({ company: 'lumen-bank', name: 'Lumen Bank', signIn: null }));
    const api = fakeFoundryApi({ partnerPortal });
    const elsewhere = renderHook(() => usePartnerPortal(api, true));
    expect(elsewhere.result.current).toEqual({ kind: 'none' });
    await follow('#portal/lumen-bank');
    await waitFor(() => expect(elsewhere.result.current).toEqual({ kind: 'entered' }));
    elsewhere.unmount();
    partnerPortal.mockClear();
    const unwanted = renderHook(() => usePartnerPortal(api, false));
    expect(unwanted.result.current).toEqual({ kind: 'none' });
    expect(partnerPortal).not.toHaveBeenCalled();
    unwanted.unmount();
  });

  it('offers the sign-in of the company while no one is signed in', async () => {
    window.history.replaceState(null, '', '/#portal/lumen-bank');
    const partnerPortal = vi.fn(async () => ({ company: 'lumen-bank', name: 'Lumen Bank', signIn: '/bff/partners/lumen-bank/login' }));
    const api = fakeFoundryApi({ partnerPortal });
    const hook = renderHook(() => usePartnerPortal(api, true));
    expect(hook.result.current).toEqual({ kind: 'reading' });
    await waitFor(() => expect(hook.result.current).toEqual({ kind: 'signIn', portal: { company: 'lumen-bank', name: 'Lumen Bank', signIn: '/bff/partners/lumen-bank/login' } }));
    expect(partnerPortal).toHaveBeenCalledWith('lumen-bank');
    hook.unmount();
  });

  it('shows the present address of a portal in place of the former one that was opened, and stays there', async () => {
    window.history.replaceState(null, '', '/?login_error=access_denied#portal/lumen-bank');
    const portal = { company: 'lumen-bank', name: 'Lumen Bank', address: 'lumen-group' };
    const api = fakeFoundryApi({ partnerPortal: async () => ({ ...portal, signIn: '/bff/partners/lumen-bank/login' }) });
    const hook = renderHook(() => usePartnerPortal(api, true));
    await waitFor(() => expect(hook.result.current).toMatchObject({ kind: 'signIn', portal }));
    expect(`${window.location.search}${window.location.hash}`).toBe('?login_error=access_denied#portal/lumen-group');
    hook.unmount();
  });

  it('asks again for the address of another company, whose refusal replaces what was shown, a late answer dropped', async () => {
    window.history.replaceState(null, '', '/#portal/lumen-bank');
    const answers = new Map<string, (answer: PartnerPortalAddress) => void>();
    const api = fakeFoundryApi({
      partnerPortal: async company => company === 'entreprise-inexistante'
        ? fakeFoundryApi().partnerPortal(company)
        : new Promise(resolve => { answers.set(company, resolve); })
    });
    const hook = renderHook(() => usePartnerPortal(api, true));
    await follow('#portal/entreprise-inexistante');
    await waitFor(() => expect(hook.result.current).toMatchObject({ kind: 'refused', refusal: { reason: 'PageNotFound' } }));
    await act(async () => answers.get('lumen-bank')!({ company: 'lumen-bank', name: 'Lumen Bank', signIn: null }));
    expect(hook.result.current).toMatchObject({ kind: 'refused' });
    await follow('#partners');
    expect(hook.result.current).toEqual({ kind: 'none' });
    hook.unmount();
  });
});
