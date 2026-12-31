import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ApiPage } from '../../../shared/kernel/foundry';
import { aGrpcMethod, anApiPage, fakeFoundryApi, someGraphQlOperations } from '../../../testing/fakeFoundryApi';
import { OperationPageScreen } from './OperationPageScreen';

afterEach(cleanup);

const SERVICE = 'acme.payments.v1.RefundService';
const operations = [{ operation: 'CreateRefund', key: 'CreateRefund', group: null }];

describe('OperationPageScreen', () => {
  it('lists the methods of a gRPC service, then shows the messages of the one chosen', async () => {
    const page: ApiPage = { ...anApiPage(), name: SERVICE, version: 'v1', protocol: 'GRPC', mockUrl: null, operations, operation: null };
    const api = fakeFoundryApi({
      apiPage: async () => page,
      operationPage: async () => ({ ...page, operation: { ...operations[0]!, fields: [], examples: { reviewed: [], automatic: [], allVerified: false } } }) as unknown as ApiPage,
      grpcMethod: async () => aGrpcMethod()
    });
    render(<OperationPageScreen api={api} name={SERVICE} labels={{}} onRefusal={vi.fn()} onBack={vi.fn()} />);
    expect(await screen.findByText('Rembourse les paiements')).toBeTruthy();
    expect(screen.getByText('ui.grpc.methods', { selector: ':not(h4)' })).toBeTruthy();
    fireEvent.click(screen.getAllByRole('button', { name: 'CreateRefund' })[0]!);
    expect(await screen.findByRole('region', { name: 'ui.grpc.sent' })).toBeTruthy();
    expect(screen.queryByText('Rembourse les paiements')).toBeNull();
    expect(screen.queryByText('ui.operations.noField')).toBeNull();
  });

  it('lists what the schema of a GraphQL API offers until an operation is chosen', async () => {
    const page: ApiPage = { ...anApiPage(), protocol: 'GRAPHQL', operations: [], operation: null };
    const graphQlOperations = vi.fn(async () => someGraphQlOperations());
    render(<OperationPageScreen api={fakeFoundryApi({ apiPage: async () => page, graphQlOperations })} name={page.name} labels={{}} onRefusal={vi.fn()} onBack={vi.fn()} />);
    await waitFor(() => expect(graphQlOperations).toHaveBeenCalledWith(page.name));
  });
});
