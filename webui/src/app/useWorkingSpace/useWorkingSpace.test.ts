import { act, renderHook, waitFor } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { MyTeamSpaces } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useWorkingSpace } from './useWorkingSpace';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const read = (answer: () => Promise<MyTeamSpaces>, wanted = true) => {
  const api = fakeFoundryApi({ myTeamSpaces: answer });
  return renderHook(() => useWorkingSpace(api, wanted));
};
const both = async () => ({ spaces: [{ name: 'checkout-team', changeable: true, changeableApis: [] }, { name: 'payments-team', changeable: false, changeableApis: ['acme-payments'] }] });

beforeEach(() => window.localStorage.clear());

describe('useWorkingSpace', () => {
  it('opens on the first space, then on the one chosen, read only where the person is a reader', async () => {
    const { result } = read(both);
    expect(result.current.reading).toBe(true);
    await waitFor(() => expect(result.current).toMatchObject({ reading: false, spaces: ['checkout-team', 'payments-team'], chosen: 'checkout-team', readOnly: false, givenApis: [] }));
    act(() => result.current.choose('payments-team'));
    expect(result.current).toMatchObject({ chosen: 'payments-team', readOnly: true, givenApis: ['acme-payments'] });
    expect(window.localStorage.getItem('foundry.team-space')).toBe('payments-team');
  });

  it('gives the name of a space, none for one without a name', async () => {
    const { result } = read(async () => ({ spaces: [{ name: 'checkout', displayName: null, changeable: true, changeableApis: [] }, { name: 'paiements', displayName: 'Équipe Paiements', changeable: true, changeableApis: [] }] }));
    await waitFor(() => expect(result.current.nameOf('paiements')).toBe('Équipe Paiements'));
    expect([result.current.nameOf('checkout'), result.current.nameOf('unknown')]).toEqual([null, undefined]);
  });

  it('says which spaces the person administers, none that Foundry does not say so of', async () => {
    const { result } = read(async () => ({ spaces: [{ name: 'checkout', changeable: true, administered: true, changeableApis: [] }, { name: 'paiements', changeable: true, administered: false, changeableApis: [] }, { name: 'livraison', changeable: true, changeableApis: [] }] }));
    await waitFor(() => expect(result.current.reading).toBe(false));
    expect(['checkout', 'paiements', 'livraison', 'unknown'].filter(result.current.administered)).toEqual(['checkout']);
  });

  it('forgets a space kept where the person has no role any more', async () => {
    window.localStorage.setItem('foundry.team-space', 'gone-team');
    const { result } = read(both);
    await waitFor(() => expect(result.current.chosen).toBe('checkout-team'));
  });

  it('lets the workspace open without a space when Foundry does not say which are theirs', async () => {
    const { result } = read(async () => { throw new Error('down'); });
    await waitFor(() => expect(result.current).toMatchObject({ reading: false, spaces: [], chosen: undefined, readOnly: false }));
  });

  it('keeps the space chosen last when Foundry does not say which are theirs', async () => {
    window.localStorage.setItem('foundry.team-space', 'payments-team');
    const { result } = read(async () => { throw new Error('down'); });
    await waitFor(() => expect(result.current).toMatchObject({ reading: false, spaces: [], chosen: 'payments-team', readOnly: false }));
  });

  it('#878: shows a role the person lowered themselves once asked again, and keeps it when Foundry then says nothing', async () => {
    const answers = [
      async () => ({ spaces: [{ name: 'payments-team', changeable: true, changeableApis: [] }] }),
      async () => ({ spaces: [{ name: 'payments-team', changeable: false, changeableApis: [] }] }),
      async () => { throw new Error('down'); }
    ];
    const asked = vi.fn(() => answers.shift()!());
    const { result } = read(asked);
    await waitFor(() => expect(result.current).toMatchObject({ reading: false, readOnly: false }));
    act(() => result.current.askAgain());
    await waitFor(() => expect(result.current).toMatchObject({ reading: false, chosen: 'payments-team', readOnly: true }));
    await act(async () => result.current.askAgain());
    expect(asked).toHaveBeenCalledTimes(3);
    expect(result.current).toMatchObject({ chosen: 'payments-team', readOnly: true });
  });

  it('#916: says whether the person administers the instance, which who has a space does not wait for', async () => {
    const teamSpaces = vi.fn(async () => ({ spaces: [], manageable: true, names: [], decisions: [] }));
    const of = (spaces: MyTeamSpaces['spaces'], known: () => ReturnType<typeof teamSpaces> = teamSpaces) => {
      const api = fakeFoundryApi({ myTeamSpaces: async () => ({ spaces }), teamSpaces: known });
      return renderHook(() => useWorkingSpace(api, true)).result;
    };
    const nobody = of([]);
    await waitFor(() => expect(nobody.current).toMatchObject({ reading: false, none: true, administers: true }));
    const unanswered = of([], vi.fn(async () => { throw new Error('down'); }));
    await waitFor(() => expect(unanswered.current).toMatchObject({ reading: false, none: true, administers: false }));
    let answer: () => void = () => undefined;
    const slow = vi.fn(() => new Promise<Awaited<ReturnType<typeof teamSpaces>>>(resolve => {
      answer = () => resolve({ spaces: [], manageable: true, names: [], decisions: [] });
    }));
    const member = of([{ name: 'paiements', changeable: true, changeableApis: [] }], slow);
    await waitFor(() => expect(member.current).toMatchObject({ reading: false, none: false, administers: false }));
    act(answer);
    await waitFor(() => expect(member.current.administers).toBe(true));
  });

  it('asks nothing until the page is a workspace', () => {
    const asked = vi.fn(both);
    expect(read(asked, false).result.current.reading).toBe(true);
    expect(asked).not.toHaveBeenCalled();
  });
});
