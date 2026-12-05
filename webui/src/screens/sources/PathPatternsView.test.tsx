import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { PathPatternsView } from './PathPatternsView';
import type { PathPatternsViewModel } from './usePathPatternsViewModel';

const noop = () => {};
const node = () => {};

type Table = NonNullable<PathPatternsViewModel['table']>;
const table = (overrides: Partial<Table> = {}): Table => ({
  rows: [
    {
      key: '/payments/{paymentId}', pattern: '/payments/{paymentId}', parameters: [{ key: 'paymentId', name: '{paymentId}', origin: 'contract Acme Payments API 1.0.0' }],
      calls: '12', observed: ['/payments/pay-1'], status: { kind: 'proposed', text: 'To confirm' },
      confirm: { text: 'Confirm', ariaLabel: 'Confirm /payments/{paymentId}', disabled: false, run: noop, node },
      correct: { text: 'Correct', ariaLabel: 'Correct /payments/{paymentId}', disabled: false, run: noop, node },
      correction: null
    },
    {
      key: '/health', pattern: '/health', parameters: [], calls: '40', observed: ['/health'], status: { kind: 'corrected', text: 'Corrected' },
      confirm: null, correct: null, correction: null
    }
  ],
  hidden: '2 patterns not listed',
  ...overrides
});

const viewModel = (overrides: Partial<PathPatternsViewModel> = {}): PathPatternsViewModel => ({
  label: key => `[${key}]`,
  titleNode: node,
  algorithm: 'Named by path.naming v2',
  unreached: [{ key: 'git', text: 'git did not answer' }],
  table: table(),
  none: false,
  journal: { rows: [{ key: '1', text: 'karim confirmed /refunds/{id}', datetime: '2026-04-02T09:30:15Z', time: '2026-04-02 09:30:15 UTC' }] },
  ...overrides
});

afterEach(cleanup);

describe('PathPatternsView', () => {
  it('writes the patterns with the ids and classes of the Svelte zone', () => {
    const { container } = render(<PathPatternsView viewModel={viewModel()} />);
    expect(container.querySelector('section#path-patterns.zone.card')?.getAttribute('aria-labelledby')).toBe('path-patterns-title');
    expect(container.querySelector('.title-row h3#path-patterns-title')?.getAttribute('tabindex')).toBe('-1');
    expect(container.querySelector('.title-row .algorithm')?.textContent).toBe('Named by path.naming v2');
    expect(container.querySelector('p.unreached[role="status"]')?.textContent).toBe('git did not answer');
    expect(container.querySelector('th .hidden')?.textContent).toBe('[ui.sources.patterns.correct]');
    const [payments, health] = [...container.querySelectorAll('tbody tr.pattern')];
    expect(payments?.getAttribute('data-pattern')).toBe('/payments/{paymentId}');
    expect(payments?.querySelector('code.path')?.textContent).toBe('/payments/{paymentId}');
    expect(payments?.querySelector('.stack .origin')?.textContent).toBe('{paymentId} contract Acme Payments API 1.0.0');
    expect(payments?.querySelector('td.number.calls')?.textContent).toBe('12');
    expect(payments?.querySelector('.stack.observed code')?.textContent).toBe('/payments/pay-1');
    expect(payments?.querySelector('span.status.proposed')?.textContent).toBe('To confirm');
    expect(payments?.querySelector('td.actions button.secondary')?.getAttribute('aria-label')).toBe('Confirm /payments/{paymentId}');
    expect(payments?.querySelector('td.actions button.link')?.getAttribute('aria-label')).toBe('Correct /payments/{paymentId}');
    expect(health?.querySelector('.origin.muted')?.textContent).toBe('[ui.sources.patterns.fixed]');
    expect(health?.querySelector('button')).toBeNull();
    expect(container.querySelector('#patterns-hidden.muted')?.textContent).toBe('2 patterns not listed');
    expect(container.querySelector('ul#path-decisions.journal li time')?.getAttribute('datetime')).toBe('2026-04-02T09:30:15Z');
    expect(container.querySelector('ul#path-decisions li time')?.textContent).toBe('2026-04-02 09:30:15 UTC');
  });

  it('runs the buttons of a row and opens its correction form after the row', () => {
    const confirm = vi.fn();
    const cancel = vi.fn();
    const setValue = vi.fn();
    const save = vi.fn(event => event.preventDefault());
    const base = table();
    const { container } = render(<PathPatternsView viewModel={viewModel({ table: { ...base, rows: [{
      ...base.rows[0]!,
      confirm: { ...base.rows[0]!.confirm!, run: confirm, disabled: true },
      correction: { label: 'Pattern for /payments/{paymentId}', value: '/payments/{paymentId}', setValue, save, saveDisabled: true, cancel, inputNode: node }
    }] } })} />);
    expect(container.querySelector<HTMLButtonElement>('button.secondary')?.disabled).toBe(true);
    const correction = container.querySelector('tr.correction td[colspan="6"] form');
    expect(correction?.previousElementSibling).toBeNull();
    expect(container.querySelector('tr.correction')?.previousElementSibling?.classList.contains('pattern')).toBe(true);
    expect(container.querySelector('label[for="corrected-pattern"]')?.textContent).toBe('Pattern for /payments/{paymentId}');
    const input = container.querySelector<HTMLInputElement>('input#corrected-pattern[type="text"][spellcheck="false"][autocomplete="off"]')!;
    expect(input.value).toBe('/payments/{paymentId}');
    fireEvent.change(input, { target: { value: '/payments/history' } });
    expect(setValue).toHaveBeenCalledWith('/payments/history');
    expect(container.querySelector<HTMLButtonElement>('button.primary[type="submit"]')?.disabled).toBe(true);
    fireEvent.submit(correction!);
    expect(save).toHaveBeenCalled();
    fireEvent.click(container.querySelector('tr.correction button.secondary')!);
    expect(cancel).toHaveBeenCalled();
    expect(container.querySelector('.hint')?.textContent).toBe('[ui.sources.patterns.correctHint]');
  });

  it('writes nothing of the table before the patterns are read, and « none » when the traffic holds none', () => {
    const waiting = render(<PathPatternsView viewModel={viewModel({ algorithm: null, unreached: [], table: null, journal: null })} />);
    expect(waiting.container.querySelector('table, .algorithm, #path-decisions, .muted')).toBeNull();
    cleanup();
    const none = render(<PathPatternsView viewModel={viewModel({ table: null, none: true, journal: { rows: [] } })} />);
    expect(none.container.querySelector('p.muted')?.textContent).toBe('[ui.sources.patterns.none]');
    expect(none.container.querySelector('#path-decisions li.muted')?.textContent).toBe('[ui.sources.patterns.journal.none]');
  });
});
