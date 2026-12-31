import { act, cleanup, renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type GraphQlOperationPage } from '../../../shared/kernel/foundry';
import { aGraphQlExample, aGraphQlField, aGraphQlOperation, fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useGraphQlOperationViewModel } from './useGraphQlOperationViewModel';

afterEach(cleanup);

const labels = {};
const type = (name: string) => ({ name, description: null, fields: { shown: [aGraphQlField('id', 'ID!')], leftOut: 0 } });
const page = aGraphQlOperation();
const search: GraphQlOperationPage = {
  ...page, detail: page.detail && { ...page.detail, types: { choices: [type('Film'), type('Director')], leftOut: 0 }, inputs: { choices: [type('Filter'), type('Range')], leftOut: 0 } }
};
const input = { name: 'films-graph', operation: 'QUERY search', labels, onRefusal: vi.fn() };

afterEach(() => vi.unstubAllGlobals());

describe('useGraphQlOperationViewModel', () => {
  it('shows the first type, then the one chosen, and the input types apart', async () => {
    const api = fakeFoundryApi({ graphQlOperation: async () => search });
    const { result } = renderHook(() => useGraphQlOperationViewModel({ ...input, api }));
    expect([result.current.operation, result.current.type]).toEqual([null, null]);
    await waitFor(() => expect(result.current.type?.name).toBe('Film'));
    act(() => result.current.chooseType('Director'));
    act(() => result.current.chooseInput('Range'));
    expect([result.current.type?.name, result.current.input?.name]).toEqual(['Director', 'Range']);
  });

  it('drops the answer of an operation the person left, and starts the other one on its first type', async () => {
    const answers: Record<string, (page: GraphQlOperationPage) => void> = {};
    const api = fakeFoundryApi({ graphQlOperation: (_, operation) => new Promise(resolve => { answers[operation] = resolve; }) });
    const { result, rerender } = renderHook(({ operation }) => useGraphQlOperationViewModel({ ...input, api, operation }), { initialProps: { operation: 'QUERY search' } });
    rerender({ operation: 'QUERY film' });
    await act(async () => answers['QUERY search']?.(search));
    expect(result.current.operation).toBeNull();
    await act(async () => answers['QUERY film']?.(page));
    expect(result.current.type?.name).toBe('Film');
    act(() => result.current.chooseType('Film'));
    rerender({ operation: 'QUERY search' });
    expect(result.current.operation).toBeNull();
  });

  it('says which text is copied, and nothing once the person left the operation', async () => {
    let written: () => void = () => undefined;
    const copyText = vi.fn(() => new Promise<void>(resolve => { written = resolve; }));
    const api = fakeFoundryApi({});
    const { result, rerender } = renderHook(({ operation }) => useGraphQlOperationViewModel({ ...input, api, operation, copyText }), { initialProps: { operation: 'QUERY film' } });
    await waitFor(() => expect(result.current.operation).not.toBeNull());
    const [query] = result.current.operation!.call;
    act(() => result.current.copy(query!));
    expect([copyText.mock.lastCall, result.current.copied]).toEqual([[query!.text], null]);
    await act(async () => written());
    expect(result.current.copied).toBe('query');
    act(() => result.current.copy(query!));
    rerender({ operation: 'QUERY search' });
    await act(async () => written());
    expect(result.current.copied).toBeNull();
  });

  it('says nothing of a copy that ends once another example is chosen', async () => {
    let written: () => void = () => undefined;
    const copyText = () => new Promise<void>(resolve => { written = resolve; });
    const mock = { dispatch: 'first' as const, examples: [aGraphQlExample(), aGraphQlExample({ name: 'un autre' })], leftOut: 0 };
    const api = fakeFoundryApi({ graphQlOperation: async () => ({ ...page, mock }) });
    const { result } = renderHook(() => useGraphQlOperationViewModel({ ...input, api, copyText }));
    await waitFor(() => expect(result.current.example?.name).toBe('un film'));
    act(() => result.current.copy(result.current.example!.texts[0]!));
    act(() => result.current.chooseExample('1'));
    await act(async () => written());
    expect([result.current.example?.name, result.current.copied]).toEqual(['un autre', null]);
  });

  it('reports a refusal of Foundry, and one of the clipboard', async () => {
    const onRefusal = vi.fn();
    const refused = fakeFoundryApi({ graphQlOperation: async () => { throw new FoundryRefusal('404', 'OperationNotFound', ['films-graph']); } });
    renderHook(() => useGraphQlOperationViewModel({ ...input, api: refused, onRefusal }));
    await waitFor(() => expect(onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'OperationNotFound' })));
    const api = fakeFoundryApi({});
    const { result } = renderHook(() => useGraphQlOperationViewModel({ ...input, api, onRefusal, copyText: async () => { throw new Error('denied'); } }));
    await waitFor(() => expect(result.current.operation).not.toBeNull());
    await act(async () => result.current.copy(result.current.operation!.call[0]!));
    expect(onRefusal).toHaveBeenCalledTimes(2);
  });

  it('shows the first example, then the one chosen, whose copy starts afresh, and the first again on another operation', async () => {
    const mock = { dispatch: 'first' as const, examples: [aGraphQlExample(), aGraphQlExample({ name: 'un autre' })], leftOut: 0 };
    const api = fakeFoundryApi({ graphQlOperation: async () => ({ ...page, mock }) });
    const { result, rerender } = renderHook(({ operation }) => useGraphQlOperationViewModel({ ...input, api, operation, copyText: async () => undefined }), { initialProps: { operation: 'QUERY film' } });
    expect(result.current.example).toBeNull();
    await waitFor(() => expect(result.current.example?.name).toBe('un film'));
    await act(async () => result.current.copy(result.current.example!.texts[0]!));
    expect(result.current.copied).toBe('example-query');
    act(() => result.current.chooseExample('1'));
    expect([result.current.example?.name, result.current.copied]).toEqual(['un autre', null]);
    rerender({ operation: 'QUERY search' });
    await waitFor(() => expect(result.current.example?.name).toBe('un film'));
  });

  it('starts another operation on its first types with nothing copied, and keeps to itself a refusal of the one left', async () => {
    const onRefusal = vi.fn();
    let refuse: (error: Error) => void = () => undefined;
    const api = fakeFoundryApi({
      graphQlOperation: (_, operation) => operation === 'QUERY gone' ? new Promise((_, reject) => { refuse = reject; }) : Promise.resolve(search)
    });
    const { result, rerender } = renderHook(({ operation }) => useGraphQlOperationViewModel({ ...input, api, operation, onRefusal, copyText: async () => undefined }), { initialProps: { operation: 'QUERY search' } });
    await waitFor(() => expect(result.current.type?.name).toBe('Film'));
    act(() => result.current.chooseType('Director'));
    act(() => result.current.chooseInput('Range'));
    await act(async () => result.current.copy(result.current.operation!.call[0]!));
    rerender({ operation: 'QUERY gone' });
    expect(result.current.copied).toBeNull();
    rerender({ operation: 'QUERY film' });
    await waitFor(() => expect(result.current.operation).not.toBeNull());
    expect([result.current.type?.name, result.current.input?.name]).toEqual(['Film', 'Filter']);
    await act(async () => refuse(new FoundryRefusal('404', 'OperationNotFound', ['films-graph'])));
    expect(onRefusal).not.toHaveBeenCalled();
  });

  it('says nothing copied while the next copy is not written', async () => {
    const written: (() => void)[] = [];
    const copyText = () => new Promise<void>(resolve => { written.push(resolve); });
    const api = fakeFoundryApi({});
    const { result } = renderHook(() => useGraphQlOperationViewModel({ ...input, api, copyText }));
    await waitFor(() => expect(result.current.operation).not.toBeNull());
    act(() => result.current.copy(result.current.operation!.call[0]!));
    await act(async () => written[0]!());
    act(() => result.current.copy(result.current.operation!.call[1]!));
    expect(result.current.copied).toBeNull();
  });

  it('writes what is copied to the clipboard of the browser', async () => {
    const writeText = vi.fn(async () => undefined);
    vi.stubGlobal('navigator', { clipboard: { writeText } });
    const api = fakeFoundryApi({});
    const { result } = renderHook(() => useGraphQlOperationViewModel({ ...input, api }));
    await waitFor(() => expect(result.current.operation).not.toBeNull());
    const [query] = result.current.operation!.call;
    await act(async () => result.current.copy(query!));
    expect(writeText).toHaveBeenCalledWith(query!.text);
  });
});
