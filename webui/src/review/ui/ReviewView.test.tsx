import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { ReviewView } from './ReviewView';
import type { ItemRow, ReviewViewModel } from './useReviewViewModel';

const noop = () => {};

const row = (overrides: Partial<ItemRow> = {}): ItemRow => ({
  key: 'POST /payments 201 created', number: 1, operation: 'POST /payments', operationParts: ['POST ', '/payments'], itemName: '201 created', decision: 'pending', selected: true,
  ai: false, outside: null, technique: 'Nominal', subtitle: '', algorithm: 'schema.example v1',
  origins: [{ kind: 'contract', text: 'Contract' }], trace: { kind: 'none', text: '—' },
  score: { value: '0.90', below: false, belowText: '' }, corrected: false, pending: true, decided: null,
  select: noop, accept: noop, edit: noop, startRejecting: noop, cancelAcceptance: noop, editor: null, rejecter: null, ...overrides
});

const viewModel = (overrides: Partial<ReviewViewModel> = {}): ReviewViewModel => ({
  label: key => `[${key}]`,
  loaded: true,
  header: {
    apiName: 'Acme Payments API', apiVersion: '1.0.0', proposalId: 'prop-0042', seed: 'acme-seed',
    autoAccept: { tone: 'off', text: 'acceptance off' }, autoMerge: { tone: 'off', text: 'merge off' }, regenerate: null
  },
  mergeLine: null,
  withdrawal: null,
  filters: [{ key: 'all', text: 'All', count: 1, pressed: true, choose: noop }],
  thresholdInvalid: null,
  rows: [row()],
  proposalNotes: [],
  notices: [],
  uncovered: { heading: '0 uncovered', lines: [] },
  preview: { heading: 'Preview of 201 created', example: { call: 'POST /payments', requestBody: '{"amount": 1250}', answer: '→ 201', status: '201', responseBody: null, full: '{}' } },
  why: {
    reasons: [{ key: 'technique', code: 'schema.example v1', text: 'Nominal', tone: '' }],
    confidence: { below: false, heading: 'Score 0.90', belowHeading: null, none: false, shares: [{ kind: 'contract', origin: 'Contract', text: '1 value × 0.90', contribution: '0.90' }], weights: 'weights' },
    allValues: { summary: '1 value', values: [{ path: 'request.body.amount', text: 'request.body.amount = 1250 (from the contract)' }] }
  },
  sources: ['contract', 'ai'],
  delivery: { accepted: '0 accepted', rejected: '0 rejected', pending: '1 pending', withdrawn: null, approved: false, download: '/archive', approve: noop, openPreview: noop,
    pullRequest: { text: 'Open PR on GitHub', disabled: false, describedBy: undefined, open: noop }, unavailable: null },
  ...overrides
});

afterEach(cleanup);

describe('ReviewView', () => {
  it('writes the zones of the Svelte screen with their ids and classes', () => {
    const { container } = render(<ReviewView viewModel={viewModel()} />);
    expect(container.querySelector('section.review')?.getAttribute('aria-labelledby')).toBe('review-heading');
    expect(container.querySelector('h2#review-heading')?.textContent).toBe('[ui.review.heading]');
    expect(container.querySelector('.zone-header .api')?.textContent).toBe('Acme Payments API 1.0.0');
    expect(container.querySelector('#auto-accept')?.className).toBe('auto-accept off');
    expect(container.querySelector('#auto-merge')?.className).toBe('auto-merge off');
    expect(container.querySelector('ul#items > li#\\50 OST\\ \\2f payments\\ 201\\ created')?.className).toBe('row item pending selected');
    expect(container.querySelector('#pending')?.textContent).toBe('0 accepted · 0 rejected · 1 pending');
    expect(container.querySelector('#approve')?.textContent).toBe('[ui.approve]');
    expect(container.querySelector('#download')).toBeNull();
    expect(container.querySelector('#review-regenerate-ai')).toBeNull();
    expect(container.querySelector('#automatic-merge')).toBeNull();
    expect(container.querySelector('#withdrawal')).toBeNull();
    expect(container.querySelector('.example-summary')?.textContent).toBe('POST /payments\n{"amount": 1250}\n→ 201');
  });

  it('writes nothing of the proposal until it is read', () => {
    const { container } = render(<ReviewView viewModel={viewModel({ loaded: false })} />);
    expect(container.querySelector('#items')).toBeNull();
    expect(container.querySelector('section.review')?.getAttribute('aria-busy')).toBe('true');
  });

  it('offers the download once the proposal is approved, in place of Approve', () => {
    const { container } = render(<ReviewView viewModel={viewModel({ delivery: { ...viewModel().delivery, approved: true } })} />);
    expect(container.querySelector('#approve')).toBeNull();
    const download = container.querySelector('a#download');
    expect(download?.getAttribute('href')).toBe('/archive');
    expect(download?.hasAttribute('data-download')).toBe(true);
  });

  it('writes « Regenerate AI » in the header, which asks again when clicked', () => {
    const run = vi.fn();
    const { container } = render(<ReviewView viewModel={viewModel({ header: { ...viewModel().header, regenerate: { disabled: false, run } } })} />);
    const button = container.querySelector('#review-regenerate-ai') as HTMLButtonElement;
    expect(button.getAttribute('title')).toBe('[ui.generate.regenerateAi.hint]');
    fireEvent.click(button);
    expect(run).toHaveBeenCalledTimes(1);
  });

  it('writes Accept, Edit and Reject on a pending example, and what was decided on the others', () => {
    const accept = vi.fn();
    const edit = vi.fn();
    const startRejecting = vi.fn();
    const { container, rerender } = render(<ReviewView viewModel={viewModel({ rows: [row({ accept, edit, startRejecting })] })} />);
    fireEvent.click(screen.getByRole('button', { name: '[ui.accept]' }));
    fireEvent.click(screen.getByRole('button', { name: '[ui.edit]' }));
    fireEvent.click(screen.getByRole('button', { name: '[ui.reject]' }));
    expect([accept, edit, startRejecting].map(call => call.mock.calls.length)).toEqual([1, 1, 1]);
    const cancelAcceptance = vi.fn();
    rerender(<ReviewView viewModel={viewModel({
      rows: [row({ decision: 'automatically_accepted', pending: false, corrected: true, decided: { text: 'Accepted by the team rule', cancellable: true, reason: null }, cancelAcceptance })]
    })} />);
    expect(container.querySelector('.verdict.automatically_accepted')?.textContent).toBe('Accepted by the team rule');
    expect(container.querySelector('.corrected')?.textContent).toBe('[ui.decision.corrected]');
    expect(container.querySelector('li .actions')).toBeNull();
    fireEvent.click(container.querySelector('.cancel-acceptance') as HTMLElement);
    expect(cancelAcceptance).toHaveBeenCalledTimes(1);
  });

  it('lets the operation and the scenario reference wrap only between their parts, never inside a word', () => {
    const { container } = render(<ReviewView viewModel={viewModel({ rows: [row({
      operation: 'GET /payments/{paymentId}', operationParts: ['GET ', '/payments', '/{paymentId}'],
      trace: { kind: 'scenario', text: 'payments.feature:Pay', parts: ['payments.', 'feature:', 'Pay'] }
    })] })} />);
    expect(container.querySelector('code.operation')?.textContent).toBe('GET /payments/{paymentId}');
    expect(container.querySelectorAll('code.operation wbr')).toHaveLength(2);
    expect(container.querySelector('.trace code')?.textContent).toBe('payments.feature:Pay');
    expect(container.querySelectorAll('.trace code wbr')).toHaveLength(2);
  });

  it('writes the editor of an example with a field and the verdict of the contract under it', () => {
    const change = vi.fn();
    const save = vi.fn();
    const editor = {
      heading: 'Correct 201 created', nothing: false, blocked: true, acceptCorrected: noop, save, cancel: noop,
      fields: [{ id: 'edit-1-0', path: 'request.body.amount', value: '12', invalid: true, describedBy: 'verdict-1-0', refused: true,
        conformance: { id: 'verdict-1-0', tone: 'refused', text: 'below the minimum' }, change }]
    };
    const { container } = render(<ReviewView viewModel={viewModel({ rows: [row({ editor })] })} />);
    const form = screen.getByRole('form', { name: 'Correct 201 created' });
    expect(container.querySelector('.field.refused')).not.toBeNull();
    const input = within(form).getByRole('textbox') as HTMLInputElement;
    expect(input.getAttribute('aria-invalid')).toBe('true');
    expect(input.getAttribute('aria-describedby')).toBe('verdict-1-0');
    expect(container.querySelector('#verdict-1-0.conformance.refused')?.textContent).toBe('below the minimum');
    fireEvent.change(input, { target: { value: '13' } });
    expect(change).toHaveBeenCalledWith('13');
    expect((within(form).getByRole('button', { name: '[ui.accept]' }) as HTMLButtonElement).disabled).toBe(true);
    fireEvent.submit(form);
    expect(save).toHaveBeenCalledTimes(1);
  });

  it('writes the rejection form, whose button waits for a reason', () => {
    const setReason = vi.fn();
    const submit = vi.fn();
    const rejecter = { heading: 'Reject 201 created', reason: '', setReason, disabled: true, submit, cancel: noop };
    render(<ReviewView viewModel={viewModel({ rows: [row({ rejecter })] })} />);
    const form = screen.getByRole('form', { name: 'Reject 201 created' });
    expect((within(form).getByRole('button', { name: '[ui.reject.confirm]' }) as HTMLButtonElement).disabled).toBe(true);
    fireEvent.change(within(form).getByRole('textbox'), { target: { value: 'no' } });
    expect(setReason).toHaveBeenCalledWith('no');
  });

  it('presses the filter chosen and chooses another on a click', () => {
    const choose = vi.fn();
    render(<ReviewView viewModel={viewModel({ filters: [
      { key: 'all', text: 'All', count: 2, pressed: true, choose: noop }, { key: 'nominal', text: 'Nominal', count: 1, pressed: false, choose }
    ] })} />);
    expect(screen.getByRole('button', { name: 'All 2' }).getAttribute('aria-pressed')).toBe('true');
    fireEvent.click(screen.getByRole('button', { name: 'Nominal 1' }));
    expect(choose).toHaveBeenCalledTimes(1);
  });

  it('writes the merge line with its link, and the withdrawal with its button', () => {
    const open = vi.fn();
    const { container } = render(<ReviewView viewModel={viewModel({
      mergeLine: { tone: 'merged', text: 'merged 9f8e7d6', address: 'https://forge/pr/42' }, withdrawal: { open }
    })} />);
    expect(container.querySelector('#automatic-merge.automatic-merge.merged')?.textContent).toContain('merged 9f8e7d6');
    expect(container.querySelector('#automatic-merge a')?.getAttribute('href')).toBe('https://forge/pr/42');
    fireEvent.click(container.querySelector('#withdrawal button') as HTMLElement);
    expect(open).toHaveBeenCalledTimes(1);
  });

  it('writes the notes, notices and gaps only when there are some', () => {
    const { container } = render(<ReviewView viewModel={viewModel({
      proposalNotes: ['A note'], notices: ['A notice'], uncovered: { heading: '1 uncovered', lines: ['GET /refunds: no example'] }, thresholdInvalid: 'threshold 2'
    })} />);
    expect(container.querySelector('#proposal-notes li')?.textContent).toBe('A note');
    expect(container.querySelector('#notices li')?.textContent).toBe('A notice');
    expect(container.querySelector('#uncovered li')?.textContent).toBe('GET /refunds: no example');
    expect(container.querySelector('.threshold-invalid')?.textContent).toBe('⚠ threshold 2');
  });

  it('opens the Preview from « Open preview » and « Open PR », the second one primary and disabled when it cannot open', () => {
    const openPreview = vi.fn();
    const open = vi.fn();
    const { container } = render(<ReviewView viewModel={viewModel({
      delivery: { ...viewModel().delivery, openPreview, pullRequest: { text: 'Open PR on GitHub', disabled: false, describedBy: undefined, open } }
    })} />);
    fireEvent.click(container.querySelector('#preview-open') as HTMLElement);
    expect(openPreview).toHaveBeenCalledTimes(1);
    const button = container.querySelector('#pull-request-open') as HTMLButtonElement;
    expect(button.className).toBe('primary');
    expect(button.textContent).toBe('Open PR on GitHub');
    fireEvent.click(button);
    expect(open).toHaveBeenCalledTimes(1);
  });

  it('says why the pull request cannot be opened, tied to its button, as an alert when a refusal says it', () => {
    const closed = { text: 'Open PR on GitHub', disabled: true, describedBy: 'pull-request-unavailable', open: noop };
    const { container, rerender } = render(<ReviewView viewModel={viewModel({
      delivery: { ...viewModel().delivery, pullRequest: closed, unavailable: { alert: false, text: 'Accept an example first' } }
    })} />);
    expect((container.querySelector('#pull-request-open') as HTMLButtonElement).disabled).toBe(true);
    expect(container.querySelector('#pull-request-open')?.getAttribute('aria-describedby')).toBe('pull-request-unavailable');
    expect(container.querySelector('#pull-request-unavailable')?.textContent).toBe('Accept an example first');
    expect(container.querySelector('#pull-request-unavailable')?.getAttribute('role')).toBeNull();
    rerender(<ReviewView viewModel={viewModel({
      delivery: { ...viewModel().delivery, pullRequest: closed, unavailable: { alert: true, text: 'Refused' } }
    })} />);
    expect(container.querySelector('#pull-request-unavailable')?.getAttribute('role')).toBe('alert');
  });
});
