import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PartnerApiPage } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { usePartnerApiViewModel, type PartnerApiViewModelInput } from './usePartnerApiViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = { 'ui.partnerPortal.version': 'version {0}', 'ui.partnerPortal.verified': 'vérifiée le {0}' };
const payments: PartnerApiPage = {
  name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z', description: 'Les paiements et remboursements.',
  operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements' }]
};

function setup(partnerApi: (name: string) => Promise<PartnerApiPage>) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ partnerApi });
  const hook = renderHook((props: Partial<PartnerApiViewModelInput>) =>
    usePartnerApiViewModel({ api, name: 'acme-payments', labels, onRefusal, ...props }), { initialProps: {} });
  return { ...hook, onRefusal };
}

describe('usePartnerApiViewModel', () => {
  it('shows the name, the version and the day of an API open to the company, once Foundry answers', async () => {
    const partnerApi = vi.fn(async () => payments);
    const hook = setup(partnerApi);
    expect([hook.result.current.line, hook.result.current.notFound, hook.result.current.back, hook.result.current.description, hook.result.current.operations])
      .toEqual([null, false, '#partners', null, []]);
    await waitFor(() => expect(hook.result.current.line).toEqual({ name: 'acme-payments', version: 'version 2.3.0', verified: 'vérifiée le 2026-12-10' }));
    expect(partnerApi).toHaveBeenCalledWith('acme-payments');
    expect(hook.result.current.notFound).toBe(false);
    expect(hook.result.current.changes).toBe('#partner-changes/acme-payments');
    expect(hook.result.current.description).toBe('Les paiements et remboursements.');
    expect(hook.result.current.operations).toEqual([
      { name: 'refunds.create', href: '#partners/acme-payments/refunds.create', key: 'POST /refunds', group: 'remboursements' }
    ]);
    hook.unmount();
  });

  it('says « Page introuvable » for an API not open as for one that exists nowhere, and hands any other refusal to the shell', async () => {
    const missing = setup(async () => { throw new FoundryRefusal('Page introuvable', 'PageNotFound'); });
    await waitFor(() => expect(missing.result.current.notFound).toBe(true));
    expect([missing.result.current.line, missing.result.current.operations, missing.onRefusal.mock.calls.length]).toEqual([null, [], 0]);
    missing.unmount();
    const refused = setup(async () => { throw new FoundryRefusal('Réservé', 'NotAPartner'); });
    await waitFor(() => expect(refused.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'NotAPartner' })));
    expect([refused.result.current.line, refused.result.current.notFound]).toEqual([null, false]);
    refused.unmount();
  });

  it('drops the answer about an API once another is asked, and any answer after the end of the screen', async () => {
    let late: (answer: PartnerApiPage) => void = () => {};
    let refuse: (error: unknown) => void = () => {};
    const hook = setup(name => name === 'acme-payments'
      ? new Promise<PartnerApiPage>(resolve => { late = resolve; })
      : new Promise<PartnerApiPage>((_, reject) => { refuse = reject; }));
    hook.rerender({ name: 'acme-billing' });
    await act(async () => late(payments));
    expect(hook.result.current.line).toBeNull();
    hook.unmount();
    await act(async () => refuse(new FoundryRefusal('Réservé', 'NotAPartner')));
    expect(hook.onRefusal).not.toHaveBeenCalled();
  });
});
