import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PartnerOperation } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { usePartnerOperationViewModel, type PartnerOperationViewModelInput } from './usePartnerOperationViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.partnerPortal.version': 'version {0}', 'ui.partnerPortal.verified': 'vérifiée le {0}', 'ui.partnerPortal.backToApi': 'Retour à {0}',
  'ui.partnerPortal.back': 'Retour au portail partenaires', 'ui.partnerPortal.markdown': 'Markdown pour un agent',
  'ui.partnerPortal.markdown.download': 'Télécharger {0}'
};
const refunds: PartnerOperation = {
  api: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z', operation: 'refunds.create', key: 'POST /refunds',
  group: 'remboursements', description: null, fields: [], examples: []
};

function setup(partnerOperation: (name: string, operation: string) => Promise<PartnerOperation>,
  partnerOperationContext: (name: string, operation: string) => Promise<string> = async () => '# refunds.create') {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ partnerOperation, partnerOperationContext });
  const hook = renderHook((props: Partial<PartnerOperationViewModelInput>) =>
    usePartnerOperationViewModel({ api, name: 'acme-payments', operation: 'refunds.create', labels, onRefusal, ...props }), { initialProps: {} });
  return { ...hook, onRefusal };
}

describe('usePartnerOperationViewModel', () => {
  it('shows the operation of an API open to the company once Foundry answers, and the way back to its API', async () => {
    const partnerOperation = vi.fn(async () => refunds);
    const hook = setup(partnerOperation);
    expect([hook.result.current.page, hook.result.current.notFound, hook.result.current.context]).toEqual([null, false, null]);
    expect(hook.result.current.back).toEqual({ href: '#partners', text: 'Retour au portail partenaires' });
    await waitFor(() => expect(hook.result.current.page?.name).toBe('refunds.create'));
    expect(partnerOperation).toHaveBeenCalledWith('acme-payments', 'refunds.create');
    expect(hook.result.current.page?.api.version).toBe('version 2.3.0');
    expect(hook.result.current.back).toEqual({ href: '#partners/acme-payments', text: 'Retour à acme-payments' });
    expect(hook.result.current.notFound).toBe(false);
    hook.unmount();
  });

  it('reads the Markdown of the operation for an agent with the session of the page, to read and to download', async () => {
    const partnerOperationContext = vi.fn(async () => '# refunds.create');
    const hook = setup(async () => refunds, partnerOperationContext);
    await waitFor(() => expect(hook.result.current.page).not.toBeNull());
    expect(hook.result.current.context).toBeNull();
    act(() => hook.result.current.readContext());
    await waitFor(() => expect(hook.result.current.context).not.toBeNull());
    expect(partnerOperationContext).toHaveBeenCalledWith('acme-payments', 'refunds.create');
    expect(hook.result.current.context).toEqual({
      title: 'Markdown pour un agent', text: '# refunds.create',
      file: { name: 'refunds.create.md', text: 'Télécharger refunds.create.md', href: 'data:text/markdown;charset=utf-8,%23%20refunds.create' }
    });
    hook.rerender({ operation: 'refunds.list' });
    expect(hook.result.current.context).toBeNull();
    hook.unmount();
  });

  it('drops the Markdown once the page changes language, until it is asked again in that one', async () => {
    const partnerOperationContext = vi.fn(async () => 'relu par l\'équipe propriétaire');
    const hook = setup(async () => refunds, partnerOperationContext);
    await waitFor(() => expect(hook.result.current.page).not.toBeNull());
    act(() => hook.result.current.readContext());
    await waitFor(() => expect(hook.result.current.context).not.toBeNull());
    partnerOperationContext.mockResolvedValue('reviewed by the owner team');
    hook.rerender({ labels: { ...labels, 'ui.partnerPortal.markdown': 'Markdown for an agent' } });
    expect(hook.result.current.context).toBeNull();
    act(() => hook.result.current.readContext());
    await waitFor(() => expect(hook.result.current.context?.text).toBe('reviewed by the owner team'));
    hook.unmount();
  });

  it('hands a refusal of the Markdown to the shell, and drops a Markdown that arrives once another operation is asked', async () => {
    const refused = setup(async () => refunds, async () => { throw new FoundryRefusal('Réservé', 'NotAPartner'); });
    await waitFor(() => expect(refused.result.current.page).not.toBeNull());
    act(() => refused.result.current.readContext());
    await waitFor(() => expect(refused.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'NotAPartner' })));
    expect(refused.result.current.context).toBeNull();
    refused.unmount();
    let late: (text: string) => void = () => {};
    const hook = setup(async () => refunds, () => new Promise<string>(resolve => { late = resolve; }));
    await waitFor(() => expect(hook.result.current.page).not.toBeNull());
    act(() => hook.result.current.readContext());
    hook.rerender({ operation: 'refunds.list' });
    await act(async () => late('# refunds.create'));
    expect(hook.result.current.context).toBeNull();
    hook.unmount();
  });

  it('says « Page introuvable » for an operation unknown or of an API not open, and hands any other refusal to the shell', async () => {
    const missing = setup(async () => { throw new FoundryRefusal('Page introuvable', 'PageNotFound'); });
    await waitFor(() => expect(missing.result.current.notFound).toBe(true));
    expect([missing.result.current.page, missing.result.current.context, missing.onRefusal.mock.calls.length]).toEqual([null, null, 0]);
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
