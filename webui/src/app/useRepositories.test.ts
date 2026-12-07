import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { FoundryRefusal, type TeamFolder } from '../shared/application/FoundryApi';
import { fakeFoundryApi } from '../testing/fakeFoundryApi';
import { useRepositories } from './useRepositories';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const folder = (...names: string[]): TeamFolder => ({
  dictionaries: [], confidenceThreshold: '0.80', confidenceThresholdValid: true,
  repositories: names.map(name => ({ forge: 'github', name }))
});

function deferred<T>() {
  let resolve!: (value: T) => void;
  const promise = new Promise<T>(done => { resolve = done; });
  return { promise, resolve };
}

describe('useRepositories', () => {
  it('knows nothing until a proposal is shown, then reads the repositories of the team space once', async () => {
    let reads = 0;
    const api = fakeFoundryApi({ teamFolder: async () => { reads++; return folder('acme/payments'); } });
    const hook = renderHook(({ wanted }) => useRepositories(api, wanted), { initialProps: { wanted: false } });
    expect(hook.result.current).toEqual({ repositories: null, refused: null });
    expect(reads).toBe(0);
    hook.rerender({ wanted: true });
    await waitFor(() => expect(hook.result.current.repositories).toEqual([{ forge: 'github', name: 'acme/payments' }]));
    hook.rerender({ wanted: true });
    expect(reads).toBe(1);
  });

  it('keeps the refusal, with no repository, when the team folder cannot be read', async () => {
    const api = fakeFoundryApi({ teamFolder: async () => { throw new FoundryRefusal('No folder', 'NoFolder', ['x']); } });
    const hook = renderHook(() => useRepositories(api, true));
    await waitFor(() => expect(hook.result.current.repositories).toEqual([]));
    expect(hook.result.current.refused).toEqual({ message: 'No folder', reason: 'NoFolder', parameters: ['x'] });
  });

  it('forgets them when no proposal is shown any more, and drops an answer that arrives after', async () => {
    const late = deferred<TeamFolder>();
    const api = fakeFoundryApi({ teamFolder: () => late.promise });
    const hook = renderHook(({ wanted }) => useRepositories(api, wanted), { initialProps: { wanted: true } });
    hook.rerender({ wanted: false });
    await act(async () => late.resolve(folder('late/repo')));
    expect(hook.result.current).toEqual({ repositories: null, refused: null });
  });

  it('asks again for another API', async () => {
    const first = fakeFoundryApi({ teamFolder: async () => folder('first/repo') });
    const second = fakeFoundryApi({ teamFolder: async () => folder('second/repo') });
    const hook = renderHook(({ api }) => useRepositories(api, true), { initialProps: { api: first } });
    await waitFor(() => expect(hook.result.current.repositories?.[0]?.name).toBe('first/repo'));
    hook.rerender({ api: second });
    await waitFor(() => expect(hook.result.current.repositories?.[0]?.name).toBe('second/repo'));
  });
});
