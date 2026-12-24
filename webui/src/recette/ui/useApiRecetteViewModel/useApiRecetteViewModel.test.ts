import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiRecette } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useApiRecetteViewModel, type ApiRecetteViewModelInput } from './useApiRecetteViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.manage.missing': 'Il vous manque « API : Gérer » dans {0}',
  'ui.recette.command': 'foundry call {0} … --target recette',
  'ui.recette.secret': 'secret : {0}',
  'ui.recette.lead': 'avec --target recette',
  'ui.recette.none': 'aucune recette',
  'ui.recette.lapsed': 'celle de {0} ne vaut plus',
  'ui.recette.saved': 'enregistrée',
  'ui.recette.withdrawn': 'retirée',
  'ui.recette.none.short': 'aucune',
  'ui.recette.decision': '{0} · {1} · {2} → {3}'
};
const address = 'https://recette.acme-payments.example/v2';
const declaration = { person: 'Inès', team: 'payments-team', at: '2026-12-20T09:00:00Z', from: null, to: address };
const none: ApiRecette = { address: null, team: 'payments-team', missingRightIn: null, lapsed: null, decisions: [] };
const declared: ApiRecette = { address, team: 'payments-team', missingRightIn: null, lapsed: null, decisions: [declaration] };

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ apiRecette: async () => none, ...overrides });
  const hook = renderHook((props: Partial<ApiRecetteViewModelInput>) =>
    useApiRecetteViewModel({ api, name: 'acme-payments', labels, onRefusal, ...props }), { initialProps: {} });
  return { ...hook, onRefusal };
}

describe('useApiRecetteViewModel', () => {
  it('stays hidden until Foundry answers, and when the reading fails, which it does not tell the shell', async () => {
    const waiting = setup({ apiRecette: () => new Promise(() => {}) });
    expect(waiting.result.current.shown).toBe(false);
    waiting.unmount();
    const failed = setup({ apiRecette: async () => { throw new FoundryRefusal('no example', 'MockUnavailable', []); } });
    await act(async () => {});
    expect(failed.result.current.shown).toBe(false);
    expect(failed.onRefusal).not.toHaveBeenCalled();
    failed.unmount();
  });

  it('gives another team the address, the command and the variable of the secret, and no form', async () => {
    const hook = setup({ apiRecette: async () => ({ ...declared, team: null }) });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect(hook.result.current).toMatchObject({
      address,
      command: [{ text: 'foundry call acme-payments … ' }, { text: '--target recette', kind: 'option' }],
      secret: [{ text: 'secret : ' }, { text: 'FOUNDRY_RECETTE_SECRET_ACME_PAYMENTS', kind: 'variable' }],
      lead: [{ text: 'avec ' }, { text: '--target recette', kind: 'option' }],
      journal: [{ at: declaration.at, line: `Inès · 2026-12-20 · aucune → ${address}` }], form: null, done: ''
    });
    hook.unmount();
  });

  it('says whose address lapsed when the API changed owner, and lets the new team declare one', async () => {
    const hook = setup({ apiRecette: async () => ({ ...none, team: 'billing-team', lapsed: 'payments-team', decisions: [declaration] }) });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect(hook.result.current).toMatchObject({ address: null, none: 'celle de payments-team ne vaut plus', form: { typed: '', canWithdraw: false } });
    hook.unmount();
    const never = setup();
    await waitFor(() => expect(never.result.current.shown).toBe(true));
    expect(never.result.current.none).toBe('aucune recette');
    never.unmount();
  });

  it('lets the owner team declare an address, then withdraw it', async () => {
    const declareRecette = vi.fn(async () => declared);
    const withdrawRecette = vi.fn(async () => none);
    const hook = setup({ declareRecette, withdrawRecette });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect(hook.result.current.form).toEqual({ typed: '', canSave: false, canWithdraw: false, busy: false, missingRight: null });
    act(() => hook.result.current.save());
    act(() => hook.result.current.withdraw());
    act(() => hook.result.current.type('  '));
    expect(hook.result.current.form?.canSave).toBe(false);
    act(() => hook.result.current.type(` ${address}`));
    expect(hook.result.current.form?.canSave).toBe(true);
    act(() => hook.result.current.save());
    expect(hook.result.current.form).toMatchObject({ busy: true, canSave: false });
    await waitFor(() => expect(hook.result.current.done).toBe('enregistrée'));
    expect(declareRecette).toHaveBeenCalledExactlyOnceWith('acme-payments', address);
    expect(hook.result.current).toMatchObject({ address, form: { typed: address, canSave: false, canWithdraw: true, busy: false } });

    act(() => hook.result.current.type('x'));
    expect(hook.result.current.done).toBe('');
    act(() => hook.result.current.withdraw());
    await waitFor(() => expect(hook.result.current.done).toBe('retirée'));
    expect(withdrawRecette).toHaveBeenCalledExactlyOnceWith('acme-payments');
    expect(hook.result.current).toMatchObject({ address: null, form: { typed: '', canWithdraw: false } });
    hook.unmount();
  });

  it('names the right missing to a member of the owner team who does not manage its APIs, and sends nothing', async () => {
    const declareRecette = vi.fn(async () => declared);
    const withdrawRecette = vi.fn(async () => none);
    const hook = setup({ apiRecette: async () => ({ ...declared, team: null, missingRightIn: 'payments-team' }), declareRecette, withdrawRecette });
    await waitFor(() => expect(hook.result.current.form).toEqual({
      typed: address, canSave: false, canWithdraw: false, busy: false, missingRight: 'Il vous manque « API : Gérer » dans payments-team'
    }));
    act(() => hook.result.current.type('https://autre.example'));
    expect(hook.result.current.form?.canSave).toBe(false);
    act(() => hook.result.current.save());
    act(() => hook.result.current.withdraw());
    expect(declareRecette).not.toHaveBeenCalled();
    expect(withdrawRecette).not.toHaveBeenCalled();
    hook.unmount();
  });

  it('hands a refusal to the shell and keeps what was typed', async () => {
    const hook = setup({ declareRecette: async () => { throw new FoundryRefusal('an https address', 'RecetteAddressRefused', []); } });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    act(() => hook.result.current.type('http://recette'));
    act(() => hook.result.current.save());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'an https address', reason: 'RecetteAddressRefused', parameters: [] }));
    expect(hook.result.current).toMatchObject({ address: null, done: '', form: { typed: 'http://recette', canSave: true, busy: false } });
    hook.unmount();
  });

  it('drops the answers of an API no longer open', async () => {
    let read: (recette: ApiRecette) => void = () => {};
    let refuse: (error: Error) => void = () => {};
    let save: (recette: ApiRecette) => void = () => {};
    const hook = setup({
      apiRecette: name => name === 'acme-payments' ? new Promise(resolve => { read = resolve; }) : Promise.resolve(none),
      declareRecette: () => new Promise(resolve => { save = resolve; }),
      withdrawRecette: () => new Promise((_, reject) => { refuse = reject; })
    });
    hook.rerender({ name: 'acme-ledger' });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    await act(async () => read(declared));
    expect(hook.result.current.address).toBeNull();
    act(() => hook.result.current.type(address));
    act(() => hook.result.current.save());
    hook.rerender({ name: 'acme-orders' });
    await act(async () => save(declared));
    await act(async () => refuse(new Error('late')));
    expect(hook.result.current).toMatchObject({ address: null, done: '', form: { busy: false } });
    hook.unmount();
  });
});
