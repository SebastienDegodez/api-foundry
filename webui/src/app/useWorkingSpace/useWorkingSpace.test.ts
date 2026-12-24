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

  it('asks nothing until the page is a workspace', () => {
    const asked = vi.fn(both);
    expect(read(asked, false).result.current.reading).toBe(true);
    expect(asked).not.toHaveBeenCalled();
  });
});
