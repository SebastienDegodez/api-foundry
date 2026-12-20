import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { ApiOperationsTab } from './ApiOperationsTab';

afterEach(cleanup);

describe('ApiOperationsTab', () => {
  it('lists the operations of the API by group and asks to choose one', () => {
    const vm = { label: (key: string, ...parameters: string[]) => `[${[key, ...parameters].join(' ')}]`, name: 'acme-payments', card: 'payments-team',
      groups: [{ name: 'remboursements', operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements', verb: 'POST', path: '/refunds' }] }],
      chosen: null, operation: null, notFound: null, verified: null, traffic: null, mockUrl: null } as unknown as OperationPageViewModel;
    render(<ApiOperationsTab vm={vm} trialPanel={null} />);
    expect(screen.getByRole('navigation', { name: '[ui.operations.of acme-payments]' })).toBeTruthy();
    expect(screen.getByRole('button', { name: 'POST /refunds' })).toBeTruthy();
    expect(screen.getByText('[ui.operations.choose]')).toBeTruthy();
  });
});
