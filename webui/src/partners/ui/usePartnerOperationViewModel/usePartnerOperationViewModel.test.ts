import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PartnerOperation } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { usePartnerOperationViewModel, type PartnerOperationViewModelInput } from './usePartnerOperationViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.partnerPortal.version': 'version {0}', 'ui.partnerPortal.verified': 'vérifiée le {0}', 'ui.partnerPortal.backToApi': 'Retour à {0}',
  'ui.partnerPortal.back': 'Retour au portail partenaires'
};
const refunds: PartnerOperation = {
  api: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z', operation: 'refunds.create', key: 'POST /refunds',
  group: 'remboursements', description: null, fields: [], examples: []
};

function setup(partnerOperation: (name: string, operation: string) => Promise<PartnerOperation>) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ partnerOperation });
  const hook = renderHook((props: Partial<PartnerOperationViewModelInput>) =>
    usePartnerOperationViewModel({ api, name: 'acme-payments', operation: 'refunds.create', labels, onRefusal, ...props }), { initialProps: {} });
  return { ...hook, onRefusal };
}

describe('usePartnerOperationViewModel', () => {
  it('shows the operation of an API open to the company once Foundry answers, the way back to its API and its Markdown', async () => {
    const partnerOperation = vi.fn(async () => refunds);
    const hook = setup(partnerOperation);
    expect([hook.result.current.page, hook.result.current.notFound, hook.result.current.markdown]).toEqual([null, false, null]);
    expect(hook.result.current.back).toEqual({ href: '#partners', text: 'Retour au portail partenaires' });
    await waitFor(() => expect(hook.result.current.page?.name).toBe('refunds.create'));
    expect(partnerOperation).toHaveBeenCalledWith('acme-payments', 'refunds.create');
    expect(hook.result.current.page?.api.version).toBe('version 2.3.0');
    expect(hook.result.current.back).toEqual({ href: '#partners/acme-payments', text: 'Retour à acme-payments' });
    expect(hook.result.current.markdown).toBe('http://foundry/api/partner/apis/acme-payments/operations/refunds.create.md');
    expect(hook.result.current.notFound).toBe(false);
    hook.unmount();
  });

  it('says « Page introuvable » for an operation unknown or of an API not open, and hands any other refusal to the shell', async () => {
    const missing = setup(async () => { throw new FoundryRefusal('Page introuvable', 'PageNotFound'); });
    await waitFor(() => expect(missing.result.current.notFound).toBe(true));
    expect([missing.result.current.page, missing.result.current.markdown, missing.onRefusal.mock.calls.length]).toEqual([null, null, 0]);
    expect(missing.result.current.back).toEqual({ href: '#partners', text: 'Retour au portail partenaires' });
    missing.unmount();
    const refused = setup(async () => { throw new FoundryRefusal('Réservé', 'NotAPartner'); });
    await waitFor(() => expect(refused.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'NotAPartner' })));
    expect([refused.result.current.page, refused.result.current.notFound]).toEqual([null, false]);
    refused.unmount();
  });

  it('drops the answer about an operation once another is asked, and any answer after the end of the screen', async () => {
    let late: (answer: PartnerOperation) => void = () => {};
    let lost: () => void = () => {};
    let refuse: (error: unknown) => void = () => {};
    const hook = setup((_, operation) => {
      if (operation === 'refunds.create') {
        return new Promise<PartnerOperation>(resolve => { late = resolve; });
      }
      return operation === 'refunds.list'
        ? new Promise<PartnerOperation>((_resolve, reject) => { lost = () => reject(new FoundryRefusal('Page introuvable', 'PageNotFound')); })
        : new Promise<PartnerOperation>((_resolve, reject) => { refuse = reject; });
    });
    hook.rerender({ operation: 'refunds.list' });
    await act(async () => late(refunds));
    expect(hook.result.current.page).toBeNull();
    hook.rerender({ operation: 'refunds.cancel' });
    await act(async () => lost());
    expect(hook.result.current.notFound).toBe(false);
    hook.unmount();
    await act(async () => refuse(new FoundryRefusal('Réservé', 'NotAPartner')));
    expect(hook.onRefusal).not.toHaveBeenCalled();
  });

  it('keeps what it read of an operation only for that one, not for the same operation of another API', async () => {
    const hook = setup(async name => {
      if (name === 'acme-payments') {
        return refunds;
      }
      return new Promise<PartnerOperation>(() => {});
    });
    await waitFor(() => expect(hook.result.current.page).not.toBeNull());
    hook.rerender({ name: 'acme-billing' });
    expect([hook.result.current.page, hook.result.current.notFound]).toEqual([null, false]);
    hook.unmount();
  });
});
