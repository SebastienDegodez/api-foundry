import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { ApiOperationsTab } from './ApiOperationsTab';

afterEach(cleanup);

describe('ApiOperationsTab', () => {
  it('lists the operations of the API by group and asks to choose one', () => {
    const vm = { label: (key: string, ...parameters: string[]) => `[${[key, ...parameters].join(' ')}]`, name: 'acme-payments', card: 'payments-team',
      groups: [{ name: 'remboursements', operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements', verb: 'POST', path: '/refunds' }] }],
      chosen: null, operation: null, notFound: null, cardFacts: [], mockUrl: null } as unknown as OperationPageViewModel;
    render(<ApiOperationsTab vm={vm} trialPanel={null} />);
    expect(screen.getByRole('navigation', { name: '[ui.operations.of acme-payments]' })).toBeTruthy();
    expect(screen.getByRole('button', { name: 'POST /refunds' })).toBeTruthy();
    expect(screen.getByText('[ui.operations.choose]')).toBeTruthy();
  });

  it('shows a dash for a fact of the card Foundry never reads of the API', () => {
    const vm = { label: (key: string) => `[${key}]`, name: 'orders-events', card: 'payments-team', events: true, groups: [], chosen: null, operation: null, notFound: null,
      cardFacts: [{ key: 'audit', term: 'Audit', detail: null, stale: false }], mockUrl: null } as unknown as OperationPageViewModel;
    render(<ApiOperationsTab vm={vm} trialPanel={null} />);
    expect(screen.getByRole('definition').textContent).toBe('–');
  });

  it('shows the channel of an operation of an Events API in place of the fields of a request, without mock nor context for an agent', () => {
    const vm = { label: (key: string) => `[${key}]`, name: 'orders-events', card: 'payments-team', events: true, groups: [{ name: 'Événements', operations: [] }],
      chosen: 'SUBSCRIBE orders/created', operation: { name: 'SUBSCRIBE orders/created', key: 'SUBSCRIBE orders/created', verb: 'SUB', path: 'orders/created', description: null, access: null },
      notFound: null, cardFacts: [], mockUrl: null } as unknown as OperationPageViewModel;
    render(<ApiOperationsTab vm={vm} trialPanel={null} protocolPanel={<p>the channel</p>} />);
    expect(screen.getByRole('heading', { name: 'SUB orders/created' })).toBeTruthy();
    expect(screen.getByText('the channel')).toBeTruthy();
    expect(screen.queryByRole('region', { name: '[ui.operations.fields.title]' })).toBeNull();
    expect(screen.queryByRole('heading', { name: '[ui.operations.mock]' })).toBeNull();
    expect(screen.queryByRole('heading', { name: '[ui.operations.agent.title]' })).toBeNull();
  });

  it('lists the operations of a GraphQL API until one is chosen, with the address of its mock and no context for an agent', () => {
    const vm = { label: (key: string) => `[${key}]`, name: 'films-graph', card: 'movies-team', events: false, graphQl: true, groups: [{ name: 'Requêtes', operations: [] }],
      chosen: null, operation: null, cardFacts: [], mockUrl: 'https://mocks.acme.test/graphql/films-graph/1.0.0', choose: vi.fn() } as unknown as OperationPageViewModel;
    const { rerender } = render(<ApiOperationsTab vm={vm} trialPanel={null} protocolPanel={<p>what the schema says</p>} />);
    expect(screen.getByText('what the schema says')).toBeTruthy();
    expect(screen.queryByText('[ui.operations.choose]')).toBeNull();
    rerender(<ApiOperationsTab vm={{ ...vm, groups: [], contract: '/contract' } as unknown as OperationPageViewModel} trialPanel={null} protocolPanel={<p>why Microcks serves none</p>} />);
    expect(screen.getByText('why Microcks serves none')).toBeTruthy();
    expect(screen.queryByText('[ui.operations.none]')).toBeNull();
    expect(screen.getByRole('link', { name: '[ui.api.contract.download]' })).toBeTruthy();
    const operation = { name: 'QUERY film', key: 'QUERY film', verb: 'QUERY', path: 'film' };
    rerender(<ApiOperationsTab vm={{ ...vm, chosen: 'QUERY film', operation } as unknown as OperationPageViewModel} trialPanel={null} protocolPanel={<p>what the schema says</p>} />);
    expect(screen.getByRole('heading', { name: 'QUERY film' })).toBeTruthy();
    expect(screen.getByText('https://mocks.acme.test/graphql/films-graph/1.0.0')).toBeTruthy();
    expect(screen.queryByText('[ui.operations.agent.title]')).toBeNull();
    expect(screen.queryByText('[ui.operations.fields.title]')).toBeNull();
  });

  it('shows what the contract of a gRPC service says, and that the address of its mock is not known', () => {
    const vm = { label: (key: string) => `[${key}]`, name: 'RefundService', card: 'payments-team', events: false, graphQl: false, grpc: true, groups: [{ name: 'Méthodes', operations: [] }],
      chosen: null, operation: null, cardFacts: [], mockUrl: null, microcksUrl: 'https://microcks/#/refunds' } as unknown as OperationPageViewModel;
    const { rerender } = render(<ApiOperationsTab vm={vm} trialPanel={null} protocolPanel={<p>the methods</p>} />);
    expect(screen.getByText('the methods')).toBeTruthy();
    expect(screen.queryByText('[ui.operations.choose]')).toBeNull();
    expect(screen.getByText('[ui.grpc.mock.address]')).toBeTruthy();
    expect(screen.queryByText('[ui.operations.noMock]')).toBeNull();
    expect(screen.getByRole('link', { name: '[ui.operations.openInMicrocks]' }).getAttribute('href')).toBe('https://microcks/#/refunds');
    const operation = { name: 'CreateRefund', key: 'CreateRefund', verb: null, path: 'CreateRefund' };
    rerender(<ApiOperationsTab vm={{ ...vm, chosen: 'CreateRefund', operation } as unknown as OperationPageViewModel} trialPanel={null} protocolPanel={<p>the messages</p>} />);
    expect(screen.getByRole('heading', { name: 'CreateRefund' })).toBeTruthy();
    expect(screen.getByText('the messages')).toBeTruthy();
    expect(screen.queryByText('[ui.operations.fields.title]')).toBeNull();
    expect(screen.queryByText('[ui.operations.agent.title]')).toBeNull();
  });

  it('says of another API without mock that Foundry does not know the address of Microcks', () => {
    const vm = { label: (key: string) => `[${key}]`, name: 'acme-payments', card: 'payments-team', groups: [], chosen: null, operation: null, cardFacts: [], mockUrl: null, microcksUrl: null } as unknown as OperationPageViewModel;
    render(<ApiOperationsTab vm={vm} trialPanel={null} />);
    expect(screen.getByText('[ui.operations.noMock]')).toBeTruthy();
    expect(screen.queryByRole('link', { name: '[ui.operations.openInMicrocks]' })).toBeNull();
  });
});
