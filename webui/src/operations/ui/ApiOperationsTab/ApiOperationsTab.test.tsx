import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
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

  it('shows the channel of an operation of an Events API in place of the fields of a request, without mock nor context for an agent', () => {
    const vm = { label: (key: string) => `[${key}]`, name: 'orders-events', card: 'payments-team', events: true, groups: [{ name: 'Événements', operations: [] }],
      chosen: 'SUBSCRIBE orders/created', operation: { name: 'SUBSCRIBE orders/created', key: 'SUBSCRIBE orders/created', verb: 'SUB', path: 'orders/created', description: null, access: null },
      notFound: null, cardFacts: [], mockUrl: null } as unknown as OperationPageViewModel;
    render(<ApiOperationsTab vm={vm} trialPanel={null} channelPanel={<p>the channel</p>} />);
    expect(screen.getByRole('heading', { name: 'SUB orders/created' })).toBeTruthy();
    expect(screen.getByText('the channel')).toBeTruthy();
    expect(screen.queryByRole('region', { name: '[ui.operations.fields.title]' })).toBeNull();
    expect(screen.queryByRole('heading', { name: '[ui.operations.mock]' })).toBeNull();
    expect(screen.queryByRole('heading', { name: '[ui.operations.agent.title]' })).toBeNull();
  });
});
