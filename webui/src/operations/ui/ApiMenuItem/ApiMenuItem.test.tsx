import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { ApiMenuItem } from './ApiMenuItem';

afterEach(cleanup);

const vm = (choose = vi.fn()) => ({ chosen: 'refunds.create', choose }) as unknown as OperationPageViewModel;

describe('ApiMenuItem', () => {
  it('opens a REST operation, marked as the page once chosen', () => {
    const choose = vi.fn();
    render(<ApiMenuItem vm={vm(choose)} operation={{ operation: 'refunds.create', key: 'POST /refunds', group: null, verb: 'POST', path: '/refunds' }} />);
    const entry = screen.getByRole('button', { name: 'POST /refunds' });
    expect(entry.getAttribute('aria-current')).toBe('page');
    fireEvent.click(entry);
    expect(choose).toHaveBeenCalledWith('refunds.create');
  });

  it('lists an operation Événements by its direction and its channel, and opens it', () => {
    const choose = vi.fn();
    render(<ApiMenuItem vm={vm(choose)} operation={{ operation: 'PUBLISH orders/cancel', key: 'PUBLISH orders/cancel', group: null, verb: 'PUB', path: 'orders/cancel', event: true }} />);
    fireEvent.click(screen.getByRole('button', { name: 'PUB orders/cancel' }));
    expect(choose).toHaveBeenCalledWith('PUBLISH orders/cancel');
  });
});
