import { cleanup, fireEvent, render, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { TryOnMockViewModel } from '../useTryOnMockViewModel/useTryOnMockViewModel';
import { TryOnMockPanel } from './TryOnMockPanel';

afterEach(cleanup);

const viewModel = (overrides: Partial<TryOnMockViewModel> = {}): TryOnMockViewModel => ({
  label: (key, ...parameters) => `[${[key, ...parameters].join(' ')}]`,
  target: 'https://microcks.acme.internal/rest/acme-payments/2.3.0',
  choices: [{ name: 'remboursement-nominal', kind: 'nominal' }],
  chosen: 'remboursement-nominal',
  values: [],
  changed: false,
  change: vi.fn(),
  reset: vi.fn(),
  request: 'POST /refunds\nContent-Type: application/json\n\n{"amount":4990,"currency":"EUR"}',
  sending: false,
  answer: null,
  unreachable: false,
  refusal: null,
  choose: vi.fn(),
  send: vi.fn(),
  close: vi.fn(),
  ...overrides
});

describe('TryOnMockPanel', () => {
  it('shows the mock as its one target, as text, and no field to type another target', () => {
    const { container, getByText } = render(<TryOnMockPanel viewModel={viewModel()} />);
    expect(container.querySelector('.target code')?.textContent).toBe('https://microcks.acme.internal/rest/acme-payments/2.3.0');
    expect(getByText('[ui.operations.try.targetNote]')).toBeTruthy();
    expect(container.querySelectorAll('input, textarea, select, [contenteditable]')).toHaveLength(0);
    expect(container.querySelector('pre.request')?.textContent).toContain('"amount":4990');
  });

  it('lets each value be changed under its name, says what the contract expects, and goes back to the example', () => {
    const vm = viewModel({
      changed: true,
      values: [
        { place: 'path', title: 'Chemin', values: [{ id: 'path:id', name: 'id', value: 'pay_1', several: false, departure: null }] },
        { place: 'body', title: 'Corps', values: [{ id: 'body:0', name: 'amount', value: 'abc', several: false, departure: 'amount : un nombre entier est attendu' }] }
      ]
    });
    const { getByRole } = render(<TryOnMockPanel viewModel={vm} />);
    const amount = within(getByRole('group', { name: 'Corps' })).getByRole('textbox', { name: 'amount', description: 'amount : un nombre entier est attendu' });
    fireEvent.change(amount, { target: { value: '12' } });
    expect(vm.change).toHaveBeenCalledWith('body:0', '12');
    expect(within(getByRole('group', { name: 'Chemin' })).getByRole('textbox', { name: 'id' }).getAttribute('aria-describedby')).toBeNull();
    fireEvent.click(getByRole('button', { name: '[ui.operations.try.reset]' }));
    expect(vm.reset).toHaveBeenCalled();
    expect(document.activeElement?.textContent).toBe('[ui.operations.try.values]');
    expect((getByRole('button', { name: '[ui.operations.try.send]' }) as HTMLButtonElement).disabled).toBe(false);
  });

  it('writes a body that is one text in a field of several lines, and offers no way back while nothing changed', () => {
    const { getByRole, queryByRole } = render(<TryOnMockPanel viewModel={viewModel({
      values: [{ place: 'body', title: 'Corps', values: [{ id: 'body', name: 'Corps entier', value: 'a=1', several: true, departure: null }] }] })} />);
    expect(getByRole('textbox', { name: 'Corps entier' }).tagName).toBe('TEXTAREA');
    expect(queryByRole('button', { name: '[ui.operations.try.reset]' })).toBeNull();
  });

  it('lists only the examples offered, the one chosen pressed, and sends it with « Essayer »', () => {
    const vm = viewModel({ choices: [{ name: 'remboursement-nominal', kind: 'nominal' }, { name: 'devise-inconnue', kind: 'erreur 422' }] });
    const { container, getByRole } = render(<TryOnMockPanel viewModel={vm} />);
    const choices = [...container.querySelectorAll('.choices button')];
    expect(choices.map(choice => [choice.textContent, choice.getAttribute('aria-pressed')])).toEqual([
      ['remboursement-nominal nominal', 'true'], ['devise-inconnue erreur 422', 'false']]);
    fireEvent.click(choices[1]!);
    expect(vm.choose).toHaveBeenCalledWith('devise-inconnue');
    fireEvent.click(getByRole('button', { name: '[ui.operations.try.send]' }));
    expect(vm.send).toHaveBeenCalled();
  });

  it('shows the answer of the mock, its status and its body as it is', () => {
    const { container } = render(<TryOnMockPanel viewModel={viewModel({ answer: { status: 'statut 422', mediaType: 'application/json', body: '{"error":"unsupported_currency"}' } })} />);
    expect(container.querySelector('.answer .status')?.textContent).toBe('statut 422application/json');
    expect(container.querySelector('.answer pre')?.textContent).toBe('{"error":"unsupported_currency"}');
    expect(container.querySelector('.unreachable')).toBeNull();
  });

  it('shows « mock injoignable » and no answer when the mock does not answer', () => {
    const { container, getByRole } = render(<TryOnMockPanel viewModel={viewModel({ unreachable: true })} />);
    expect(getByRole('status').textContent).toBe('[ui.operations.try.unreachable]');
    expect(container.querySelector('.answer')).toBeNull();
  });

  it('says when no reviewed example can be tried, a refusal in the panel, and closes', () => {
    const vm = viewModel({ choices: [], chosen: null, request: null, refusal: 'refusé' });
    const { container, getByRole } = render(<TryOnMockPanel viewModel={vm} />);
    expect(container.querySelector('.none')?.textContent).toBe('[ui.operations.try.none]');
    expect(container.querySelector('pre.request')).toBeNull();
    expect(getByRole('alert').textContent).toBe('refusé');
    fireEvent.click(getByRole('button', { name: '[ui.operations.try.close]' }));
    expect(vm.close).toHaveBeenCalled();
  });

  it('says it is sending, its button disabled', () => {
    const { getByRole } = render(<TryOnMockPanel viewModel={viewModel({ sending: true })} />);
    expect((getByRole('button', { name: '[ui.operations.try.sending]' }) as HTMLButtonElement).disabled).toBe(true);
  });
});
