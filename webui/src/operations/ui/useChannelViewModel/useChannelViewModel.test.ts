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

afterEach(() => vi.unstubAllGlobals());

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

  const example = (name: string, message: number | null) => ({ name, message, headers: [], content: '{}', ofContract: true, reviewed: false, microcksUrl: `https://microcks.test/${name}` });
  const mocked: EventChannelPage = {
    ...paid, microcksUrl: 'https://microcks.test/operation',
    mock: { standing: 'noComponent', everySeconds: null, targets: [], destinationsLeftOut: 0, leftOut: 0, examples: [example('par carte', 0), example('article rendu', 1), example('géante', null)] }
  };

  it('shows the examples of the message chosen, then the one chosen, and leads to it in Microcks', async () => {
    const api = fakeFoundryApi({ eventChannel: async () => mocked });
    const { result } = renderHook(() => useChannelViewModel({ api, name: 'orders-events', operation: 'X', labels, onRefusal: vi.fn() }));
    await waitFor(() => expect(result.current.examples.map(one => one.name)).toEqual(['par carte', 'géante']));
    expect(result.current.microcksUrl).toBe('https://microcks.test/par carte');
    act(() => result.current.chooseExample('2'));
    expect(result.current.example?.name).toBe('géante');
    act(() => result.current.chooseExample('0'));
    act(() => result.current.chooseMessage('1'));
    expect(result.current.example?.name).toBe('article rendu');
    expect(result.current.microcksUrl).toBe('https://microcks.test/article rendu');
  });

  it('leads to the operation in Microcks without example', async () => {
    const api = fakeFoundryApi({ eventChannel: async () => ({ ...mocked, mock: null }) });
    const { result } = renderHook(() => useChannelViewModel({ api, name: 'orders-events', operation: 'X', labels, onRefusal: vi.fn() }));
    await waitFor(() => expect(result.current.microcksUrl).toBe('https://microcks.test/operation'));
    expect(result.current.example).toBeNull();
  });

  it('copies into the clipboard of the browser when the shell gives no other way', async () => {
    const writeText = vi.fn(async () => {});
    vi.stubGlobal('navigator', { clipboard: { writeText } });
    const api = fakeFoundryApi({ eventChannel: async () => mocked });
    const { result } = renderHook(() => useChannelViewModel({ api, name: 'orders-events', operation: 'X', labels, onRefusal: vi.fn() }));
    await act(async () => result.current.copy('kafka.test:9092'));
    expect(writeText).toHaveBeenCalledWith('kafka.test:9092');
  });

  it('says a value is copied once it is, and gives the refusal of the browser to the shell', async () => {
    const copyText = vi.fn(async (value: string) => { if (value === 'no') throw new Error('refused'); });
    const onRefusal = vi.fn();
    const api = fakeFoundryApi({ eventChannel: async () => mocked });
    const { result } = renderHook(() => useChannelViewModel({ api, name: 'orders-events', operation: 'X', labels, onRefusal, copyText }));
    await waitFor(() => expect(result.current.channel).not.toBeNull());
    await act(async () => result.current.copy('kafka.test:9092'));
    expect(copyText).toHaveBeenCalledWith('kafka.test:9092');
    expect(result.current.copied).toBe(true);
    await act(async () => result.current.copy('no'));
    expect(result.current.copied).toBe(false);
    expect(onRefusal).toHaveBeenCalledOnce();
  });

  it('says nothing of a copy that ends after the person left the operation', async () => {
    let end = () => {};
    const copyText = () => new Promise<void>(resolve => { end = resolve; });
    const api = fakeFoundryApi({ eventChannel: async () => mocked });
    const { result, rerender } = renderHook(({ operation }) => useChannelViewModel({ api, name: 'orders-events', operation, labels, onRefusal: vi.fn(), copyText }), { initialProps: { operation: 'A' } });
    await waitFor(() => expect(result.current.channel).not.toBeNull());
    act(() => result.current.copy('a'));
    rerender({ operation: 'B' });
    await act(async () => end());
    expect(result.current.copied).toBe(false);
  });

  it('gives a refusal to the shell, and shows nothing', async () => {
    const onRefusal = vi.fn();
    const api = fakeFoundryApi({ eventChannel: async () => { throw new FoundryRefusal('no operation', 'OperationNotFound', ['orders-events', 'X']); } });
    const { result } = renderHook(() => useChannelViewModel({ api, name: 'orders-events', operation: 'X', labels, onRefusal }));
    await waitFor(() => expect(onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'OperationNotFound' })));
    expect(result.current.message).toBeNull();
  });
});
