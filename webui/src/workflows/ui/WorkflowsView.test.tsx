import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { readerGiven } from '../../testing/readerGiven';
import { WorkflowsView } from './WorkflowsView';
import type { BuiltPreview, WorkflowsViewModel } from './useWorkflowsViewModel';

const noop = () => {};

const preview = (overrides: Partial<BuiltPreview> = {}): BuiltPreview => ({
  expanded: false, toggle: noop, download: { disabled: true, run: noop }, shown: null, ...overrides
});

const viewModel = (overrides: Partial<WorkflowsViewModel> = {}): WorkflowsViewModel => ({
  label: key => `[${key}]`,
  ways: [
    { key: 'gherkin', id: 'build-from-gherkin', recommended: false, text: 'Gherkin', expanded: false, disabled: false, toggle: noop },
    { key: 'arazzo', id: 'complete-arazzo', recommended: false, text: 'Arazzo', expanded: false, disabled: false, toggle: noop },
    { key: 'traffic', id: 'build-from-traffic', recommended: true, text: 'Traffic', expanded: false, disabled: false, toggle: noop }
  ],
  gherkin: null, arazzo: null, traffic: null, documents: [], unread: [], detail: null,
  correlation: {
    placeholder: 'x-correlation-id', header: { value: 'x-correlation-id', disabled: false, set: noop },
    traceFallback: { checked: true, disabled: false, set: noop }
  },
  ...overrides
});

const row = (overrides: Partial<WorkflowsViewModel['documents'][number]> = {}) => ({
  workflowId: 'pay', selected: true, scenario: 'features/order.feature#pay', name: 'Pay an order', builtFrom: 'Gherkin · order.feature', steps: 2,
  status: 'valid', statusText: 'Valid', choose: noop, ...overrides
});

const detail = (overrides: Partial<NonNullable<WorkflowsViewModel['detail']>> = {}): NonNullable<WorkflowsViewModel['detail']> => ({
  title: 'Pay an order', validated: true, needsReview: false, variants: [],
  steps: [
    { position: 1, text: 'Claire creates an order', flag: '', method: 'POST', path: '/orders', example: 'createOrder · example: created', outputs: ['$response.body#/id → orderId'], inputs: [], criteria: 'Criteria: 201' },
    { position: 2, text: 'Claire cancels', flag: 'NoOperation', flagText: 'No operation: DELETE /orders' }
  ],
  outcome: { kind: 'built', preview: preview() }, ...overrides
});

const draw = (overrides: Partial<WorkflowsViewModel> = {}) => render(<WorkflowsView viewModel={viewModel(overrides)} />);

afterEach(cleanup);

describe('WorkflowsView', () => {
  it('writes the heading, the three ways with their state, the empty table and the correlation of the traffic', () => {
    const { container } = draw({ ways: viewModel().ways.map((way, index) => ({ ...way, expanded: index === 1, disabled: index === 2 })) });
    expect(container.querySelector('section#workflows.workflows')?.getAttribute('aria-label')).toBe('[ui.tab.workflows]');
    expect(container.querySelector('header.zone.heading h2')?.textContent).toBe('[ui.workflows.title]');
    expect([...container.querySelectorAll('.ways button')].map(button => [button.id, button.className, button.getAttribute('aria-expanded'), (button as HTMLButtonElement).disabled]))
      .toEqual([['build-from-gherkin', 'secondary', 'false', false], ['complete-arazzo', 'secondary', 'true', false], ['build-from-traffic', 'primary', 'false', true]]);
    expect(container.querySelector('#workflow-documents .intro')?.textContent).toBe('[ui.workflows.none]');
    expect(container.querySelector('#workflow-detail')).toBeNull();
    expect((container.querySelector('#correlation-header') as HTMLInputElement).placeholder).toBe('x-correlation-id');
    expect((container.querySelector('#trace-fallback') as HTMLInputElement).checked).toBe(true);
  });

  it('calls the ViewModel with what is typed in the correlation and what a way is toggled by', () => {
    const toggle = vi.fn();
    const set = vi.fn();
    const fallback = vi.fn();
    const { container } = draw({
      ways: viewModel().ways.map(way => ({ ...way, toggle })),
      correlation: { placeholder: 'x', header: { value: '', disabled: false, set }, traceFallback: { checked: true, disabled: false, set: fallback } }
    });
    fireEvent.click(container.querySelector('#complete-arazzo')!);
    fireEvent.change(container.querySelector('#correlation-header')!, { target: { value: 'x-request-id' } });
    fireEvent.click(container.querySelector('#trace-fallback')!);
    expect([toggle.mock.calls.length, set.mock.calls[0], fallback.mock.calls[0]]).toEqual([1, ['x-request-id'], [false]]);
  });

  it('writes the Gherkin way with its two files and gives them to the ViewModel, the build disabled as it says', () => {
    const contract = vi.fn();
    const features = vi.fn();
    const { container } = draw({ gherkin: { contract: { disabled: false, choose: contract }, features: { disabled: true, choose: features }, build: { disabled: true, run: noop } } });
    expect(container.querySelector('#gherkin-sources')?.getAttribute('aria-labelledby')).toBe('gherkin-sources-title');
    const file = new File(['openapi'], 'order-api.yaml');
    const feature = new File(['Feature'], 'order.feature');
    fireEvent.change(container.querySelector('#workflow-contract')!, { target: { files: [file] } });
    expect(contract).toHaveBeenCalledWith(file);
    expect((container.querySelector('#workflow-features') as HTMLInputElement).disabled).toBe(true);
    expect((container.querySelector('#workflow-features') as HTMLInputElement).multiple).toBe(true);
    expect(features).not.toHaveBeenCalled();
    expect(feature.name).toBe('order.feature');
    expect((container.querySelector('#build-workflows') as HTMLButtonElement).disabled).toBe(true);
  });

  it('writes the Arazzo way and the traffic way, each with its files and its button', () => {
    const run = vi.fn();
    const document = vi.fn();
    const { container } = draw({
      arazzo: { contract: { disabled: false, choose: noop }, document: { disabled: false, choose: document }, complete: { disabled: false, run } },
      traffic: { contract: { disabled: false, choose: noop }, build: { disabled: false, run } }
    });
    const arazzo = new File(['arazzo'], 'place.arazzo.yaml');
    fireEvent.change(container.querySelector('#arazzo-document')!, { target: { files: [arazzo] } });
    fireEvent.click(container.querySelector('#complete-examples')!);
    fireEvent.click(container.querySelector('#build-traffic-workflows')!);
    expect(document).toHaveBeenCalledWith(arazzo);
    expect(run).toHaveBeenCalledTimes(2);
    expect(container.querySelector('#traffic-contract')).not.toBeNull();
  });

  it('lists the documents with their data attributes, the selected one and the lines not read', () => {
    const choose = vi.fn();
    const { container } = draw({
      documents: [row({ key: 'traffic:pay', choose }), row({ workflowId: 'cancel', selected: false, status: 'not-built', statusText: 'Not built' })], unread: ['3 calls not read']
    });
    const rows = [...container.querySelectorAll('#workflow-documents tbody tr')];
    expect(rows.map(each => [each.getAttribute('data-workflow'), each.getAttribute('data-scenario'), each.getAttribute('aria-current')]))
      .toEqual([['pay', 'features/order.feature#pay', 'true'], ['cancel', 'features/order.feature#pay', null]]);
    expect(rows[0]!.querySelector('.document .badge')?.textContent).toBe('ARAZZO');
    expect(rows[0]!.querySelector('.selected')?.textContent).toBe('[ui.workflows.selected]');
    expect(rows[1]!.querySelector('.selected')).toBeNull();
    expect([rows[1]!.querySelector('.built-from')?.textContent, rows[1]!.querySelector('td.status')?.className]).toEqual(['Gherkin · order.feature', 'status not-built']);
    fireEvent.click(rows[0]!.querySelector('button.document')!);
    expect(choose).toHaveBeenCalledOnce();
    expect(container.querySelector('#workflow-documents .unread')?.textContent).toBe('3 calls not read');
  });

  it('writes the detail of a workflow: its chips, a step with its operation and one flagged with why, its variants', () => {
    const { container } = draw({ documents: [row()], detail: detail({ needsReview: true, variants: ['POST /orders → GET /orders · 4 sessions'] }) });
    expect(container.querySelector('#workflow-detail h3')?.textContent).toBe('Pay an order');
    expect([...container.querySelectorAll('#workflow-detail .chips .chip')].map(chip => chip.id || chip.className)).toEqual(['structure-validated', 'chip warning', 'needs-review']);
    const [first, second] = [...container.querySelectorAll('ol.steps li')];
    expect(first!.querySelector('code.operation')?.textContent).toBe('POST /orders');
    expect(first!.querySelector('.example')?.textContent).toBe('createOrder · example: created');
    expect(first!.querySelector('code.output')?.textContent).toBe('$response.body#/id → orderId');
    expect(first!.querySelector('.criteria')?.textContent).toBe('Criteria: 201');
    expect(second!.className).toBe('step flagged');
    expect(second!.querySelector('.flag')?.getAttribute('data-flag')).toBe('NoOperation');
    expect(second!.querySelector('.flag')?.textContent).toBe('! No operation: DELETE /orders');
    expect(container.querySelector('#workflow-variants li')?.textContent).toBe('POST /orders → GET /orders · 4 sessions');
  });

  it('writes the steps of an existing Arazzo with their reuse and their values, and its review or nothing new', () => {
    const run = vi.fn();
    const steps = [{ position: 1, text: 'createOrder', flag: '', method: 'POST', path: '/orders', example: 'e', reuse: 'designed', reuseText: 'New', values: ['orderId = 7 from createOrder'] }];
    const reviewed = draw({ documents: [row()], detail: detail({ validated: false, steps, outcome: { kind: 'completion', review: { run } } }) });
    expect(reviewed.container.querySelector('.example .chip.reuse.designed')?.textContent).toBe('New');
    expect(reviewed.container.querySelector('p.value')?.textContent).toBe('orderId = 7 from createOrder');
    expect(reviewed.container.querySelector('#structure-validated')).toBeNull();
    fireEvent.click(reviewed.container.querySelector('#review-arazzo-examples')!);
    expect(run).toHaveBeenCalledOnce();
    cleanup();
    const nothing = draw({ documents: [row()], detail: detail({ steps, outcome: { kind: 'completion', review: null } }) });
    expect(nothing.container.querySelector('#nothing-new')?.textContent).toBe('[ui.workflows.arazzo.nothingNew]');
    expect(nothing.container.querySelector('#review-arazzo-examples')).toBeNull();
  });

  it('says a workflow is not built', () => {
    const { container } = draw({ documents: [row()], detail: detail({ outcome: { kind: 'not-built' } }) });
    expect(container.querySelector('#workflow-detail p.status.not-built')?.textContent).toBe('[ui.workflows.notBuilt]');
    expect(container.querySelector('#preview-workflow')).toBeNull();
  });

  it('writes the preview of a workflow: the checks, the document and the links proposed with their diff and their download', () => {
    const toggle = vi.fn();
    const download = vi.fn();
    const downloadLinks = vi.fn();
    const shown = {
      title: 'File pay.arazzo.yaml', document: 'arazzo: 1.0.1',
      checks: [{ check: 'arazzo-1.1', name: 'Arazzo valid', outcome: 'passed', result: 'Passed' }],
      links: {
        title: 'Links of order-api.yaml', file: 'order-api.yaml', added: 1, removed: 0, digest: 'd', links: ['POST /orders → getOrder'], refused: ['GET /x → y'],
        hunks: [{ header: '@@ -1 +1,2 @@', lines: [{ kind: 'unchanged', text: '  a' }, { kind: 'added', text: '+ links:' }] }],
        download: { disabled: false, run: downloadLinks }
      }
    };
    const { container } = draw({ documents: [row()], detail: detail({ outcome: { kind: 'built', preview: preview({ expanded: true, toggle, download: { disabled: false, run: download }, shown }) } }) });
    expect(container.querySelector('#preview-workflow')?.getAttribute('aria-expanded')).toBe('true');
    fireEvent.click(container.querySelector('#preview-workflow')!);
    fireEvent.click(container.querySelector('#download-workflow')!);
    fireEvent.click(container.querySelector('#download-contract-links')!);
    expect([toggle.mock.calls.length, download.mock.calls.length, downloadLinks.mock.calls.length]).toEqual([1, 1, 1]);
    expect(container.querySelector('#workflow-preview-title')?.textContent).toBe('File pay.arazzo.yaml');
    expect(container.querySelector('#workflow-checks tr[data-check="arazzo-1.1"] .outcome.passed')?.textContent).toBe('Passed');
    expect(container.querySelector('pre#workflow-document')?.textContent).toBe('arazzo: 1.0.1');
    expect(container.querySelector('#contract-links-title')?.textContent).toContain('Links of order-api.yaml');
    expect(container.querySelector('.added-count')?.textContent).toBe('+1');
    expect(container.querySelector('.removed-count')?.textContent).toBe('−0');
    expect(container.querySelector('#contract-links-added li')?.textContent).toBe('POST /orders → getOrder');
    expect(container.querySelector('#contract-links-refused li')?.textContent).toBe('GET /x → y');
    expect([...container.querySelectorAll('#contract-links-diff > div')].map(line => line.className)).toEqual(['hunk', 'unchanged', 'added']);
  });

  it('writes no links section, no diff and no refused list when the contract gets no link', () => {
    const shown = { title: 'File', document: 'x', checks: [], links: null };
    const { container } = draw({ documents: [row()], detail: detail({ outcome: { kind: 'built', preview: preview({ expanded: true, shown }) } }) });
    expect(container.querySelector('#workflow-preview')).not.toBeNull();
    expect(container.querySelector('#contract-links')).toBeNull();
  });

  it.each([['given an API', ['Order API'], false], ['given none', [], true]])('lets a reader %s complete the examples of an Arazzo document, or not', (_, given, disabled) => {
    const file = { disabled: false, choose: noop };
    const view = render(<WorkflowsView viewModel={viewModel({ arazzo: { contract: file, document: file, complete: { disabled: false, run: noop } } })} />,
      { wrapper: readerGiven(...given) });
    expect(view.getByRole('button', { name: '[ui.workflows.arazzo.complete]' })).toHaveProperty('disabled', disabled);
  });
});
