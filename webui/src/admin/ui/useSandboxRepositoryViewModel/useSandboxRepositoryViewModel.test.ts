import { act, cleanup, renderHook, waitFor } from '@testing-library/react';
import type { FormEvent } from 'react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type SandboxRepository } from '../../../shared/kernel/foundry';
import type { FoundryApi } from '../../../shared/infrastructure/FoundryApi';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useSandboxRepositoryViewModel } from './useSandboxRepositoryViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.admin.sandbox.declared': '{0} · déclaré par {1} le {2}', 'ui.admin.sandbox.workflow.toMerge': 'Workflow à fusionner', 'ui.admin.sandbox.declare': 'Déclarer',
  'ui.admin.sandbox.replace': 'Déclarer un autre', 'ui.admin.sandbox.done': '{0} est déclaré', 'ui.refusal.SandboxRightMissing': 'Droit manquant : {0}'
};
const declared: SandboxRepository = {
  repository: { forge: 'github', name: 'acme-org/sandbox', by: 'Thomas', at: '2026-12-09T12:00:00Z', workflow: 'toMerge', workflowPullRequest: 'https://github.com/acme-org/sandbox/pull/1', mocksPullRequests: [] },
  unreadable: false
};
const event = { preventDefault: () => {} } as FormEvent;
const opened = async (overrides: Partial<FoundryApi>) => {
  const api = fakeFoundryApi(overrides);
  const hook = renderHook(() => useSandboxRepositoryViewModel({ api, labels }));
  await waitFor(() => expect(hook.result.current).not.toBeNull());
  return hook;
};

afterEach(cleanup);

describe('useSandboxRepositoryViewModel', () => {
  it('shows nothing to a person Foundry refuses', async () => {
    const sandboxRepository = vi.fn(async () => Promise.reject(new FoundryRefusal('no', 'NotAnAdministrator')));
    const api = fakeFoundryApi({ sandboxRepository });
    const { result } = renderHook(() => useSandboxRepositoryViewModel({ api, labels }));
    await act(async () => {});
    expect([sandboxRepository.mock.calls.length, result.current]).toEqual([1, null]);
  });

  it('declares a repository once one is typed, then shows it and says it', async () => {
    const declareSandboxRepository = vi.fn(async () => declared);
    const { result } = await opened({ declareSandboxRepository });
    expect([result.current?.declared, result.current?.action, result.current?.declarable]).toEqual([null, 'Déclarer', false]);
    act(() => result.current?.typeRepository(' acme-org/sandbox '));
    expect(result.current?.declarable).toBe(true);
    await act(async () => result.current?.declare(event));
    expect(declareSandboxRepository).toHaveBeenCalledWith('acme-org/sandbox');
    expect(result.current).toMatchObject({
      repository: '', action: 'Déclarer un autre', done: 'acme-org/sandbox est déclaré',
      declared: { text: 'acme-org/sandbox · déclaré par Thomas le 2026-12-09', workflow: 'Workflow à fusionner', inPlace: false }
    });
  });

  it('says that the last declaration can no longer be read, and declares one again', async () => {
    const { result } = await opened({ sandboxRepository: async () => ({ repository: null, unreadable: true }), declareSandboxRepository: async () => declared });
    expect(result.current).toMatchObject({ none: 'ui.admin.sandbox.unreadable', declared: null, action: 'Déclarer' });
    act(() => result.current?.typeRepository('acme-org/sandbox'));
    await act(async () => result.current?.declare(event));
    expect(result.current).toMatchObject({ declared: { text: 'acme-org/sandbox · déclaré par Thomas le 2026-12-09' }, none: 'ui.admin.sandbox.none' });
  });

  it('writes what was refused under the field, which stays filled', async () => {
    const { result } = await opened({ declareSandboxRepository: async () => Promise.reject(new FoundryRefusal('no', 'SandboxRightMissing', ['workflows: write'])) });
    act(() => result.current?.typeRepository('acme-org/sandbox'));
    await act(async () => result.current?.declare(event));
    expect(result.current).toMatchObject({ refusal: 'Droit manquant : workflows: write', repository: 'acme-org/sandbox', declarable: true, declared: null, done: '' });
  });
});
