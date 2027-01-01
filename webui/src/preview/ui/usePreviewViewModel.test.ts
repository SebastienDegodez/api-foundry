import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type DeliveryPreview, type PullRequestDescription, type Repository, type ReviewedProposal } from '../../shared/kernel/foundry';
import { aPreview, aProposal, anItem, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { usePreviewViewModel, type PreviewViewModelInput } from './usePreviewViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.review.pullRequest.open': 'Open PR on {0}',
  'ui.review.pullRequest.noAccepted': 'Accept an example first',
  'ui.review.pullRequest.noRepository': 'No repository',
  'ui.preview.blocked': 'Not opened while a check fails: {0}',
  'ui.preview.files': '{0} files',
  'ui.preview.why': 'Why',
  'ui.preview.change': '{0} · {1}: {2}',
  'ui.preview.file.added': 'added',
  'ui.preview.file.modified': 'modified',
  'ui.preview.file.replaced': 'added or replaced',
  'ui.preview.replaces': '{0} is replaced',
  'ui.preview.severity.BREAKING': 'breaking',
  'ui.preview.severity.COMPATIBLE': 'compatible',
  'ui.preview.outcome.passed': 'passed',
  'ui.preview.outcome.failed': 'failed',
  'ui.preview.ofCount': '{0} of {1}',
  'ui.technique.nominal': 'Nominal',
  'ui.refusal.NotYours': 'Not yours: {0}'
};
const repositories: Repository[] = [{ forge: 'github', name: 'acme/payments' }, { forge: 'azure-devops', name: 'contoso/Payments/order-api' }];
const accepted = (proposalId = 'p1', overrides: Partial<ReviewedProposal> = {}) =>
  aProposal({ proposalId, items: [anItem({ decision: 'accepted' }), anItem({ operation: 'GET /payments', itemName: '200 ok' })], ...overrides });
const description = (title: string, body: string): PullRequestDescription => ({ language: 'en', title, body, edited: false });

// A promise the test settles when it wants, to make an answer arrive late or out of order.
function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<PreviewViewModelInput> = {}) {
  const onBack = vi.fn();
  const onChanged = vi.fn();
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ proposal: async id => accepted(id), ...overrides });
  const hook = renderHook((props: Partial<PreviewViewModelInput>) => usePreviewViewModel({
    api, labels, proposalId: 'p1', repositories, repositoriesRefused: null, onBack, onChanged, onRefusal, ...input, ...props
  }), { initialProps: {} });
  return { ...hook, api, onBack, onChanged, onRefusal };
}

const ready = (hook: ReturnType<typeof setup>) => waitFor(() => expect(hook.result.current.status).toBe('ready'));

describe('usePreviewViewModel', () => {
  it('reads the preview, the description and the proposal, then shows files, changes and checks', async () => {
    const hook = setup({
      deliveryPreview: async () => aPreview({
        files: [{ path: 'a.yaml', addedLines: 1, removedLines: 0, diff: [{ kind: 'added', text: 'one' }] },
          { path: 'b.yaml', addedLines: 1, removedLines: 2, diff: [{ kind: 'unchanged', text: 'two' }, { kind: 'removed', text: 'three' }] }],
        changes: [{ operation: 'POST /payments', itemName: '201 created', reason: 'nominal', algorithm: null, severity: 'BREAKING' },
          { operation: 'POST /payments', itemName: '400 invalid', reason: 'nominal', algorithm: 'schema.example v1', severity: 'COMPATIBLE' }],
        checks: { deliverable: true, checks: [
          { check: 'operation-keys', name: 'Operation keys', outcome: 'passed', findings: [] },
          { check: 'ai-file-flagged', name: 'AI files', outcome: 'flagged', findings: [] }] }
      })
    });
    expect(hook.result.current.status).toBe('loading');
    await ready(hook);
    const vm = hook.result.current;
    expect(vm.files.heading).toBe('2 files');
    expect(vm.files.rows.map(row => [row.path, row.status, row.statusText, row.added, row.removed, row.pressed])).toEqual([
      ['a.yaml', 'added', 'added', '+1', '−0', true], ['b.yaml', 'modified', 'modified', '+1', '−2', false]]);
    expect(vm.diff).toEqual({ path: 'a.yaml', lines: [{ key: '0', kind: 'added', text: '+ one' }] });
    expect(vm.changes.rows).toEqual([
      { key: '0', text: 'POST /payments · 201 created: Nominal', severity: 'breaking', severityText: '(breaking)' },
      { key: '1', text: 'POST /payments · 400 invalid: Nominal, schema.example v1', severity: 'compatible', severityText: '(compatible)' }]);
    expect(vm.checks).toEqual([
      { key: 'operation-keys', outcome: 'passed', name: 'Operation keys', failing: [], flagging: [], outcomeText: 'passed', count: ' · 1 of 1' },
      { key: 'ai-file-flagged', outcome: 'flagged', name: 'AI files', failing: [], flagging: [], outcomeText: 'ui.preview.outcome.flagged', count: null }]);
    expect(vm.chips).toEqual({ proposedBy: 'Nominal · schema.example v1', noAi: true });
    expect(vm.description).toMatchObject({ title: 'foundry: examples', body: 'Reviewed.' });
    expect(hook.onChanged).toHaveBeenCalledWith(1);
    act(() => vm.files.rows[1]?.select());
    expect(hook.result.current.diff.path).toBe('b.yaml');
    expect(hook.result.current.diff.lines.map(line => line.text)).toEqual(['  two', '- three']);
  });

  it('warns that the file of dispatchers replaces the one the repository may hold, and marks it so; no other file does', async () => {
    const file = (path: string) => ({ path, addedLines: 1, removedLines: 0, diff: [{ kind: 'added' as const, text: 'one' }] });
    const hook = setup({ deliveryPreview: async () => aPreview({ files: [file('examples/refund.examples.yaml'), file('examples/refund.metadata.yaml')] }) });
    expect(hook.result.current.replaces).toBeNull();
    await ready(hook);
    expect(hook.result.current.replaces).toBe('examples/refund.metadata.yaml is replaced');
    expect(hook.result.current.files.rows.map(row => row.statusText)).toEqual(['added', 'added or replaced']);

    const examples = setup({ deliveryPreview: async () => aPreview({ files: [file('examples/refund.examples.yaml')] }) });
    await ready(examples);
    expect(examples.result.current.replaces).toBeNull();
  });

  it('shows the screen without its content, not busy, and the refusal, when the first reading fails', async () => {
    const hook = setup({ deliveryPreview: async () => { throw new FoundryRefusal('Not yours', 'NotYours', ['p1']); } });
    await waitFor(() => expect(hook.result.current.status).toBe('failed'));
    expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Not yours', reason: 'NotYours', parameters: ['p1'] });
    expect(hook.result.current.pullRequest.disabled).toBe(true);
    expect(hook.result.current.files.rows).toEqual([]);
  });

  it('offers the pull request once an example is accepted and the checks pass, onto the first repository', async () => {
    const hook = setup();
    await ready(hook);
    expect(hook.result.current.pullRequest).toMatchObject({ text: 'Open PR on GitHub', disabled: false });
    expect(hook.result.current.banner).toBeNull();
    expect(hook.result.current.target).toMatchObject({ value: 'github:acme/payments', base: 'main', disabled: false, branch: null });
    expect(hook.result.current.target?.options).toEqual([
      { value: 'github:acme/payments', text: 'acme/payments' }, { value: 'azure-devops:contoso/Payments/order-api', text: 'contoso/Payments/order-api' }]);
  });

  it('names the forge of the repository the person picks', async () => {
    const hook = setup();
    await ready(hook);
    act(() => hook.result.current.target?.choose('azure-devops:contoso/Payments/order-api'));
    expect(hook.result.current.pullRequest.text).toBe('Open PR on Azure DevOps');
  });

  it('stays closed and says why: no accepted example, no repository, a failing check, a refusal of the team folder', async () => {
    const none = setup({ proposal: async () => aProposal({ proposalId: 'p1', items: [anItem()] }) });
    await ready(none);
    expect(none.result.current.pullRequest.disabled).toBe(true);
    expect(none.result.current.banner).toEqual({ id: 'pull-request-unavailable-preview', reason: 'unavailable', alert: false, text: 'Accept an example first' });

    const empty = setup({}, { repositories: [] });
    await ready(empty);
    expect(empty.result.current.banner?.text).toBe('No repository');
    expect(empty.result.current.target).toBeNull();

    const failing = setup({
      deliveryPreview: async () => aPreview({ checks: { deliverable: false, checks: [
        { check: 'operation-keys', name: 'Operation keys', outcome: 'failed', findings: [] },
        { check: 'no-secret', name: 'No secret', outcome: 'failed', findings: [] }] } })
    });
    await ready(failing);
    expect(failing.result.current.pullRequest.disabled).toBe(true);
    expect(failing.result.current.banner).toEqual({ id: 'pull-request-blocked', reason: 'blocked', alert: false, text: 'Not opened while a check fails: Operation keys · No secret' });

    const refused = setup({}, { repositories: [], repositoriesRefused: { message: 'Not yours', reason: 'NotYours', parameters: ['git'] } });
    await ready(refused);
    expect(refused.result.current.pullRequest.disabled).toBe(true);
    expect(refused.result.current.banner).toEqual({ id: 'pull-request-unavailable-preview', reason: 'refused', alert: true, text: 'Not yours: git' });
  });

  it('stays closed while the repositories are not known yet', async () => {
    const hook = setup({}, { repositories: null });
    await ready(hook);
    expect(hook.result.current.pullRequest.disabled).toBe(true);
    expect(hook.result.current.banner).toBeNull();
  });

  describe('the description', () => {
    it('saves the title and body typed, which Foundry then holds', async () => {
      const edit = vi.fn(async (_id: string, text: { title: string; body: string }) => ({ ...description(text.title, text.body), edited: true }));
      const hook = setup({ editPullRequestDescription: edit });
      await ready(hook);
      act(() => { hook.result.current.description.setTitle('foundry: new'); hook.result.current.description.setBody('Reviewed by Lina.'); });
      act(() => hook.result.current.description.save());
      await waitFor(() => expect(hook.result.current.description.saving).toBe(false));
      expect(edit).toHaveBeenCalledWith('p1', { title: 'foundry: new', body: 'Reviewed by Lina.' });
      expect(hook.result.current.description).toMatchObject({ title: 'foundry: new', body: 'Reviewed by Lina.' });
      expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
    });

    it('shows a refusal of the save and keeps what was typed', async () => {
      const hook = setup({ editPullRequestDescription: async () => { throw new FoundryRefusal('Closed', 'NotYours', ['x']); } });
      await ready(hook);
      act(() => hook.result.current.description.setTitle('typed'));
      act(() => hook.result.current.description.save());
      await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Closed', reason: 'NotYours', parameters: ['x'] }));
      expect(hook.result.current.description.title).toBe('typed');
      expect(hook.result.current.description.saving).toBe(false);
    });

    it('never overwrites what was typed while the save was in flight', async () => {
      const answer = deferred<PullRequestDescription>();
      const hook = setup({ editPullRequestDescription: () => answer.promise });
      await ready(hook);
      act(() => hook.result.current.description.setTitle('first'));
      act(() => hook.result.current.description.save());
      act(() => hook.result.current.description.setTitle('first, then more'));
      await act(async () => answer.resolve(description('first', 'Reviewed.')));
      expect(hook.result.current.description.title).toBe('first, then more');
    });

    it('sends the save once while it is in flight', async () => {
      const answer = deferred<PullRequestDescription>();
      const edit = vi.fn(() => answer.promise);
      const hook = setup({ editPullRequestDescription: edit });
      await ready(hook);
      act(() => hook.result.current.description.save());
      act(() => hook.result.current.description.save());
      expect(edit).toHaveBeenCalledTimes(1);
      await act(async () => answer.resolve(description('foundry: examples', 'Reviewed.')));
    });

    it('drops the answer of a save when the screen moved to another proposal', async () => {
      const answer = deferred<PullRequestDescription>();
      const hook = setup({
        editPullRequestDescription: () => answer.promise,
        pullRequestDescription: async id => description(`title of ${id}`, `body of ${id}`)
      });
      await ready(hook);
      act(() => hook.result.current.description.save());
      hook.rerender({ proposalId: 'p2' });
      await waitFor(() => expect(hook.result.current.description.title).toBe('title of p2'));
      await act(async () => answer.resolve(description('old', 'old body')));
      expect(hook.result.current.description).toMatchObject({ title: 'title of p2', body: 'body of p2', saving: false });
    });
  });

  describe('opening the pull request', () => {
    it('opens it onto the repository and base branch picked, then reads the proposal again', async () => {
      const open = vi.fn(async () => ({ address: 'https://dev.azure.com/contoso/pr/7', branch: 'foundry/examples-p1' }));
      let reads = 0;
      const hook = setup({
        openPullRequest: open,
        proposal: async id => (reads++ === 0 ? accepted(id) : accepted(id, { approved: true }))
      });
      await ready(hook);
      act(() => { hook.result.current.target?.choose('azure-devops:contoso/Payments/order-api'); hook.result.current.target?.setBase('develop'); });
      act(() => hook.result.current.pullRequest.open());
      await waitFor(() => expect(hook.result.current.opened).toEqual({ address: 'https://dev.azure.com/contoso/pr/7' }));
      expect(open).toHaveBeenCalledWith('p1', { forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'develop' });
      await waitFor(() => expect(hook.result.current.delivery).toEqual({ kind: 'download', href: 'http://foundry/api/proposals/p1/archive' }));
      expect(hook.result.current.target).toMatchObject({ disabled: true, branch: 'foundry/examples-p1' });
      expect(hook.result.current.pullRequest.disabled).toBe(true);
      expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
    });

    it('saves an edit not saved yet first, and opens with the text on screen', async () => {
      const order: string[] = [];
      const hook = setup({
        editPullRequestDescription: async (_id, text) => { order.push(`save ${text.title}`); return description(text.title, text.body); },
        openPullRequest: async () => { order.push('open'); return { address: 'https://github.com/acme/payments/pull/7', branch: 'b' }; }
      });
      await ready(hook);
      act(() => hook.result.current.description.setTitle('foundry: edited'));
      act(() => hook.result.current.pullRequest.open());
      await waitFor(() => expect(hook.result.current.opened).not.toBeNull());
      expect(order).toEqual(['save foundry: edited', 'open']);
    });

    it('saves nothing when the text on screen is the one Foundry holds', async () => {
      const edit = vi.fn(async () => description('x', 'y'));
      const hook = setup({ editPullRequestDescription: edit });
      await ready(hook);
      act(() => hook.result.current.pullRequest.open());
      await waitFor(() => expect(hook.result.current.opened).not.toBeNull());
      expect(edit).not.toHaveBeenCalled();
    });

    it('shows the refusal next to the button, written in the language of the labels, and not again in the shell', async () => {
      const hook = setup({ openPullRequest: async () => { throw new FoundryRefusal('The forge refused', 'NotYours', ['acme/payments']); } });
      await ready(hook);
      act(() => hook.result.current.pullRequest.open());
      await waitFor(() => expect(hook.result.current.refused).toBe('Not yours: acme/payments'));
      expect(hook.result.current.opened).toBeNull();
      expect(hook.result.current.pullRequest.disabled).toBe(false);
      expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
      expect(hook.onRefusal).not.toHaveBeenCalledWith(expect.objectContaining({ message: 'The forge refused' }));
    });

    it('never opens twice while the first opening is in flight', async () => {
      const answer = deferred<{ address: string; branch: string }>();
      const open = vi.fn(() => answer.promise);
      const hook = setup({ openPullRequest: open });
      await ready(hook);
      act(() => { hook.result.current.pullRequest.open(); hook.result.current.pullRequest.open(); });
      expect(hook.result.current.pullRequest.disabled).toBe(true);
      expect(open).toHaveBeenCalledTimes(1);
      await act(async () => answer.resolve({ address: 'https://github.com/acme/payments/pull/7', branch: 'b' }));
    });

    it('does not show a pull request opened for another proposal', async () => {
      const answer = deferred<{ address: string; branch: string }>();
      const hook = setup({ openPullRequest: () => answer.promise });
      await ready(hook);
      act(() => hook.result.current.pullRequest.open());
      hook.rerender({ proposalId: 'p2' });
      await ready(hook);
      await act(async () => answer.resolve({ address: 'https://github.com/acme/payments/pull/7', branch: 'b' }));
      expect(hook.result.current.opened).toBeNull();
      expect(hook.result.current.pullRequest.disabled).toBe(false);
    });

    it('does not show the refusal of an opening that belonged to another proposal', async () => {
      const answer = deferred<{ address: string; branch: string }>();
      const hook = setup({ openPullRequest: () => answer.promise });
      await ready(hook);
      act(() => hook.result.current.pullRequest.open());
      hook.rerender({ proposalId: 'p2' });
      await ready(hook);
      await act(async () => answer.reject(new FoundryRefusal('late', 'NotYours', ['x'])));
      expect(hook.result.current.refused).toBeNull();
    });

    it('opens the proposal now shown, not the one the screen was first given', async () => {
      const open = vi.fn(async () => ({ address: 'https://github.com/acme/payments/pull/7', branch: 'b' }));
      const hook = setup({ openPullRequest: open });
      await ready(hook);
      hook.rerender({ proposalId: 'p2' });
      await ready(hook);
      act(() => hook.result.current.pullRequest.open());
      await waitFor(() => expect(open).toHaveBeenCalledWith('p2', expect.anything()));
    });
  });

  describe('the approval', () => {
    it('approves the proposal, then offers its archive in place of Approve', async () => {
      const hook = setup({ proposal: async id => accepted(id), approve: async id => accepted(id, { approved: true }) });
      await ready(hook);
      expect(hook.result.current.delivery).toMatchObject({ kind: 'approve', disabled: false });
      act(() => (hook.result.current.delivery as { approve: () => void }).approve());
      await waitFor(() => expect(hook.result.current.delivery).toEqual({ kind: 'download', href: 'http://foundry/api/proposals/p1/archive' }));
    });

    it('shows a refusal of the approval in the shell', async () => {
      const hook = setup({ approve: async () => { throw new FoundryRefusal('Nothing accepted', 'NotYours', ['p1']); } });
      await ready(hook);
      act(() => (hook.result.current.delivery as { approve: () => void }).approve());
      await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Nothing accepted', reason: 'NotYours', parameters: ['p1'] }));
    });

    it('drops the answer of an approval when the screen moved to another proposal', async () => {
      const answer = deferred<ReviewedProposal>();
      const hook = setup({ approve: () => answer.promise });
      await ready(hook);
      act(() => (hook.result.current.delivery as { approve: () => void }).approve());
      hook.rerender({ proposalId: 'p2' });
      await ready(hook);
      await act(async () => answer.resolve(accepted('p1', { approved: true })));
      expect(hook.result.current.delivery.kind).toBe('approve');
    });

    it('keeps the proposal read last: an older read arriving after the approval does not undo it', async () => {
      const older = deferred<ReviewedProposal>();
      let reads = 0;
      const hook = setup({
        proposal: id => (++reads === 1 ? Promise.resolve(accepted(id)) : older.promise),
        openPullRequest: async () => ({ address: 'https://github.com/acme/payments/pull/7', branch: 'b' }),
        approve: async id => accepted(id, { approved: true })
      });
      await ready(hook);
      // The re-reading after the opening is slow …
      act(() => hook.result.current.pullRequest.open());
      await waitFor(() => expect(hook.result.current.opened).not.toBeNull());
      // … and the person approves meanwhile.
      act(() => (hook.result.current.delivery as { approve: () => void }).approve());
      await waitFor(() => expect(hook.result.current.delivery.kind).toBe('download'));
      await act(async () => older.resolve(accepted('p1')));
      expect(hook.result.current.delivery.kind).toBe('download');
    });
  });

  it('starts without what the previous proposal showed, and ignores its late reading', async () => {
    const first = deferred<DeliveryPreview>();
    const hook = setup({ deliveryPreview: id => (id === 'p1' ? first.promise : Promise.resolve(aPreview({ proposalId: id, api: 'second' }))) });
    hook.rerender({ proposalId: 'p2' });
    await ready(hook);
    await act(async () => first.resolve(aPreview({ files: [{ path: 'late.yaml', addedLines: 1, removedLines: 0, diff: [] }] })));
    expect(hook.result.current.files.rows.map(row => row.path)).toEqual(['examples/acme-payments-api.examples.yaml']);
  });

  it('goes back to the Review', async () => {
    const hook = setup();
    await ready(hook);
    act(() => hook.result.current.back());
    expect(hook.onBack).toHaveBeenCalledTimes(1);
  });
});
