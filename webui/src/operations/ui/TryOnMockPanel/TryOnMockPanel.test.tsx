import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { TryOnMockViewModel } from '../useTryOnMockViewModel/useTryOnMockViewModel';
import { TryOnMockPanel } from './TryOnMockPanel';

afterEach(cleanup);

const viewModel = (overrides: Partial<TryOnMockViewModel> = {}): TryOnMockViewModel => ({
  label: (key, ...parameters) => `[${[key, ...parameters].join(' ')}]`,
  offered: true,
  open: true,
  toggle: vi.fn(),
  target: 'http://microcks.acme.test/rest/acme-payments/2.3.0',
  choices: [{ name: 'remboursement-nominal', text: 'remboursement-nominal · nominal' }, { name: 'devise-inconnue', text: 'devise-inconnue · erreur 422' }],
  chosen: 'remboursement-nominal',
  choose: vi.fn(),
  request: 'POST /refunds\n\n{"amount":4990,"currency":"EUR"}',
  sending: false,
  send: vi.fn(),
  answer: null,
  unreachable: null,
  refusal: null,
  ...overrides
});

describe('TryOnMockPanel', () => {
  it('shows one target, the address of the mock, as text, and no field to type another one nor a request', () => {
    const { container } = render(<TryOnMockPanel viewModel={viewModel()} />);
    const panel = screen.getByRole('region', { name: '[ui.operations.try.title]' });
    expect(within(panel).getByText('http://microcks.acme.test/rest/acme-payments/2.3.0').tagName).toBe('CODE');
    expect(container.querySelectorAll('input, select, textarea, [contenteditable]')).toHaveLength(0);
    expect(within(panel).queryAllByRole('textbox')).toHaveLength(0);
    expect(within(panel).getByText(/"currency":"EUR"/).tagName).toBe('PRE');
  });

  it('lists only the examples offered, the one chosen pressed, and chooses another one', () => {
    const vm = viewModel();
    render(<TryOnMockPanel viewModel={vm} />);
    const list = screen.getByRole('list', { name: '[ui.operations.try.example]' });
    const choices = within(list).getAllByRole('button');
    expect(choices.map(choice => [choice.textContent, choice.getAttribute('aria-pressed')]))
      .toEqual([['remboursement-nominal · nominal', 'true'], ['devise-inconnue · erreur 422', 'false']]);
    fireEvent.click(choices[1]!);
    expect(vm.choose).toHaveBeenCalledWith('devise-inconnue');
  });

  it('sends the example with « Essayer », and waits while the mock answers', () => {
    const vm = viewModel();
    const { rerender } = render(<TryOnMockPanel viewModel={vm} />);
    fireEvent.click(screen.getByRole('button', { name: '[ui.operations.try.send]' }));
    expect(vm.send).toHaveBeenCalled();
    rerender(<TryOnMockPanel viewModel={viewModel({ sending: true })} />);
    expect((screen.getByRole('button', { name: '[ui.operations.try.sending]' }) as HTMLButtonElement).disabled).toBe(true);
  });

  it('shows the answer of the mock as it is, its status and its body', () => {
    render(<TryOnMockPanel viewModel={viewModel({ answer: { status: '201 · application/json', body: '{"id":"rf_1042","status":"pending"}' } })} />);
    const outcome = screen.getByRole('status');
    expect(within(outcome).getByText('201 · application/json')).toBeTruthy();
    expect(within(outcome).getByText('{"id":"rf_1042","status":"pending"}').tagName).toBe('PRE');
  });

  it('says « mock injoignable » and nothing else when the mock does not answer', () => {
    render(<TryOnMockPanel viewModel={viewModel({ unreachable: 'mock injoignable' })} />);
    const outcome = screen.getByRole('status');
    expect(outcome.textContent).toBe('mock injoignable');
    expect(outcome.querySelector('pre')).toBeNull();
  });

  it('says a refusal of Foundry in the panel, and that no example is offered when none is', () => {
    render(<TryOnMockPanel viewModel={viewModel({ choices: [], chosen: null, request: null, refusal: 'refusé' })} />);
    expect(screen.getByText('[ui.operations.try.none]')).toBeTruthy();
    expect(screen.queryByRole('button', { name: '[ui.operations.try.send]' })).toBeNull();
    expect(screen.getByRole('status').textContent).toBe('refusé');
  });

  it('closes the panel', () => {
    const vm = viewModel();
    render(<TryOnMockPanel viewModel={vm} />);
    fireEvent.click(screen.getByRole('button', { name: '[ui.operations.try.close]' }));
    expect(vm.toggle).toHaveBeenCalled();
  });
});
