import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import type { AgentFinding } from '../../../shared/kernel/foundry';
import { useAgentFindings } from './useAgentFindings';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const lacking = (criterion: string): AgentFinding => ({ apiName: 'Payments', apiVersion: '1.0', criterion, count: 1, places: [] });
const reading = () => vi.fn<() => Promise<AgentFinding[]>>().mockResolvedValue([lacking('permitted-values')]);

function setup(agentFindings = reading(), wanted = true) {
  const first = { api: { agentFindings }, wanted };
  return { ...renderHook(({ api, wanted: now }: typeof first) => useAgentFindings(api, now), { initialProps: first }), agentFindings, ...first };
}

describe('useAgentFindings', () => {
  it('reads them only when wanted', async () => {
    const hook = setup(reading(), false);
    expect(hook.agentFindings).not.toHaveBeenCalled();
    hook.rerender({ api: hook.api, wanted: true });
    await waitFor(() => expect(hook.result.current).toMatchObject({ list: [lacking('permitted-values')], failed: false }));
    hook.unmount();
  });

  it('says that a reading failed, leaves what was shown, and forgets the failure at the next answer', async () => {
    const hook = setup(reading().mockResolvedValueOnce([lacking('dry-run')]).mockRejectedValueOnce(new Error('No answer')));
    await waitFor(() => expect(hook.result.current.list).toHaveLength(1));
    act(() => hook.result.current.reread());
    await waitFor(() => expect(hook.result.current).toMatchObject({ list: [lacking('dry-run')], failed: true }));
    act(() => hook.result.current.reread());
    await waitFor(() => expect(hook.result.current).toMatchObject({ list: [lacking('permitted-values')], failed: false }));
    hook.unmount();
  });

  it('forgets those of another API, and drops its late answer', async () => {
    let answer!: (list: AgentFinding[]) => void;
    const hook = setup(vi.fn(() => new Promise<AgentFinding[]>(resolve => { answer = resolve; })));
    hook.rerender({ api: { agentFindings: reading() }, wanted: true });
    expect(hook.result.current.list).toEqual([]);
    await waitFor(() => expect(hook.result.current.list).toEqual([lacking('permitted-values')]));
    await act(async () => answer([lacking('dry-run')]));
    expect(hook.result.current.list).toEqual([lacking('permitted-values')]);
    hook.unmount();
  });
});
