import { act, cleanup, renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type GraphQlOperations } from '../../../shared/kernel/foundry';
import { fakeFoundryApi, someGraphQlOperations } from '../../../testing/fakeFoundryApi';
import { useGraphQlOperationsViewModel } from './useGraphQlOperationsViewModel';

afterEach(cleanup);

const input = { name: 'films-graph', labels: {}, onRefusal: vi.fn(), onChoose: vi.fn() };

describe('useGraphQlOperationsViewModel', () => {
  it('shows the operations once Foundry answered, and opens the one chosen', async () => {
    const api = fakeFoundryApi({});
    const { result } = renderHook(() => useGraphQlOperationsViewModel({ ...input, api }));
    expect(result.current.operations).toBeNull();
    await waitFor(() => expect(result.current.operations?.groups).toHaveLength(2));
    result.current.choose('QUERY film');
    expect(input.onChoose).toHaveBeenCalledWith('QUERY film');
  });

  it('drops the answer about an API the person left', async () => {
    const answers: Record<string, (page: GraphQlOperations) => void> = {};
    const api = fakeFoundryApi({ graphQlOperations: name => new Promise(resolve => { answers[name] = resolve; }) });
    const { result, rerender } = renderHook(({ name }) => useGraphQlOperationsViewModel({ ...input, api, name }), { initialProps: { name: 'films-graph' } });
    rerender({ name: 'books-graph' });
    await act(async () => answers['films-graph']?.(someGraphQlOperations()));
    expect(result.current.operations).toBeNull();
  });

  it('reports a refusal', async () => {
    const onRefusal = vi.fn();
    const api = fakeFoundryApi({ graphQlOperations: async () => { throw new FoundryRefusal('404', 'ApiNotInCatalogue', ['films-graph']); } });
    renderHook(() => useGraphQlOperationsViewModel({ ...input, api, onRefusal }));
    await waitFor(() => expect(onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'ApiNotInCatalogue' })));
  });
});
