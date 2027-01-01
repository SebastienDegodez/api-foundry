import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { readerGiven } from '../../testing/readerGiven';
import { PreviewView } from './PreviewView';
import type { PreviewViewModel } from './usePreviewViewModel';

const noop = () => {};

const viewModel = (overrides: Partial<PreviewViewModel> = {}): PreviewViewModel => ({
  label: key => `[${key}]`,
  status: 'ready',
  apiName: 'Acme Payments API',
  back: noop,
  delivery: { kind: 'approve', disabled: false, approve: noop },
  pullRequest: { text: 'Open PR on GitHub', disabled: false, open: noop },
  opened: null,
  refused: null,
  banner: null,
  replaces: null,
  chips: { proposedBy: 'schema.example v1', noAi: false },
  target: { value: 'github:acme/payments', options: [{ value: 'github:acme/payments', text: 'acme/payments' }], choose: noop, base: 'main', setBase: noop, disabled: false, branch: null },
  files: {
    heading: '2 files',
    rows: [
      { path: 'a.yaml', status: 'added', statusText: 'added', added: '+2', removed: '−0', pressed: true, select: noop },
      { path: 'b.yaml', status: 'modified', statusText: 'modified', added: '+1', removed: '−1', pressed: false, select: noop }
    ]
  },
  diff: { path: 'a.yaml', lines: [{ key: '0', kind: 'added', text: '+ operations:' }, { key: '1', kind: 'unchanged', text: '  keep' }] },
  changes: { heading: 'Why', rows: [{ key: '0', text: 'POST /payments · 201 created: Nominal', severity: 'breaking', severityText: '(breaking)' }] },
  description: { title: 'foundry: examples', body: 'Reviewed.', setTitle: noop, setBody: noop, save: noop, saving: false, disabled: false },
  checks: [{ key: 'operation-keys', outcome: 'passed', name: 'Operation keys', failing: [], flagging: [], outcomeText: 'passed', count: ' · 1 of 1' }],
  ...overrides
});

afterEach(cleanup);

describe('PreviewView', () => {
  it('writes the zones with their ids and classes', () => {
    const { container } = render(<PreviewView viewModel={viewModel()} />);
    expect(container.querySelector('section#preview.preview')?.getAttribute('aria-labelledby')).toBe('preview-heading');
    expect(container.querySelector('h2#preview-heading')?.textContent).toBe('[ui.preview]');
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('[ui.tab.review] / [ui.preview.proposed]');
    expect(container.querySelector('#preview-pull-request.primary')?.textContent).toBe('Open PR on GitHub');
    expect(container.querySelector('.chips .chip code')?.textContent).toBe('schema.example v1');
    expect(container.querySelector('.chip.decision')?.textContent).toBe('[ui.preview.decision]');
    expect(container.querySelector('.chips.target #pull-request-target')).not.toBeNull();
    expect(container.querySelector('.chips.target #pull-request-base')).not.toBeNull();
    expect(container.querySelectorAll('#preview-files li button.file')).toHaveLength(2);
    expect(container.querySelector('#preview-files li button.file[aria-pressed="true"] .status.added')?.textContent).toBe('added');
    expect(container.querySelector('#preview-files .added-count')?.textContent).toBe('+2');
    expect(container.querySelector('#preview-files .removed-count')?.textContent).toBe('−0');
    expect(container.querySelector('#preview-diff-heading code')?.textContent).toBe('a.yaml');
    expect([...container.querySelectorAll('#preview-diff div')].map(line => [line.className, line.textContent])).toEqual([['added', '+ operations:'], ['unchanged', '  keep']]);
    expect(container.querySelector('#preview-changes .severity.breaking')?.textContent).toBe('(breaking)');
    expect((container.querySelector('#preview-title') as HTMLInputElement).value).toBe('foundry: examples');
    expect((container.querySelector('#preview-body') as HTMLTextAreaElement).value).toBe('Reviewed.');
    expect(container.querySelector('#preview-save')?.textContent).toBe('[ui.preview.save]');
    expect(container.querySelector('table#preview-checks tbody tr.passed .outcome')?.textContent).toBe('passed · 1 of 1');
    expect(container.querySelector('.hint')?.textContent).toBe('[ui.preview.sameInCli]');
  });

  it('shows the heading and the actions alone, not busy, when the first reading failed, busy while it is read', () => {
    const failed = render(<PreviewView viewModel={viewModel({ status: 'failed' })} />);
    expect(failed.container.querySelector('#preview-heading')).not.toBeNull();
    expect(failed.container.querySelector('#preview-files')).toBeNull();
    expect(failed.container.querySelector('section#preview')?.getAttribute('aria-busy')).toBeNull();
    cleanup();
    const loading = render(<PreviewView viewModel={viewModel({ status: 'loading' })} />);
    expect(loading.container.querySelector('section#preview')?.getAttribute('aria-busy')).toBe('true');
    expect(loading.container.querySelector('#preview-files')).toBeNull();
  });

  it('goes back from the crumb and from « Back », selects a file and saves the description', () => {
    const back = vi.fn();
    const select = vi.fn();
    const save = vi.fn();
    const { container } = render(<PreviewView viewModel={viewModel({
      back, description: { ...viewModel().description, save },
      files: { heading: '1', rows: [{ path: 'b.yaml', status: 'modified', statusText: 'm', added: '+1', removed: '−1', pressed: false, select }] }
    })} />);
    fireEvent.click(container.querySelector('.crumbs .link') as HTMLElement);
    fireEvent.click(container.querySelector('.zone-header .actions button') as HTMLElement);
    expect(back).toHaveBeenCalledTimes(2);
    fireEvent.click(container.querySelector('#preview-files .file') as HTMLElement);
    expect(select).toHaveBeenCalledTimes(1);
    fireEvent.click(container.querySelector('#preview-save') as HTMLElement);
    expect(save).toHaveBeenCalledTimes(1);
  });

  it('types into the title, the body and the base branch through the ViewModel', () => {
    const setTitle = vi.fn();
    const setBody = vi.fn();
    const setBase = vi.fn();
    const choose = vi.fn();
    const base = viewModel();
    const { container } = render(<PreviewView viewModel={viewModel({
      description: { ...base.description, setTitle, setBody },
      target: { ...base.target!, options: [...base.target!.options, { value: 'azure-devops:contoso/order', text: 'contoso/order' }], setBase, choose }
    })} />);
    fireEvent.change(container.querySelector('#preview-title') as HTMLElement, { target: { value: 'new title' } });
    fireEvent.change(container.querySelector('#preview-body') as HTMLElement, { target: { value: 'new body' } });
    fireEvent.change(container.querySelector('#pull-request-base') as HTMLElement, { target: { value: 'develop' } });
    fireEvent.change(container.querySelector('#pull-request-target') as HTMLElement, { target: { value: 'azure-devops:contoso/order' } });
    expect([setTitle.mock.calls, setBody.mock.calls, setBase.mock.calls, choose.mock.calls])
      .toEqual([[['new title']], [['new body']], [['develop']], [['azure-devops:contoso/order']]]);
  });

  it('opens the pull request from its button, disabled while it cannot open', () => {
    const open = vi.fn();
    const view = render(<PreviewView viewModel={viewModel({ pullRequest: { text: 'Open PR', disabled: false, open } })} />);
    fireEvent.click(view.container.querySelector('#preview-pull-request') as HTMLElement);
    expect(open).toHaveBeenCalledTimes(1);
    view.rerender(<PreviewView viewModel={viewModel({ pullRequest: { text: 'Open PR', disabled: true, open } })} />);
    expect((view.container.querySelector('#preview-pull-request') as HTMLButtonElement).disabled).toBe(true);
  });

  it('shows the pull request opened with its link and branch, and locks the target', () => {
    const base = viewModel();
    const { container } = render(<PreviewView viewModel={viewModel({
      opened: { address: 'https://github.com/acme/payments/pull/7' },
      target: { ...base.target!, disabled: true, branch: 'foundry/examples-p1' }
    })} />);
    const opened = container.querySelector('#pull-request-opened');
    expect(opened?.getAttribute('role')).toBe('status');
    expect(opened?.querySelector('a')?.getAttribute('href')).toBe('https://github.com/acme/payments/pull/7');
    expect(opened?.querySelector('a')?.getAttribute('rel')).toBe('noopener');
    expect((container.querySelector('#pull-request-target') as HTMLSelectElement).disabled).toBe(true);
    expect((container.querySelector('#pull-request-base') as HTMLInputElement).disabled).toBe(true);
    expect(container.querySelector('.chip.branch code')?.textContent).toBe('foundry/examples-p1');
  });

  it('says before the button that opens the pull request which file it replaces', () => {
    const { getByText, getByRole } = render(<PreviewView viewModel={viewModel({ replaces: 'It replaces refund.metadata.yaml' })} />);
    const warning = getByText('It replaces refund.metadata.yaml');
    expect(warning.compareDocumentPosition(getByRole('button', { name: 'Open PR on GitHub' })) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('shows a refusal next to the button, as an alert', () => {
    const { container } = render(<PreviewView viewModel={viewModel({ refused: 'The forge refused' })} />);
    expect(container.querySelector('#pull-request-refused.refused')?.getAttribute('role')).toBe('alert');
  });

  it('writes why the pull request is not offered, with the id and class of each case', () => {
    const view = render(<PreviewView viewModel={viewModel({ banner: { id: 'pull-request-blocked', reason: 'blocked', alert: false, text: 'blocked' } })} />);
    expect(view.container.querySelector('#pull-request-blocked.blocked')?.getAttribute('role')).toBeNull();
    view.rerender(<PreviewView viewModel={viewModel({ banner: { id: 'pull-request-unavailable-preview', reason: 'refused', alert: true, text: 'refused' } })} />);
    expect(view.container.querySelector('#pull-request-unavailable-preview.refused')?.getAttribute('role')).toBe('alert');
    view.rerender(<PreviewView viewModel={viewModel({ banner: { id: 'pull-request-unavailable-preview', reason: 'unavailable', alert: false, text: 'none' } })} />);
    expect(view.container.querySelector('#pull-request-unavailable-preview')?.className).toBe('hint');
  });

  it('offers the download of the archive once approved, in place of Approve, to be fetched with the session', () => {
    const approve = vi.fn();
    const view = render(<PreviewView viewModel={viewModel({ delivery: { kind: 'approve', disabled: false, approve } })} />);
    fireEvent.click(view.getByText('[ui.approve]'));
    expect(approve).toHaveBeenCalledTimes(1);
    view.rerender(<PreviewView viewModel={viewModel({ delivery: { kind: 'download', href: '/archive' } })} />);
    expect(view.queryByText('[ui.approve]')).toBeNull();
    const link = view.container.querySelector('a.secondary');
    expect(link?.getAttribute('href')).toBe('/archive');
    expect(link?.hasAttribute('data-download')).toBe(true);
  });

  it('writes the findings of a check apart: failing, then flagging', () => {
    const { container } = render(<PreviewView viewModel={viewModel({
      checks: [{ key: 'c', outcome: 'failed', name: 'No secret', failing: ['a.yaml: secret'], flagging: ['a.yaml: credential'], outcomeText: 'failed', count: null }]
    })} />);
    expect(container.querySelector('tr.failed .finding.failed')?.textContent).toBe('a.yaml: secret');
    expect(container.querySelector('tr.failed .finding.flagged')?.textContent).toBe('a.yaml: credential');
    expect(container.querySelector('.count')).toBeNull();
  });

  it('shows no chip of target without a repository, and the « no AI » chip when asked', () => {
    const { container } = render(<PreviewView viewModel={viewModel({ target: null, chips: { proposedBy: '—', noAi: true } })} />);
    expect(container.querySelector('.chips.target')).toBeNull();
    expect([...container.querySelectorAll('.chips .chip')].map(chip => chip.textContent)).toContain('[ui.preview.noAi]');
  });
  it('keeps Save disabled while the description is saved or the pull request opens', () => {
    const description = { title: 't', body: 'b', setTitle: noop, setBody: noop, save: noop, saving: false, disabled: true };
    const { container } = render(<PreviewView viewModel={viewModel({ description })} />);
    expect(container.querySelector<HTMLButtonElement>('#preview-save')?.disabled).toBe(true);
  });

  it.each([['the API they were given', 'Acme Payments API', false], ['another API', 'Order API', true]])('lets a reader deliver %s, or not', (_, given, disabled) => {
    const view = render(<PreviewView viewModel={viewModel()} />, { wrapper: readerGiven(given) });
    for (const name of ['[ui.approve]', 'Open PR on GitHub', '[ui.preview.save]']) {
      expect(view.getByRole('button', { name })).toHaveProperty('disabled', disabled);
    }
  });
});
