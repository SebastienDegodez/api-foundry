import { act, cleanup, renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type EventChannelPage } from '../../../shared/kernel/foundry';
import { anEventChannel, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useChannelViewModel } from './useChannelViewModel';

afterEach(cleanup);

const labels = {};
const payload = { readable: true, type: null, fields: [] };
const page = anEventChannel();
const paid: EventChannelPage = { ...page, channel: page.channel && { ...page.channel, messages: [{ name: 'OrderPaid', payload }, { name: 'OrderRefunded', payload }] } };

describe('useChannelViewModel', () => {
  it('shows the first message, then the one chosen', async () => {
    const api = fakeFoundryApi({ eventChannel: async () => paid });
    const { result } = renderHook(() => useChannelViewModel({ api, name: 'orders-events', operation: 'SUBSCRIBE orders/payments', labels, onRefusal: vi.fn() }));
    expect(result.current.channel).toBeNull();
    await waitFor(() => expect(result.current.message?.name).toBe('OrderPaid'));
    act(() => result.current.chooseMessage('1'));
    expect(result.current.message?.name).toBe('OrderRefunded');
  });

  it('drops the answer of an operation the person left, and starts the other one on its first message', async () => {
    const answers: Record<string, (page: EventChannelPage) => void> = {};
    const api = fakeFoundryApi({ eventChannel: (_, operation) => new Promise(resolve => { answers[operation] = resolve; }) });
    const { result, rerender } = renderHook(({ operation }) => useChannelViewModel({ api, name: 'orders-events', operation, labels, onRefusal: vi.fn() }), { initialProps: { operation: 'A' } });
    rerender({ operation: 'B' });
    await act(async () => answers['A']?.(paid));
    expect(result.current.channel).toBeNull();
    await act(async () => answers['B']?.(page));
    expect(result.current.message?.name).toBe('OrderCreated');
  });

  it('gives a refusal to the shell, and shows nothing', async () => {
    const onRefusal = vi.fn();
    const api = fakeFoundryApi({ eventChannel: async () => { throw new FoundryRefusal('no operation', 'OperationNotFound', ['orders-events', 'X']); } });
    const { result } = renderHook(() => useChannelViewModel({ api, name: 'orders-events', operation: 'X', labels, onRefusal }));
    await waitFor(() => expect(onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'OperationNotFound' })));
    expect(result.current.message).toBeNull();
  });
});
