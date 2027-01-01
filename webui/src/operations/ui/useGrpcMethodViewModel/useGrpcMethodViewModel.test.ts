import { act, cleanup, renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type GrpcMethodPage } from '../../../shared/kernel/foundry';
import { aGrpcDetail, aGrpcExample, aGrpcMethod, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useGrpcMethodViewModel } from './useGrpcMethodViewModel';

afterEach(cleanup);

const message = (name: string) => ({ name, description: null, deprecated: false, fields: [], leftOut: 0, reserved: [] });
const flow = (...names: string[]) => ({ type: names[0]!, kind: 'message' as const, streamed: false, messages: names.map(message), leftOut: 0 });
const enumeration = (name: string) => ({ name, description: null, deprecated: false, values: [] });
const page = aGrpcMethod({ detail: aGrpcDetail({ sent: flow('Request', 'Money'), received: flow('Reply', 'Money'), enumerations: [enumeration('Status'), enumeration('Reason')] }) });
const input = { name: 'acme.payments.v1.RefundService', method: 'CreateRefund', labels: {}, onRefusal: vi.fn() };

afterEach(() => vi.unstubAllGlobals());

describe('useGrpcMethodViewModel', () => {
  it('shows the first message on each side and the first list of values, then those chosen, each on its own', async () => {
    const api = fakeFoundryApi({ grpcMethod: async () => page });
    const { result } = renderHook(() => useGrpcMethodViewModel({ ...input, api }));
    const shown = () => [result.current.sent?.name, result.current.received?.name, result.current.enumeration?.name];
    expect([result.current.method, result.current.sent]).toEqual([null, null]);
    await waitFor(() => expect(shown()).toEqual(['Request', 'Reply', 'Status']));
    act(() => result.current.choose('received', 'Money'));
    act(() => result.current.choose('enumeration', 'Reason'));
    expect(shown()).toEqual(['Request', 'Money', 'Reason']);
    act(() => result.current.choose('sent', 'Money'));
    expect(shown()).toEqual(['Money', 'Money', 'Reason']);
  });

  it('drops the answer of a method the person left, and starts the other one on its first message', async () => {
    const answers: Record<string, (page: GrpcMethodPage) => void> = {};
    const api = fakeFoundryApi({ grpcMethod: (_, method) => new Promise(resolve => { answers[method] = resolve; }) });
    const { result, rerender } = renderHook(({ method }) => useGrpcMethodViewModel({ ...input, api, method }), { initialProps: { method: 'A' } });
    rerender({ method: 'B' });
    await act(async () => answers['A']?.(page));
    expect(result.current.method).toBeNull();
    await act(async () => answers['B']?.(page));
    act(() => result.current.choose('sent', 'Money'));
    rerender({ method: 'C' });
    expect(result.current.method).toBeNull();
    await act(async () => answers['C']?.(page));
    expect(result.current.sent?.name).toBe('Request');
  });

  it('says which text is copied, and nothing once the person left the method', async () => {
    let written: () => void = () => undefined;
    const copyText = vi.fn(() => new Promise<void>(resolve => { written = resolve; }));
    const api = fakeFoundryApi({});
    const { result, rerender } = renderHook(({ method }) => useGrpcMethodViewModel({ ...input, api, method, copyText }), { initialProps: { method: 'CreateRefund' } });
    await waitFor(() => expect(result.current.method).not.toBeNull());
    const [command] = result.current.method!.read!.call;
    act(() => result.current.copy(command!));
    expect([copyText.mock.lastCall, result.current.copied]).toEqual([[command!.text], null]);
    await act(async () => written());
    expect(result.current.copied).toBe('command');
    act(() => result.current.copy(command!));
    expect(result.current.copied).toBeNull();
    await act(async () => written());
    expect(result.current.copied).toBe('command');
    rerender({ method: 'Refunds' });
    expect(result.current.copied).toBeNull();
    await waitFor(() => expect(result.current.method).not.toBeNull());
    act(() => result.current.copy(command!));
    rerender({ method: 'WatchRefunds' });
    await act(async () => written());
    expect(result.current.copied).toBeNull();
  });

  it('shows the first example, then the one chosen, and says nothing of a copy that ends after the choice', async () => {
    let written: () => void = () => undefined;
    const copyText = () => new Promise<void>(resolve => { written = resolve; });
    const mock = { dispatch: 'same' as const, compared: [], examples: [aGrpcExample({ name: 'a' }), aGrpcExample({ name: 'b' })], leftOut: 0 };
    const api = fakeFoundryApi({ grpcMethod: async () => aGrpcMethod({ mock }) });
    const { result, rerender } = renderHook(({ method }) => useGrpcMethodViewModel({ ...input, api, method, copyText }), { initialProps: { method: 'A' } });
    await waitFor(() => expect(result.current.example?.name).toBe('a'));
    act(() => result.current.copy(result.current.example!.texts[0]!));
    act(() => result.current.chooseExample('1'));
    await act(async () => written());
    expect([result.current.example?.name, result.current.copied]).toEqual(['b', null]);
    rerender({ method: 'B' });
    await waitFor(() => expect(result.current.example?.name).toBe('a'));
  });

  it('says nothing of the refusal about a method the person left', async () => {
    const refusals: Record<string, (error: Error) => void> = {};
    const onRefusal = vi.fn();
    const api = fakeFoundryApi({ grpcMethod: (_, method) => new Promise((__, reject) => { refusals[method] = reject; }) });
    const { rerender } = renderHook(({ method }) => useGrpcMethodViewModel({ ...input, api, onRefusal, method }), { initialProps: { method: 'A' } });
    rerender({ method: 'B' });
    await act(async () => refusals['A']?.(new FoundryRefusal('404', 'OperationNotFound', ['A'])));
    expect(onRefusal).not.toHaveBeenCalled();
  });

  it('writes a text in the clipboard of the browser when no other place is given', async () => {
    const writeText = vi.fn(async () => undefined);
    vi.stubGlobal('navigator', { clipboard: { writeText } });
    const api = fakeFoundryApi({});
    const { result } = renderHook(() => useGrpcMethodViewModel({ ...input, api }));
    await waitFor(() => expect(result.current.method).not.toBeNull());
    await act(async () => result.current.copy(result.current.method!.read!.call[0]!));
    expect(writeText).toHaveBeenCalledWith(result.current.method!.read!.call[0]!.text);
  });

  it('reports a refusal of Foundry, and one of the clipboard', async () => {
    const onRefusal = vi.fn();
    const refused = fakeFoundryApi({ grpcMethod: async () => { throw new FoundryRefusal('404', 'OperationNotFound', ['x']); } });
    renderHook(() => useGrpcMethodViewModel({ ...input, api: refused, onRefusal }));
    await waitFor(() => expect(onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'OperationNotFound' })));
    const api = fakeFoundryApi({});
    const { result } = renderHook(() => useGrpcMethodViewModel({ ...input, api, onRefusal, copyText: async () => { throw new Error('denied'); } }));
    await waitFor(() => expect(result.current.method).not.toBeNull());
    await act(async () => result.current.copy(result.current.method!.read!.call[0]!));
    expect(onRefusal).toHaveBeenCalledTimes(2);
  });
});
