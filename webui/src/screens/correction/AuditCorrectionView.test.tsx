import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuditCorrectionView } from './AuditCorrectionView';
import type { AuditCorrectionViewModel } from './useAuditCorrectionViewModel';

const noop = () => {};

const viewModel = (overrides: Partial<AuditCorrectionViewModel> = {}): AuditCorrectionViewModel => ({
  label: key => `[${key}]`,
  differences: false,
  showDifferences: noop,
  closeDifferences: noop,
  crumb: 'Audit',
  back: noop,
  leaving: { disabled: false },
  download: noop,
  deliverable: true,
  pullRequest: { text: 'Open PR on GitHub', disabled: false, open: noop },
  opened: null,
  refused: null,
  chips: { proposedBy: 'audit.references v1', target: { repository: 'acme/payments', base: 'main', branch: 'foundry/fix' } },
  alert: { className: 'alert breaking', role: 'alert', strong: '✕ Breaking · v2', text: 'Breaks.' },
  notDeliverable: null,
  file: { path: 'contracts/payments.yaml', added: '+1', removed: '−1', verdict: 'breaking', verdictText: 'Breaking · v2', differencesLink: true },
  diff: { path: 'contracts/payments.yaml', hunks: [{ key: '0', header: '@@ -1,2 +1,2 @@', lines: [
    { key: '0', kind: 'unchanged', text: '  paths:' }, { key: '1', kind: 'removed', text: '-   old' }, { key: '2', kind: 'added', text: '+   new' }] }] },
  reasons: [
    { key: '0', left: false, message: 'Unresolved #/a', where: '· POST /payments · line 24', outcome: '✓ now #/b' },
    { key: '1', left: true, message: 'Missing examples', where: '· GET /refunds', outcome: '! not fixed' }],
  compatibility: { algorithm: 'diff.classifier v1', verdict: 'breaking', text: 'Breaking · v2', none: false,
    changes: [{ key: '0', verdict: 'breaking', message: 'PAID removed', where: '· GET /payments', outcome: '✕ Breaking' }] },
  text: { title: 'foundry: fix', body: 'Fixes one finding.' },
  checks: [
    { check: 'openapi-valid', outcome: 'passed', name: 'OpenAPI still valid', findings: [], outcomeText: '✓ Passed' },
    { check: 'no-secret', outcome: 'failed', name: 'No secret', findings: ['body · token'], outcomeText: '✕ Failed' }],
  ...overrides
});

afterEach(cleanup);

describe('AuditCorrectionView', () => {
  it('writes the zones of the Svelte screen with their ids and classes', () => {
    const { container } = render(<AuditCorrectionView viewModel={viewModel()} />);
    expect(container.querySelector('section#correction.correction')?.getAttribute('aria-labelledby')).toBe('correction-heading');
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('Audit / [ui.preview.proposed]');
    expect(container.querySelector('h2#correction-heading')?.textContent).toBe('[ui.correction.heading]');
    expect([...container.querySelectorAll('.zone-header .actions button')].map(button => button.textContent)).toEqual([
      '[ui.back]', '[ui.correction.download]', 'Open PR on GitHub']);
    expect(container.querySelector('.opened')).toBeNull();
    expect(container.querySelector('.refused')).toBeNull();
    expect(container.querySelector('.chips .chip code')?.textContent).toBe('audit.references v1');
    expect(container.querySelector('.chip.decision')?.textContent).toBe('[ui.preview.decision]');
    expect([...container.querySelectorAll('.chips')[1]!.querySelectorAll('.chip')].map(chip => chip.textContent)).toEqual([
      '[ui.correction.target] acme/payments', '[ui.correction.base] main', '[ui.correction.branch] foundry/fix']);
    expect(container.querySelector('#compatibility-alert.alert.breaking[role="alert"]')?.innerHTML).toBe('<strong>✕ Breaking · v2</strong> Breaks.');
    expect(container.querySelector('#correction-not-deliverable')).toBeNull();
    expect(container.querySelector('.files .file code')?.textContent).toBe('contracts/payments.yaml');
    expect(container.querySelector('.file .added-count')?.textContent).toBe('+1');
    expect(container.querySelector('.file .removed-count')?.textContent).toBe('−1');
    expect(container.querySelector('#file-compatibility.verdict.breaking')?.textContent).toBe('Breaking · v2');
    expect(container.querySelector('.file button.link.small')?.textContent).toBe('[ui.correction.differencesLink]');
    expect(container.querySelector('#correction-diff-heading code')?.textContent).toBe('contracts/payments.yaml');
    expect([...container.querySelectorAll('pre#correction-diff > div')].map(line => [line.className, line.textContent])).toEqual([
      ['hunk', '@@ -1,2 +1,2 @@'], ['unchanged', '  paths:'], ['removed', '-   old'], ['added', '+   new']]);
    expect([...container.querySelectorAll('#correction-reasons li')].map(item => [item.className, item.querySelector('.message')?.textContent, item.querySelector('.where')?.textContent, item.querySelector('.outcome')?.textContent])).toEqual([
      ['', 'Unresolved #/a', '· POST /payments · line 24', '✓ now #/b'], ['left', 'Missing examples', '· GET /refunds', '! not fixed']]);
    expect(container.querySelector('#compatibility-heading')?.textContent).toBe('[ui.compatibility.title] · diff.classifier v1');
    expect(container.querySelector('#compatibility-verdict.verdict.breaking')?.textContent).toBe('Breaking · v2[ui.correction.differencesLink]');
    expect(container.querySelector('#differences-link.link')).not.toBeNull();
    expect(container.querySelector('#compatibility-changes li.breaking .change-verdict')?.textContent).toBe('✕ Breaking');
    expect(container.querySelector('#compatibility-none')).toBeNull();
    expect((container.querySelector('#correction-title') as HTMLInputElement).readOnly).toBe(true);
    expect((container.querySelector('#correction-title') as HTMLInputElement).value).toBe('foundry: fix');
    expect((container.querySelector('#correction-body') as HTMLTextAreaElement).value).toBe('Fixes one finding.');
    expect(container.querySelector('.bottom.alone')).toBeNull();
    expect([...container.querySelectorAll('table#correction-checks tbody tr')].map(tr => [tr.className, tr.querySelector('td')?.textContent, tr.querySelector('.outcome')?.textContent])).toEqual([
      ['passed', 'OpenAPI still valid', '✓ Passed'], ['failed', 'No secret' + 'body · token', '✕ Failed']]);
    expect(container.querySelector('table#correction-checks tbody .finding')?.textContent).toBe('body · token');
    expect(container.querySelector('.checks .hint')?.textContent).toBe('[ui.correction.checks.hint]');
  });

  it('shows the pull request opened, its refusal, and the actions of the person', () => {
    const back = vi.fn();
    const download = vi.fn();
    const open = vi.fn();
    const showDifferences = vi.fn();
    const { container } = render(<AuditCorrectionView viewModel={viewModel({
      back, download, showDifferences, pullRequest: { text: 'Open PR', disabled: false, open },
      opened: { address: 'https://github.com/acme/payments/pull/21' }, refused: 'Outdated'
    })} />);
    expect(container.querySelector('.opened[role="status"]')?.textContent).toBe('[ui.correction.opened] https://github.com/acme/payments/pull/21');
    expect(container.querySelector('.opened a')?.getAttribute('href')).toBe('https://github.com/acme/payments/pull/21');
    expect(container.querySelector('.refused[role="alert"]')?.textContent).toBe('Outdated');
    const buttons = container.querySelectorAll('.zone-header .actions button');
    fireEvent.click(buttons[0]!);
    fireEvent.click(buttons[1]!);
    fireEvent.click(buttons[2]!);
    fireEvent.click(container.querySelector('nav.crumbs button')!);
    fireEvent.click(container.querySelector('.file button.link')!);
    fireEvent.click(container.querySelector('#differences-link')!);
    expect(back).toHaveBeenCalledTimes(2);
    expect(download).toHaveBeenCalledTimes(1);
    expect(open).toHaveBeenCalledTimes(1);
    expect(showDifferences).toHaveBeenCalledTimes(2);
  });

  it('disables Back and the differences while the pull request opens', () => {
    const { container } = render(<AuditCorrectionView viewModel={viewModel({ leaving: { disabled: true } })} />);
    expect([...container.querySelectorAll('nav.crumbs button, .zone-header .actions button:first-child, .file button, #differences-link')].map(button => (button as HTMLButtonElement).disabled))
      .toEqual([true, true, true, true]);
  });

  it('separates what a line says from where and from its verdict with a space', () => {
    const { container } = render(<AuditCorrectionView viewModel={viewModel()} />);
    expect(container.querySelector('#correction-reasons li')?.textContent).toBe('Unresolved #/a · POST /payments · line 24 ✓ now #/b');
    expect(container.querySelector('#compatibility-changes li')?.textContent).toBe('PAID removed · GET /payments ✕ Breaking');
  });

  it('leaves out the pull request, the checks and the repository of a contract read in Microcks, and its changes when there are none', () => {
    const { container } = render(<AuditCorrectionView viewModel={viewModel({
      deliverable: false, pullRequest: null, notDeliverable: 'Microcks only', alert: null,
      chips: { proposedBy: '—', target: null },
      file: { ...viewModel().file, differencesLink: false },
      compatibility: { ...viewModel().compatibility, changes: [], none: true }
    })} />);
    expect(container.querySelectorAll('.zone-header .actions button')).toHaveLength(2);
    expect(container.querySelector('#compatibility-alert')).toBeNull();
    expect(container.querySelector('#correction-not-deliverable.banner[role="status"]')?.textContent).toBe('Microcks only');
    expect(container.querySelectorAll('.chips')[1]?.textContent).toBe('[ui.correction.source] Microcks');
    expect(container.querySelector('.bottom.alone')).not.toBeNull();
    expect(container.querySelector('.checks')).toBeNull();
    expect(container.querySelector('.file button')).toBeNull();
    expect(container.querySelector('#differences-link')).toBeNull();
    expect(container.querySelector('#compatibility-changes')).toBeNull();
    expect(container.querySelector('#compatibility-none')?.textContent).toBe('[ui.compatibility.none]');
  });

  it('leaves out the branch before there is one, and writes a warning as a status', () => {
    const { container } = render(<AuditCorrectionView viewModel={viewModel({
      chips: { proposedBy: 'x', target: { repository: 'acme/payments', base: 'main', branch: null } },
      alert: { className: 'alert risky', role: 'status', strong: '! Risky', text: 'Check.' }
    })} />);
    expect(container.querySelectorAll('.chips')[1]?.querySelectorAll('.chip')).toHaveLength(2);
    expect(container.querySelector('#compatibility-alert.risky')?.getAttribute('role')).toBe('status');
  });
});
