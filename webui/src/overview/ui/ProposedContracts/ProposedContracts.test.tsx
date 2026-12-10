import { fireEvent, render, screen, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import type { ProposedContractLine } from '../useOverviewViewModel';
import { ProposedContracts } from './ProposedContracts';

const label = (key: string) => `[${key}]`;
const pending = (overrides: Partial<ProposedContractLine> = {}): ProposedContractLine => ({
  key: 'b6f1d1c0',
  flow: 'payment-webhooks',
  proposed: 'proposed on 2026-12-09 at 10:00',
  operations: '3 operations',
  state: 'pending review',
  decided: false,
  read: { text: 'Read', expanded: false, run: () => {} },
  decisions: [
    { id: 'accept', text: 'Accept', primary: true, disabled: false, run: () => {} },
    { id: 'reject', text: 'Reject', primary: false, disabled: false, run: () => {} }
  ],
  reading: null,
  ...overrides
});

describe('ProposedContracts', () => {
  it('writes each proposed contract with its flow, its day, its operations and its state, and runs its actions', () => {
    const [read, accept, reject] = [vi.fn(), vi.fn(), vi.fn()];
    const accepted = pending({
      key: 'a0', flow: 'refunds', state: 'accepted by Inès on 2026-12-11 at 14:20', decided: true, decisions: []
    });
    const row = pending({
      read: { text: 'Read', expanded: false, run: read },
      decisions: [
        { id: 'accept', text: 'Accept', primary: true, disabled: false, run: accept },
        { id: 'reject', text: 'Reject', primary: false, disabled: false, run: reject }
      ]
    });
    render(<ProposedContracts zone={{ intro: 'Structure only.', rows: [row, accepted], empty: null, refusal: null }} label={label} />);
    const zone = screen.getByRole('region', { name: '[ui.overview.proposedContracts]' });
    const [first, second] = within(zone).getAllByRole('listitem');
    expect(first?.textContent).toBe('payment-webhooks · proposed on 2026-12-09 at 10:00 · 3 operations · pending reviewReadAcceptReject');
    fireEvent.click(within(first!).getByRole('button', { name: 'Read' }));
    fireEvent.click(within(first!).getByRole('button', { name: 'Accept' }));
    fireEvent.click(within(first!).getByRole('button', { name: 'Reject' }));
    expect([read, accept, reject].map(run => run.mock.calls.length)).toEqual([1, 1, 1]);
    expect(within(first!).getByRole('button', { name: 'Accept' }).className).toBe('primary small');
    expect(second?.textContent).toContain('accepted by Inès on 2026-12-11 at 14:20');
    expect(within(second!).getAllByRole('button').map(button => button.textContent)).toEqual(['Read']);
    expect(within(zone).queryByRole('alert')).toBeNull();
  });

  it('unfolds a contract read whole: its operations, their fields and the document', () => {
    const row = pending({
      read: { text: 'Close', expanded: true, run: () => {} },
      reading: {
        operations: [{ key: 'POST /webhooks/payments', title: 'POST /webhooks/payments · 12 calls', fields: ['body amount · required · integer'] }],
        documentTitle: 'OpenAPI document',
        document: 'openapi: 3.0.3'
      }
    });
    render(<ProposedContracts zone={{ intro: '', rows: [row], empty: null, refusal: null }} label={label} />);
    const close = screen.getByRole('button', { name: 'Close' });
    expect(close.getAttribute('aria-expanded')).toBe('true');
    const reading = document.getElementById(close.getAttribute('aria-controls') ?? '') as HTMLElement;
    expect(within(reading).getByText('POST /webhooks/payments · 12 calls')).toBeTruthy();
    expect(within(reading).getByText('body amount · required · integer')).toBeTruthy();
    expect(within(reading).getByRole('heading', { name: 'OpenAPI document' })).toBeTruthy();
    expect(reading.querySelector('pre')?.textContent).toBe('openapi: 3.0.3');
  });

  it('disables the decisions while one is on its way', () => {
    const row = pending({
      decisions: [
        { id: 'accept', text: 'Accept', primary: true, disabled: true, run: () => {} },
        { id: 'reject', text: 'Reject', primary: false, disabled: true, run: () => {} }
      ]
    });
    render(<ProposedContracts zone={{ intro: '', rows: [row], empty: null, refusal: null }} label={label} />);
    expect(screen.getAllByRole('button').filter(button => (button as HTMLButtonElement).disabled).map(button => button.textContent))
      .toEqual(['Accept', 'Reject']);
  });

  it('shows a refused decision, and says so when no contract was proposed', () => {
    const { container } = render(<ProposedContracts zone={{
      intro: '', rows: [], empty: 'No contract proposed yet.', refusal: 'This proposed contract was already decided.'
    }} label={label} />);
    expect(container.querySelector('#proposed-contracts')).toBeNull();
    expect(screen.getByRole('alert').textContent).toBe('This proposed contract was already decided.');
    expect(screen.getByText('No contract proposed yet.')).toBeTruthy();
  });
});
