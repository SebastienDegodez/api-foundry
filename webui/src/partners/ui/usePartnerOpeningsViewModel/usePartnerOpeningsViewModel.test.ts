import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PartnerOpenings } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { usePartnerOpeningsViewModel, type PartnerOpeningsViewModelInput } from './usePartnerOpeningsViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.partners.state.open': 'ouverte', 'ui.partners.state.internal': 'non ouverte', 'ui.partners.open': 'Ouvrir à {0}', 'ui.partners.close': 'Refermer à {0}',
  'ui.partners.decision': '{0} · {1} · {2} · {3}', 'ui.partners.decision.opening': 'ouverture', 'ui.partners.decision.closing': 'fermeture'
};

const internal: PartnerOpenings = { api: 'acme-payments', changeable: true, companies: [{ company: 'lumen-bank', name: 'Lumen Bank', open: false }], decisions: [] };
const opened: PartnerOpenings = {
  ...internal,
  companies: [{ company: 'lumen-bank', name: 'Lumen Bank', open: true }],
  decisions: [{ by: 'Inès', at: 'now', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'opening' }]
};

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ partnerOpenings: async () => internal, ...overrides });
  const hook = renderHook((props: Partial<PartnerOpeningsViewModelInput>) =>
    usePartnerOpeningsViewModel({ api, name: 'acme-payments', labels, onRefusal, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal };
}

describe('usePartnerOpeningsViewModel', () => {
  it('shows nothing until Foundry answers, then each company, internal by default, and an empty journal', async () => {
    const waiting = setup({ partnerOpenings: () => new Promise(() => {}) });
    expect([waiting.result.current.shown, waiting.result.current.rows, waiting.result.current.changeable]).toEqual([false, [], false]);
    waiting.unmount();
    const partnerOpenings = vi.fn(async () => internal);
    const hook = setup({ partnerOpenings });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect(partnerOpenings).toHaveBeenCalledWith('acme-payments');
    expect(hook.result.current.rows).toEqual([{ company: 'lumen-bank', name: 'Lumen Bank', open: false, state: 'non ouverte', action: 'Ouvrir à Lumen Bank' }]);
    expect([hook.result.current.changeable, hook.result.current.journal, hook.result.current.busy]).toEqual([true, [], false]);
    hook.unmount();
  });

  it('opens the API to a company for its owner team, the tab answered as it now is with the decision traced', async () => {
    let release: (answer: PartnerOpenings) => void = () => {};
    const openToPartner = vi.fn(() => new Promise<PartnerOpenings>(resolve => { release = resolve; }));
    const hook = setup({ openToPartner });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    act(() => hook.result.current.decide('lumen-bank', true));
    expect(hook.result.current.busy).toBe(true);
    expect(hook.onRefusal).toHaveBeenCalledWith(null);
    act(() => hook.result.current.decide('lumen-bank', true));
    expect(openToPartner).toHaveBeenCalledTimes(1);
    await act(async () => release(opened));
    expect(openToPartner).toHaveBeenCalledWith('acme-payments', 'lumen-bank');
    expect([hook.result.current.busy, hook.result.current.rows[0]?.state, hook.result.current.journal.map(line => line.text)]).toEqual([false, 'ouverte', ['Inès · now · Lumen Bank · ouverture']]);
    hook.unmount();
  });

  it('closes it again', async () => {
    const closeToPartner = vi.fn(async () => internal);
    const hook = setup({ partnerOpenings: async () => opened, closeToPartner });
    await waitFor(() => expect(hook.result.current.rows[0]?.open).toBe(true));
    act(() => hook.result.current.decide('lumen-bank', false));
    await waitFor(() => expect(hook.result.current.rows[0]?.open).toBe(false));
    expect(closeToPartner).toHaveBeenCalledWith('acme-payments', 'lumen-bank');
    hook.unmount();
  });

  it('gives no move to a person outside the owner team', async () => {
    const openToPartner = vi.fn(async () => opened);
    const hook = setup({ partnerOpenings: async () => ({ ...internal, changeable: false }), openToPartner });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect(hook.result.current.changeable).toBe(false);
    act(() => hook.result.current.decide('lumen-bank', true));
    expect(openToPartner).not.toHaveBeenCalled();
    hook.unmount();
  });

  it('hands the refusal of a reading and of a move to the shell, the moves free again', async () => {
    const reading = setup({ partnerOpenings: async () => { throw new FoundryRefusal('Réservé', 'NotAnInternalUser'); } });
    await waitFor(() => expect(reading.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'NotAnInternalUser' })));
    reading.unmount();
    const hook = setup({ openToPartner: async () => { throw new FoundryRefusal('Réservé', 'PartnerOpeningReservedToOwnerTeam', ['acme-payments']); } });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    act(() => hook.result.current.decide('lumen-bank', true));
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'PartnerOpeningReservedToOwnerTeam' })));
    expect([hook.result.current.busy, hook.result.current.rows[0]?.open]).toEqual([false, false]);
    hook.unmount();
  });

  it('drops an answer that arrives after another API was opened, and the answer of a move after the end of the screen', async () => {
    let late: (answer: PartnerOpenings) => void = () => {};
    const partnerOpenings = vi.fn((name: string) => name === 'acme-payments'
      ? new Promise<PartnerOpenings>(resolve => { late = resolve; })
      : Promise.resolve({ ...internal, api: name, companies: [] }));
    const hook = setup({ partnerOpenings });
    hook.rerender({ name: 'acme-billing' });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    await act(async () => late(opened));
    expect(hook.result.current.rows).toEqual([]);
    hook.unmount();
    let answer: (answer: PartnerOpenings) => void = () => {};
    let refuse: (error: unknown) => void = () => {};
    const moved = setup({ openToPartner: () => new Promise<PartnerOpenings>(resolve => { answer = resolve; }), closeToPartner: () => new Promise<PartnerOpenings>((_, reject) => { refuse = reject; }) });
    await waitFor(() => expect(moved.result.current.shown).toBe(true));
    act(() => moved.result.current.decide('lumen-bank', true));
    moved.rerender({ name: 'acme-billing' });
    await act(async () => answer(opened));
    expect(moved.result.current.rows[0]?.open).not.toBe(true);
    moved.unmount();
    const refused = setup({ partnerOpenings: async () => opened, closeToPartner: () => new Promise<PartnerOpenings>((_, reject) => { refuse = reject; }) });
    await waitFor(() => expect(refused.result.current.shown).toBe(true));
    act(() => refused.result.current.decide('lumen-bank', false));
    refused.unmount();
    await act(async () => refuse(new FoundryRefusal('Réservé', 'PartnerOpeningReservedToOwnerTeam')));
    expect(refused.onRefusal).toHaveBeenCalledTimes(1);
  });
});
