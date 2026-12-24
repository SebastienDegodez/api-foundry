import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ApiVisibility } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useApiVisibilityViewModel, type ApiVisibilityViewModelInput } from './useApiVisibilityViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.manage.missing': 'Il vous manque « API : Gérer » dans {0}',
  'ui.visibility.level': 'Visibilité : {0}',
  'ui.visibility.public': 'Publique',
  'ui.visibility.internal': 'Interne',
  'ui.visibility.private': 'Privée',
  'ui.visibility.help.public': 'Publique : tout le monde',
  'ui.visibility.help.internal': 'Interne : toute personne connectée',
  'ui.visibility.help.private': 'Privée : la seule équipe propriétaire',
  'ui.visibility.decision': '{0} · {1} · visibilité : {2} → {3}'
};

const owned: ApiVisibility = { visibility: 'internal', team: 'payments-team', missingRightIn: null, decisions: [] };

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ apiVisibility: async () => owned, ...overrides });
  const hook = renderHook((props: Partial<ApiVisibilityViewModelInput>) =>
    useApiVisibilityViewModel({ api, name: 'acme-payments', labels, onRefusal, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal };
}

describe('useApiVisibilityViewModel', () => {
  it('shows nothing until Foundry answers', () => {
    const waiting = setup({ apiVisibility: () => new Promise(() => {}) });
    expect(waiting.result.current.shown).toBe(false);
    waiting.unmount();
  });

  it('says « Interne » before any decision, and its help marks the level in force (AC-01)', async () => {
    const hook = setup({ apiVisibility: async () => ({ visibility: 'internal', team: null, missingRightIn: null, decisions: [] }) });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect(hook.result.current.levelText).toBe('Visibilité : Interne');
    expect(hook.result.current.helpOpen).toBe(false);
    act(() => hook.result.current.toggleHelp());
    expect(hook.result.current.helpOpen).toBe(true);
    expect(hook.result.current.help.filter(line => line.current).map(line => line.text)).toEqual(['Interne : toute personne connectée']);
    expect([hook.result.current.form, hook.result.current.journal]).toEqual([null, []]);
    act(() => { window.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' })); });
    expect(hook.result.current.helpOpen).toBe(false);
    hook.unmount();
  });

  it('lets the owner team choose another level, and shows the journal Foundry answers (AC-02)', async () => {
    const chooseVisibility = vi.fn(async (): Promise<ApiVisibility> => ({
      visibility: 'public', team: 'payments-team', missingRightIn: null,
      decisions: [{ person: 'Inès', team: 'payments-team', at: '2026-12-20T09:00:00Z', from: 'internal', to: 'public' }]
    }));
    const hook = setup({ chooseVisibility });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    expect(hook.result.current.form).toEqual({
      chosen: 'internal', busy: false, canSave: false, missingRight: null,
      options: [{ value: 'public', label: 'Publique' }, { value: 'internal', label: 'Interne' }, { value: 'private', label: 'Privée' }]
    });
    act(() => hook.result.current.choose('public'));
    expect(hook.result.current.form?.canSave).toBe(true);
    act(() => hook.result.current.save());
    await waitFor(() => expect(hook.result.current.levelText).toBe('Visibilité : Publique'));
    expect(chooseVisibility).toHaveBeenCalledWith('acme-payments', 'public');
    expect(hook.result.current.journal).toEqual(['Inès · 2026-12-20 · visibilité : interne → publique']);
    expect([hook.result.current.form?.chosen, hook.result.current.form?.canSave]).toEqual(['public', false]);
    hook.unmount();
  });

  it('names the right missing to a member of the owner team who does not manage its APIs, and sends nothing (#876, AC-02)', async () => {
    const chooseVisibility = vi.fn(async () => owned);
    const hook = setup({ apiVisibility: async () => ({ ...owned, team: null, missingRightIn: 'payments-team' }), chooseVisibility });
    await waitFor(() => expect(hook.result.current.form?.missingRight).toBe('Il vous manque « API : Gérer » dans payments-team'));
    act(() => hook.result.current.choose('private'));
    expect(hook.result.current.form?.canSave).toBe(false);
    act(() => hook.result.current.save());
    expect(chooseVisibility).not.toHaveBeenCalled();
    hook.unmount();
  });

  it('hands a refusal to the shell and goes back to the level in force (Q1)', async () => {
    const refusal = new FoundryRefusal('only an administrator', 'NotAnAdministrator', []);
    const hook = setup({ chooseVisibility: async () => { throw refusal; } });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    act(() => hook.result.current.choose('public'));
    act(() => hook.result.current.save());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'only an administrator', reason: 'NotAnAdministrator', parameters: [] }));
    expect([hook.result.current.level, hook.result.current.form?.chosen, hook.result.current.form?.busy]).toEqual(['internal', 'internal', false]);
    hook.unmount();
  });

  it('stays hidden when the reading fails, and tells the shell nothing', async () => {
    const hook = setup({ apiVisibility: async () => { throw new FoundryRefusal('no example', 'MockUnavailable', []); } });
    await act(async () => {});
    expect(hook.result.current.shown).toBe(false);
    expect(hook.onRefusal).not.toHaveBeenCalled();
    hook.unmount();
  });

  it('drops the answer of an API no longer open', async () => {
    let answer: (visibility: ApiVisibility) => void = () => {};
    const hook = setup({ apiVisibility: name => name === 'acme-payments' ? new Promise(resolve => { answer = resolve; }) : Promise.resolve(owned) });
    hook.rerender({ name: 'acme-ledger' });
    await waitFor(() => expect(hook.result.current.shown).toBe(true));
    act(() => answer({ visibility: 'private', team: null, missingRightIn: null, decisions: [] }));
    await act(async () => {});
    expect(hook.result.current.level).toBe('internal');
    hook.unmount();
  });
});
