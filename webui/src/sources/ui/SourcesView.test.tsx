import { cleanup, fireEvent, render, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { readerGiven } from '../../testing/readerGiven';
import { SourcesView } from './SourcesView';
import type { SourcesViewModel } from './useSourcesViewModel';

const noop = () => {};

const viewModel = (overrides: Partial<SourcesViewModel> = {}): SourcesViewModel => ({
  label: key => `[${key}]`,
  listener: {
    status: { kind: 'receiving', text: 'Receiving' },
    protocols: [{ key: 'grpc', name: 'OTLP gRPC', address: ':4317', received: true }, { key: 'http-json', name: 'OTLP JSON', address: ':4318 /v1/traces', received: false }],
    token: 'fnd_••••3f9a',
    aliases: [{ key: 'body', name: 'body', separator: '' }, { key: 'payload', name: 'payload', separator: ', ' }],
    report: '12 exchanges · 30 spans ignored'
  },
  har: { submit: noop, choose: noop, fileName: 'No file chosen', submitText: 'Import', submitDisabled: true, report: null },
  candidates: {
    filter: 'mine', setFilter: noop, options: [{ value: 'mine', text: 'My APIs' }, { value: 'all', text: 'All APIs' }],
    rows: [
      { key: 'Acme Payments API 1.0.0', api: 'Acme Payments API 1.0.0', apiName: 'Acme Payments API', count: '12 candidates on 1 operation', ownership: null, unread: null,
        open: { title: '', ariaLabel: 'Open the candidates of Acme Payments API 1.0.0', disabled: false, run: noop } },
      { key: 'Other Team API 1.1.0', api: 'Other Team API 1.1.0', apiName: 'Other Team API', count: '1 candidates on 1 operation',
        ownership: { tone: 'other', title: 'belongs to other-team', chip: 'belongs to other-team' }, unread: null,
        open: { title: 'belongs to other-team', ariaLabel: 'Open the candidates of Other Team API 1.1.0', disabled: true, run: noop } }
    ],
    empty: null
  },
  collector: 'exporters:\n  otlphttp/foundry:',
  repositories: [{ key: 'github:acme/payments', provider: 'GitHub', name: 'acme/payments' }],
  ...overrides
});

const draw = (overrides: Partial<SourcesViewModel> = {}) =>
  render(<SourcesView viewModel={viewModel(overrides)} contracts={<div id="contracts-slot" />} patterns={<div id="patterns-slot" />} />);

afterEach(cleanup);

describe('SourcesView', () => {
  it('writes the heading and places the contracts and the patterns between it and the columns', () => {
    const { container } = draw();
    expect(container.querySelector('section#sources.sources')?.getAttribute('aria-label')).toBe('[ui.tab.sources]');
    expect(container.querySelector('header.zone.heading h2')?.textContent).toBe('[ui.sources.title]');
    expect([...container.querySelector('section#sources')!.children].map(child => child.id || child.className)).toEqual([
      'zone heading', 'contracts-slot', 'patterns-slot', 'columns', 'repositories']);
  });

  it('writes the listener, its token masked with the rotation disabled, its attributes and its report', () => {
    const { container } = draw();
    expect(container.querySelector('#traffic-listener.zone.card')?.getAttribute('aria-labelledby')).toBe('traffic-listener-title');
    expect(container.querySelector('p#reception-status.status.receiving[role="status"]')?.textContent).toBe(' Receiving');
    expect(container.querySelector('#reception-status .dot[aria-hidden="true"]')).not.toBeNull();
    const protocols = [...container.querySelectorAll<HTMLElement>('ul.protocols li')];
    expect(protocols.map(item => [item.querySelector('.protocol-name')?.textContent, item.querySelector('code.address')?.textContent, item.querySelector<HTMLInputElement>('input')?.checked, item.querySelector<HTMLInputElement>('input')?.disabled]))
      .toEqual([['OTLP gRPC', ':4317', true, true], ['OTLP JSON', ':4318 /v1/traces', false, true]]);
    expect(container.querySelector('code#team-token')?.textContent).toBe('fnd_••••3f9a');
    const rotate = container.querySelector<HTMLButtonElement>('p.token button.secondary')!;
    expect([rotate.disabled, rotate.title, rotate.textContent]).toEqual([true, '[ui.sources.rotateByAdministrator]', '[ui.sources.rotate]']);
    expect(container.querySelector('p.attributes')?.textContent).toBe('http.request.body.content, http.response.body.content');
    expect(container.querySelector('p#aliases.aliases')?.textContent).toBe('[ui.sources.aliases] body, payload');
    expect(container.querySelector('p#reception-report.report')?.textContent).toBe('12 exchanges · 30 spans ignored');
  });

  it('writes no aliases line without aliases', () => {
    const base = viewModel().listener;
    expect(draw({ listener: { ...base, aliases: [] } }).container.querySelector('#aliases')).toBeNull();
  });

  it('writes the HAR form: the masking note, the file picked, the import button and its report', () => {
    const choose = vi.fn();
    const submit = vi.fn(event => event.preventDefault());
    const { container } = draw({ har: { submit, choose, fileName: 'checkout.har', submitText: 'Import', submitDisabled: false, report: '18 exchanges added' } });
    expect(container.querySelector('form#har-import.har p.har-intro')?.textContent).toBe('[ui.sources.har.intro]');
    expect(container.querySelector('p#har-masking.masking[role="note"]')?.textContent).toBe('[ui.sources.har.masking]');
    const file = container.querySelector<HTMLInputElement>('label.secondary.file-picker-button input#har-file[type="file"]')!;
    expect(file.accept).toBe('.har,.json,.gz,application/json');
    expect(container.querySelector('#har-name')?.textContent).toBe('checkout.har');
    const picked = new File(['{}'], 'checkout.har');
    fireEvent.change(file, { target: { files: [picked] } });
    expect(choose).toHaveBeenCalledWith(picked);
    fireEvent.submit(container.querySelector('form#har-import')!);
    expect(submit).toHaveBeenCalled();
    expect(container.querySelector<HTMLButtonElement>('form#har-import button.primary[type="submit"]')?.disabled).toBe(false);
    expect(container.querySelector('p#har-report.report[role="status"]')?.textContent).toBe('18 exchanges added');
  });

  it('writes the candidates of each API with their ownership chip and a button named after the API', () => {
    const setFilter = vi.fn();
    const run = vi.fn();
    const base = viewModel().candidates!;
    const { container } = draw({ candidates: { ...base, setFilter, rows: [{ ...base.rows[0]!, open: { ...base.rows[0]!.open!, run } }, base.rows[1]!] } });
    const select = container.querySelector<HTMLSelectElement>('label.filter select#candidates-filter')!;
    expect([...select.options].map(option => [option.value, option.textContent])).toEqual([['mine', 'My APIs'], ['all', 'All APIs']]);
    fireEvent.change(select, { target: { value: 'all' } });
    expect(setFilter).toHaveBeenCalledWith('all');
    const [own, other] = [...container.querySelectorAll('ul#traffic-candidates.candidates li.candidate')];
    expect(own?.querySelector('.api-chip .protocol')?.textContent).toBe('REST');
    expect(own?.querySelector('.api-chip .api')?.textContent).toBe('Acme Payments API 1.0.0');
    expect(own?.querySelector('.count')?.textContent).toBe('12 candidates on 1 operation');
    expect(own?.querySelector('.ownership')).toBeNull();
    fireEvent.click(own!.querySelector('button.primary')!);
    expect(run).toHaveBeenCalled();
    expect(other?.querySelector('span.other.ownership[role="note"]')?.getAttribute('title')).toBe('belongs to other-team');
    const button = other?.querySelector<HTMLButtonElement>('button.primary')!;
    expect([button.disabled, button.title, button.getAttribute('aria-label'), button.textContent])
      .toEqual([true, 'belongs to other-team', 'Open the candidates of Other Team API 1.1.0', '[ui.sources.openCandidates]']);
  });

  it('lists the calls that were not read under the name of their API, with what the service must send, and no button without a candidate', () => {
    const base = viewModel().candidates!;
    const unread = {
      title: 'Calls of Claims Graph 1.0.0 not read',
      reasons: [{ key: 'no-request-body', text: '200 calls without a body' }, { key: 'batch', text: '1 call in a batch' }],
      correction: { text: 'Send both bodies.', address: 'https://docs.example/send-traffic', help: 'Send the traffic', newWindow: '(new window)' }
    };
    const row = { ...base.rows[0]!, unread, open: null };
    const view = draw({ candidates: { ...base, rows: [row] } });
    const list = view.getByRole('list', { name: 'Calls of Claims Graph 1.0.0 not read' });
    expect(within(list).getAllByRole('listitem').map(item => item.textContent)).toEqual(['200 calls without a body', '1 call in a batch']);
    expect(view.getByRole('heading', { level: 5, name: unread.title })).toBeTruthy();
    expect(view.getByText('Send both bodies.')).toBeTruthy();
    expect(view.getByRole('link', { name: 'Send the traffic (new window)' }).getAttribute('href')).toBe('https://docs.example/send-traffic');
    expect(view.queryByRole('button', { name: /Open the candidates/ })).toBeNull();
    view.unmount();

    const other = draw({ candidates: { ...base, rows: [{ ...row, unread: { ...unread, correction: null } }] } });
    expect(other.getByRole('list', { name: unread.title })).toBeTruthy();
    expect(other.queryByRole('link', { name: /Send the traffic/ })).toBeNull();
  });

  it('writes the empty message of the candidates, and nothing before they are read', () => {
    const base = viewModel().candidates!;
    expect(draw({ candidates: { ...base, rows: [], empty: 'No traffic yet' } }).container.querySelector('li.empty')?.textContent).toBe('No traffic yet');
    cleanup();
    const waiting = draw({ candidates: null });
    expect(waiting.container.querySelector('#candidates-filter, #traffic-candidates')).toBeNull();
    expect(waiting.container.querySelector('#traffic-listener h4:last-of-type')?.textContent).toBe('[ui.sources.candidates]');
  });

  it('writes the Collector configuration and its guardrail', () => {
    const { container } = draw();
    expect(container.querySelector('#collector-configuration.zone.card pre.configuration code')?.textContent).toBe('exporters:\n  otlphttp/foundry:');
    const guardrail = container.querySelector<HTMLInputElement>('label.guardrail input[type="checkbox"]')!;
    expect([guardrail.checked, guardrail.disabled]).toEqual([true, true]);
  });

  it('writes the repositories with the access of Foundry, and the empty row', () => {
    const { container } = draw();
    expect(container.querySelector('section#repositories.zone.card.repositories')?.getAttribute('aria-labelledby')).toBe('repositories-title');
    expect([...container.querySelectorAll('#repositories tr.repository')].map(row => [row.querySelector('.provider')?.textContent, row.querySelector('.access .granted')?.textContent, row.querySelector('code')?.textContent]))
      .toEqual([['GitHub', '✓ [ui.sources.repositories.readWrite]', 'acme/payments']]);
    cleanup();
    expect(draw({ repositories: [] }).container.querySelector('#repositories td.empty')?.getAttribute('colspan')).toBe('3');
    cleanup();
    expect(draw({ repositories: null }).container.querySelector('#repositories table')).toBeNull();
  });

  it('lets a reader open the candidates of the API they were given, and of no other', () => {
    const { candidates } = viewModel();
    const rows = candidates!.rows.map(row => ({ ...row, open: { ...row.open!, disabled: false } }));
    const view = render(<SourcesView viewModel={viewModel({ candidates: { ...candidates!, rows } })} contracts={null} patterns={null} />,
      { wrapper: readerGiven('Acme Payments API') });
    expect(view.getByRole('button', { name: 'Open the candidates of Acme Payments API 1.0.0' })).toHaveProperty('disabled', false);
    expect(view.getByRole('button', { name: 'Open the candidates of Other Team API 1.1.0' })).toHaveProperty('disabled', true);
  });
});
