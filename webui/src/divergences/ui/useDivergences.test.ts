import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import type { FieldDivergenceList } from '../../shared/kernel/foundry';
import { aDivergenceFollowUps, aDivergenceList, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useDivergences } from './useDivergences';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, first = { wanted: true, round: 0 }) {
  const fieldDivergences = vi.fn(async (): Promise<FieldDivergenceList> => aDivergenceList());
  const api = fakeFoundryApi({ fieldDivergences, divergenceFollowUps: async () => aDivergenceFollowUps(), ...overrides });
  const hook = renderHook(({ api: used, wanted, round }) => useDivergences(used, wanted, round), { initialProps: { api, ...first } });
  return { ...hook, api, fieldDivergences };
}

describe('useDivergences', () => {
  it('reads the divergences with what follows each, when wanted, and again at each new round', async () => {
    const hook = setup({}, { wanted: false, round: 0 });
    expect(hook.fieldDivergences).not.toHaveBeenCalled();
    hook.rerender({ api: hook.api, wanted: true, round: 0 });
    await waitFor(() => expect(hook.result.current.list?.apis).toHaveLength(1));
    expect(hook.result.current).toMatchObject({ followUps: aDivergenceFollowUps(), failed: false });
    hook.rerender({ api: hook.api, wanted: true, round: 1 });
    await waitFor(() => expect(hook.fieldDivergences).toHaveBeenCalledTimes(2));
  });

  it('says that one could not be read, and leaves what was shown', async () => {
    const fieldDivergences = vi.fn<() => Promise<FieldDivergenceList>>().mockResolvedValueOnce(aDivergenceList()).mockRejectedValueOnce(new Error('No answer'));
    const hook = setup({ fieldDivergences });
    await waitFor(() => expect(hook.result.current.list).not.toBeNull());
    act(() => hook.result.current.reread());
    await waitFor(() => expect(hook.result.current.failed).toBe(true));
    expect(hook.result.current.list?.apis).toHaveLength(1);
  });

  it('writes the answer of a decision into the follow-up of its divergence alone', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.followUps).not.toBeNull());
    act(() => hook.result.current.answered({ ...aDivergenceFollowUps().followUps[0]!, treatment: 'ignore', alert: false }));
    expect(hook.result.current.followUps?.followUps.map(followUp => followUp.treatment)).toEqual(['ignore', 'report', 'report']);
    expect(hook.result.current.followUps?.alerts).toBe(0);
  });

  it('forgets the divergences of another API, and drops its late answer', async () => {
    let answer!: (list: FieldDivergenceList) => void;
    const hook = setup({ fieldDivergences: () => new Promise(resolve => { answer = resolve; }) });
    const other = fakeFoundryApi({ fieldDivergences: async () => aDivergenceList({ algorithm: 'other v1' }), divergenceFollowUps: async () => aDivergenceFollowUps() });
    hook.rerender({ api: other, wanted: true, round: 0 });
    expect(hook.result.current.list).toBeNull();
    await waitFor(() => expect(hook.result.current.list?.algorithm).toBe('other v1'));
    await act(async () => answer(aDivergenceList()));
    expect(hook.result.current.list?.algorithm).toBe('other v1');
  });
});
