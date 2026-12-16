import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { TryOnMockViewModel } from '../useTryOnMockViewModel/useTryOnMockViewModel';
import { TryOnMockPanel } from './TryOnMockPanel';

afterEach(cleanup);

const viewModel = (overrides: Partial<TryOnMockViewModel> = {}): TryOnMockViewModel => ({
  label: (key, ...parameters) => `[${[key, ...parameters].join(' ')}]`,
  target: 'https://microcks.acme.internal/rest/acme-payments/2.3.0',
  choices: [
    { key: 'remboursement-nominal', name: 'remboursement-nominal', kind: 'nominal', chosen: true },
    { key: 'devise-inconnue', name: 'devise-inconnue', kind: 'erreur 422', chosen: false }
  ],
  request: 'POST /refunds\nContent-Type: application/json\n\n{"amount":4990}',
  sending: false,
  answer: null,
  unreachable: null,
  refusal: null,
  choose: vi.fn(),
  send: vi.fn(),
  ...overrides
});

describe('TryOnMockPanel', () => {
  it('shows its one target as text, the reviewed examples to choose and the request read only, with no field to type in', () => {
    const { container } = render(<TryOnMockPanel viewModel={viewModel()} />);

    expect(container.querySelector('.trial h4')?.textContent).toBe('[ui.operations.try.title]');
    expect(container.querySelectorAll('.target code')).toHaveLength(1);
    expect(container.querySelector('.target code')?.textContent).toBe('https://microcks.acme.internal/rest/acme-payments/2.3.0');
    expect(container.querySelector('.hint')?.textContent).toBe('[ui.operations.try.targetHint]');
    expect([...container.querySelectorAll('.choices button')].map(choice => [choice.querySelector('code')?.textContent, choice.getAttribute('aria-pressed')]))
      .toEqual([['remboursement-nominal', 'true'], ['devise-inconnue', 'false']]);
    expect(container.querySelector('pre.request')?.textContent).toBe('POST /refunds\nContent-Type: application/json\n\n{"amount":4990}');
    expect(container.querySelectorAll('input, textarea, select, [contenteditable]')).toHaveLength(0);
    expect(container.querySelector('.answer')).toBeNull();
  });

  it('chooses an example and sends the trial', () => {
    const choose = vi.fn();
    const send = vi.fn();
    const { container, getByRole } = render(<TryOnMockPanel viewModel={viewModel({ choose, send })} />);

    fireEvent.click(container.querySelectorAll('.choices button')[1]!);
    fireEvent.click(getByRole('button', { name: '[ui.operations.try.send]' }));

    expect(choose).toHaveBeenCalledWith('devise-inconnue');
    expect(send).toHaveBeenCalled();
  });

  it('cannot send twice while the mock has not answered', () => {
    const { getByRole } = render(<TryOnMockPanel viewModel={viewModel({ sending: true })} />);

    expect(getByRole('button', { name: '[ui.operations.try.sending]' })).toHaveProperty('disabled', true);
  });

  it('shows the answer of the mock as it is: its status, its media type and its body', () => {
    const { container } = render(<TryOnMockPanel viewModel={viewModel({
      answer: { status: 'Statut 422', mediaType: 'application/json', body: '{"error":"unsupported_currency"}', failed: true }
    })} />);

    expect(container.querySelector('.answer h5')?.textContent).toBe('[ui.operations.try.answer]');
    expect(container.querySelector('.answer .status')?.textContent).toBe('Statut 422');
    expect(container.querySelector('.answer .status')?.className).toBe('status failed');
    expect(container.querySelector('.answer .media')?.textContent).toBe('application/json');
    expect(container.querySelector('.answer pre.body')?.textContent).toBe('{"error":"unsupported_currency"}');
  });

  it('says an answer without body is one', () => {
    const { container } = render(<TryOnMockPanel viewModel={viewModel({ answer: { status: 'Statut 204', mediaType: null, body: null, failed: false } })} />);

    expect(container.querySelector('.answer .status')?.className).toBe('status');
    expect(container.querySelector('.answer .media')).toBeNull();
    expect(container.querySelector('.answer pre.body')).toBeNull();
    expect(container.querySelector('.answer .empty')?.textContent).toBe('[ui.operations.try.emptyBody]');
  });

  it('says « mock injoignable » and nothing else of an answer when the mock does not answer', () => {
    const { container } = render(<TryOnMockPanel viewModel={viewModel({ unreachable: 'mock injoignable' })} />);

    expect(container.querySelector('.unreachable')?.textContent).toBe('mock injoignable');
    expect(container.querySelector('.answer')).toBeNull();
  });

  it('shows the refusal of Foundry in the panel', () => {
    const { container } = render(<TryOnMockPanel viewModel={viewModel({ refusal: 'L\'exemple remboursement-nominal ne peut être essayé' })} />);

    expect(container.querySelector('.trial [role=alert]')?.textContent).toBe('L\'exemple remboursement-nominal ne peut être essayé');
  });

  it('says there is no example to try, and offers nothing to send, when no reviewed example pre-fills the trial', () => {
    const { container } = render(<TryOnMockPanel viewModel={viewModel({ choices: [], request: null })} />);

    expect(container.querySelector('.none')?.textContent).toBe('[ui.operations.try.none]');
    expect(container.querySelector('.choices')).toBeNull();
    expect(container.querySelector('pre.request')).toBeNull();
    expect(container.querySelectorAll('button')).toHaveLength(0);
  });
});
