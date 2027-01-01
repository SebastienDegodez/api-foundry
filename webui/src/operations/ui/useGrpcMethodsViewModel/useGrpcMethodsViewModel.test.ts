import { act, cleanup, renderHook, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type GrpcMethods } from '../../../shared/kernel/foundry';
import { fakeFoundryApi, someGrpcMethods } from '../../../testing/fakeFoundryApi';
import { useGrpcMethodsViewModel } from './useGrpcMethodsViewModel';

afterEach(cleanup);

const input = { name: 'acme.payments.v1.RefundService', labels: {}, onRefusal: vi.fn(), onChoose: vi.fn() };

describe('useGrpcMethodsViewModel', () => {
  it('shows the methods once Foundry answered, and opens the one chosen', async () => {
    const api = fakeFoundryApi({});
    const { result } = renderHook(() => useGrpcMethodsViewModel({ ...input, api }));
    expect(result.current.methods).toBeNull();
    await waitFor(() => expect(result.current.methods?.lines).toHaveLength(2));
    result.current.choose('CreateRefund');
    expect(input.onChoose).toHaveBeenCalledWith('CreateRefund');
  });

  it('drops the answer and the refusal about a service the person left, and forgets its methods', async () => {
    const answers: Record<string, { resolve: (page: GrpcMethods) => void; reject: (error: Error) => void }> = {};
    const onRefusal = vi.fn();
    const api = fakeFoundryApi({ grpcMethods: name => new Promise((resolve, reject) => { answers[name] = { resolve, reject }; }) });
    const { result, rerender } = renderHook(({ name }) => useGrpcMethodsViewModel({ ...input, api, onRefusal, name }), { initialProps: { name: 'left' } });
    rerender({ name: 'refused' });
    await act(async () => answers['left']?.resolve(someGrpcMethods()));
    expect(result.current.methods).toBeNull();
    rerender({ name: 'other' });
    await act(async () => answers['refused']?.reject(new FoundryRefusal('404', 'ApiNotInCatalogue', ['x'])));
    expect(onRefusal).not.toHaveBeenCalled();
    await act(async () => answers['other']?.resolve(someGrpcMethods()));
    expect(result.current.methods?.lines).toHaveLength(2);
    rerender({ name: 'next' });
    expect(result.current.methods).toBeNull();
  });

  it('reports a refusal', async () => {
    const onRefusal = vi.fn();
    const api = fakeFoundryApi({ grpcMethods: async () => { throw new FoundryRefusal('404', 'ApiNotInCatalogue', ['x']); } });
    renderHook(() => useGrpcMethodsViewModel({ ...input, api, onRefusal }));
    await waitFor(() => expect(onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'ApiNotInCatalogue' })));
  });
});
