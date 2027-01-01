import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ApiPage } from '../../../shared/kernel/foundry';
import { aGraphQlOperation, aGrpcMethod, anApiPage, anEventChannel, fakeFoundryApi, someGraphQlOperations } from '../../../testing/fakeFoundryApi';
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

  it('lists the operations of a GraphQL API, then shows what the schema says of the one chosen', async () => {
    const graph = [{ operation: 'QUERY film', key: 'QUERY film', group: null }];
    const page: ApiPage = { ...anApiPage(), name: 'films-graph', version: '1.0.0', protocol: 'GRAPHQL', operations: graph, operation: null };
    const api = fakeFoundryApi({
      apiPage: async () => page,
      operationPage: async () => ({ ...page, operation: { ...graph[0]!, fields: [], examples: { reviewed: [], automatic: [], allVerified: false } } }) as unknown as ApiPage,
      graphQlOperations: async () => someGraphQlOperations(),
      graphQlOperation: async () => aGraphQlOperation()
    });
    render(<OperationPageScreen api={api} name="films-graph" labels={{}} onRefusal={vi.fn()} onBack={vi.fn()} />);
    expect(await screen.findByRole('region', { name: 'ui.graphql.queries' })).toBeTruthy();
    fireEvent.click(screen.getAllByRole('button', { name: 'film' })[0]!);
    expect(await screen.findByRole('region', { name: 'ui.graphql.received' })).toBeTruthy();
    expect(screen.queryByRole('region', { name: 'ui.graphql.queries' })).toBeNull();
  });

  it('shows the channel of the operation chosen of an events API', async () => {
    const name = 'SUBSCRIBE orders/created';
    const page: ApiPage = { ...anApiPage(), name: 'orders-events', protocol: 'EVENT', mockUrl: null, operations: [{ operation: name, key: name, group: null }], operation: null };
    const eventChannel = vi.fn(async () => anEventChannel());
    const api = fakeFoundryApi({
      apiPage: async () => page,
      operationPage: async () => ({ ...page, operation: { operation: name, key: name, group: null, fields: [], examples: { reviewed: [], automatic: [], allVerified: false } } }) as unknown as ApiPage,
      eventChannel
    });
    render(<OperationPageScreen api={api} name="orders-events" operation={name} labels={{}} onRefusal={vi.fn()} onBack={vi.fn()} />);
    expect(await screen.findByText('Une commande vient d’être créée.')).toBeTruthy();
    expect(eventChannel).toHaveBeenCalledWith('orders-events', name);
  });
});
