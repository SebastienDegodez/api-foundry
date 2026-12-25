import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PartnerChanges } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { usePartnerChangesViewModel, type PartnerChangesViewModelInput } from './usePartnerChangesViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.partnerPortal.changes.none': 'Aucun changement cassant publié pour {0}.', 'ui.partnerPortal.backToApi': 'Retour à {0}',
  'ui.partnerPortal.back': 'Retour au portail partenaires', 'ui.changes.versions': '{0} → {1}'
};
const none: PartnerChanges = { api: 'acme-payments', versions: [] };
const proposed: PartnerChanges = { api: 'acme-payments', versions: [{ currentVersion: '2.3.0', proposedVersion: '3.0.0', proposed: false, servedUntil: null, changes: [] }] };

function setup(partnerChanges: (name: string) => Promise<PartnerChanges>) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ partnerChanges });
  const hook = renderHook((props: Partial<PartnerChangesViewModelInput>) =>
    usePartnerChangesViewModel({ api, name: 'acme-payments', labels, onRefusal, ...props }), { initialProps: {} });
  return { ...hook, onRefusal };
}

describe('usePartnerChangesViewModel', () => {
  it('shows the versions of an API open to the company once Foundry answers, with the way back to its page', async () => {
    const hook = setup(async () => proposed);
    expect(hook.result.current).toMatchObject({ name: null, versions: [], empty: null, notFound: false });
    await waitFor(() => expect(hook.result.current.name).toBe('acme-payments'));
    expect(hook.result.current).toMatchObject({
      versions: [{ title: 'v2.3.0 → v3.0.0' }], empty: null, notFound: false, back: { href: '#partners/acme-payments', text: 'Retour à acme-payments' }
    });
    hook.unmount();
  });

  it('says when no breaking change is published', async () => {
    const hook = setup(async () => none);
    await waitFor(() => expect(hook.result.current.empty).toBe('Aucun changement cassant publié pour acme-payments.'));
    hook.unmount();
  });

  it('says « Page introuvable » for an API not open, and hands any other refusal to the shell', async () => {
    const missing = setup(async () => { throw new FoundryRefusal('Page introuvable', 'PageNotFound'); });
    await waitFor(() => expect(missing.result.current.notFound).toBe(true));
    expect(missing.result.current).toMatchObject({ name: null, empty: null, back: { href: '#partners', text: 'Retour au portail partenaires' } });
    expect(missing.onRefusal).not.toHaveBeenCalled();
    missing.unmount();
    const refused = setup(async () => { throw new FoundryRefusal('Réservé', 'NotAPartner'); });
    await waitFor(() => expect(refused.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'NotAPartner' })));
    expect(refused.result.current.notFound).toBe(false);
    refused.unmount();
  });

  it('drops the answer about an API once another is asked, and any answer after the end of the screen', async () => {
    let late: (answer: PartnerChanges) => void = () => {};
    let refuse: (error: unknown) => void = () => {};
    const hook = setup(name => name === 'acme-payments'
      ? new Promise<PartnerChanges>(resolve => { late = resolve; })
      : new Promise<PartnerChanges>((_, reject) => { refuse = reject; }));
    hook.rerender({ name: 'acme-billing' });
    await act(async () => late(none));
    expect(hook.result.current.name).toBeNull();
    hook.unmount();
    await act(async () => refuse(new FoundryRefusal('Réservé', 'NotAPartner')));
    expect(hook.onRefusal).not.toHaveBeenCalled();
  });
});
