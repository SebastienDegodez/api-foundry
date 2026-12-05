import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuditView } from './AuditView';
import type { AuditViewModel } from './useAuditViewModel';

const noop = () => {};

const viewModel = (overrides: Partial<AuditViewModel> = {}): AuditViewModel => ({
  label: key => `[${key}]`,
  status: 'ready',
  ruleset: 'Ruleset: acme v2',
  disabled: { text: '1 rule disabled', title: 'Disabled: audit.naming v1' },
  run: { text: 'Run audit', disabled: false, run: noop },
  unreached: [{ key: 'microcks', text: 'Microcks did not answer' }],
  unreadable: 'Not audited: bad.yaml',
  contracts: [
    { key: 'a', selected: true, api: 'Payments API 1.0.0', common: { title: 'Common' }, source: { text: 'Microcks · primary', title: undefined },
      errors: { kind: 'error', text: '✕ 1' }, warnings: { kind: 'none', text: '✓ 0' }, when: 'today 14:02', action: { selected: true, text: 'Selected' } },
    { key: 'b', selected: false, api: 'Refunds API 2.0.0', common: null, source: { text: 'git · primary', title: 'Read from refunds.yaml' },
      errors: { kind: 'none', text: '✓ 0' }, warnings: { kind: 'warning', text: '! 2' }, when: 'yesterday',
      action: { selected: false, text: 'Open', href: '#b', ariaLabel: 'Open Refunds', open: noop } }],
  commonNote: 'Payments API 1.0.0 is a common API',
  findings: {
    title: 'Payments API 1.0.0 · findings', sarif: 'http://foundry/api/audits/sarif?contract=a', alone: false, clean: 'No finding',
    rows: [
      { key: '0', className: 'finding error', why: 'Why · audit.references v1', where: { text: 'POST /payments', code: true }, level: { kind: 'error', text: '✕ Error' },
        message: [{ key: '0', text: 'Unresolved ', code: false }, { key: '1', text: '#/a', code: true }] },
      { key: '1', className: 'finding warning', why: 'Naming', where: { text: '2 operations', code: false }, level: { kind: 'warning', text: '! Warning' },
        message: [{ key: '0', text: 'Naming', code: false }] }]
  },
  fix: { summary: 'Fixes 1 of 2', preview: { disabled: false, open: noop }, nothing: false, uncorrectable: null },
  correcting: null,
  closeCorrection: noop,
  ...overrides
});

afterEach(cleanup);

describe('AuditView', () => {
  it('writes the zones of the Svelte screen with their ids and classes', () => {
    const { container } = render(<AuditView viewModel={viewModel()} />);
    expect(container.querySelector('section#audit.audit')?.getAttribute('aria-label')).toBe('[ui.tab.audit]');
    expect(container.querySelector('section#audit')?.getAttribute('aria-busy')).toBeNull();
    expect(container.querySelector('header.zone.heading h2')?.textContent).toBe('[ui.audit.title]');
    expect(container.querySelector('#ruleset.ruleset')?.textContent).toBe('Ruleset: acme v2');
    expect(container.querySelector('#disabled-rules.disabled-rules')?.getAttribute('title')).toBe('Disabled: audit.naming v1');
    expect(container.querySelector('.actions button.primary')?.textContent).toBe('Run audit');
    expect(container.querySelector('p.unreached[role="status"]')?.textContent).toBe('Microcks did not answer');
    expect(container.querySelector('#unreadable.unreached')?.textContent).toBe('Not audited: bad.yaml');
    expect([...container.querySelectorAll('#audited-contracts thead th')].map(th => th.textContent)).toEqual([
      '[ui.audit.column.api]', '[ui.audit.column.source]', '[ui.audit.column.errors]', '[ui.audit.column.warnings]', '[ui.audit.column.lastAudit]', '[ui.audit.column.action]']);
    const rows = container.querySelectorAll('#audited-contracts tbody tr');
    expect(rows).toHaveLength(2);
    expect(rows[0]?.className).toBe('selected');
    expect(rows[0]?.querySelector('.api-cell .protocol')?.textContent).toBe('REST');
    expect(rows[0]?.querySelector('.api-cell .api')?.textContent).toBe('Payments API 1.0.0');
    expect(rows[0]?.querySelector('.api-cell .common[role="note"]')?.getAttribute('title')).toBe('Common');
    expect(rows[0]?.querySelector('.errors .tally.error')?.textContent).toBe('✕ 1');
    expect(rows[0]?.querySelector('.action strong')?.textContent).toBe('Selected');
    expect(rows[1]?.className).toBe('');
    expect(rows[1]?.querySelector('.api-cell .common')).toBeNull();
    expect(rows[1]?.querySelector('td.source')?.getAttribute('title')).toBe('Read from refunds.yaml');
    expect(rows[1]?.querySelector('.warnings .tally.warning')?.textContent).toBe('! 2');
    expect(rows[1]?.querySelector('.when')?.textContent).toBe('yesterday');
    expect(rows[1]?.querySelector('.action a')?.getAttribute('href')).toBe('#b');
    expect(rows[1]?.querySelector('.action a')?.getAttribute('aria-label')).toBe('Open Refunds');
    expect(container.querySelector('p.common-note[role="note"]')?.textContent).toBe('[ui.ownership.commonChip] Payments API 1.0.0 is a common API');
    expect(container.querySelector('.columns.alone')).toBeNull();
    expect(container.querySelector('section#findings h3#findings-title')?.textContent).toBe('Payments API 1.0.0 · findings');
    const sarif = container.querySelector('a.sarif');
    expect(sarif?.getAttribute('href')).toBe('http://foundry/api/audits/sarif?contract=a');
    expect(sarif?.hasAttribute('data-download')).toBe(true);
    expect(sarif?.hasAttribute('download')).toBe(true);
    const findings = container.querySelectorAll('#findings tbody tr.finding');
    expect(findings[0]?.className).toBe('finding error');
    expect(findings[0]?.querySelector('.rule .message')?.innerHTML).toBe('Unresolved <code>#/a</code>');
    expect(findings[0]?.querySelector('.rule .why')?.textContent).toBe('Why · audit.references v1');
    expect(findings[0]?.querySelector('.where code')?.textContent).toBe('POST /payments');
    expect(findings[0]?.querySelector('.level .tally.error')?.textContent).toBe('✕ Error');
    expect(findings[1]?.querySelector('.where code')).toBeNull();
    expect(findings[1]?.querySelector('.where')?.textContent).toBe('2 operations');
    expect(container.querySelector('section#fix h3#fix-title')?.textContent).toBe('[ui.correction.title]');
    expect((container.querySelector('input[value="propose"]') as HTMLInputElement).checked).toBe(true);
    expect((container.querySelector('input[value="recreate"]') as HTMLInputElement).disabled).toBe(true);
    expect(container.querySelector('.option .detail')?.textContent).toBe('Fixes 1 of 2');
    expect(container.querySelector('#fix button.primary')?.textContent).toBe('[ui.correction.preview]');
    expect(container.querySelector('#fix .hint')).toBeNull();
  });

  it('calls the ViewModel from Run audit, a contract link and the preview', () => {
    const run = vi.fn();
    const open = vi.fn();
    const preview = vi.fn();
    const base = viewModel();
    const { container } = render(<AuditView viewModel={viewModel({
      run: { text: 'Run audit', disabled: false, run },
      contracts: [base.contracts[1]! && { ...base.contracts[1]!, action: { selected: false, text: 'Open', href: '#b', ariaLabel: 'Open Refunds', open } }],
      fix: { summary: 's', preview: { disabled: false, open: preview }, nothing: false, uncorrectable: null }
    })} />);
    fireEvent.click(container.querySelector('.actions button.primary')!);
    fireEvent.click(container.querySelector('.action a')!);
    fireEvent.click(container.querySelector('#fix button.primary')!);
    expect(run).toHaveBeenCalledTimes(1);
    expect(open).toHaveBeenCalledTimes(1);
    expect(preview).toHaveBeenCalledTimes(1);
  });

  it('shows the empty list, no disabled rules, no note and no findings before any audit, busy while it is read', () => {
    const { container } = render(<AuditView viewModel={viewModel({
      status: 'loading', disabled: null, unreached: [], unreadable: null, contracts: [], commonNote: null, findings: null, fix: null,
      run: { text: 'Run audit', disabled: true, run: noop }
    })} />);
    expect(container.querySelector('section#audit')?.getAttribute('aria-busy')).toBe('true');
    expect(container.querySelector('#disabled-rules')).toBeNull();
    expect(container.querySelector('.unreached')).toBeNull();
    expect(container.querySelector('#audited-contracts tbody td.empty')?.textContent).toBe('[ui.audit.none]');
    expect(container.querySelector('#audited-contracts tbody td.empty')?.getAttribute('colspan')).toBe('6');
    expect(container.querySelector('.common-note')).toBeNull();
    expect(container.querySelector('#findings')).toBeNull();
    expect((container.querySelector('.actions button.primary') as HTMLButtonElement).disabled).toBe(true);
  });

  it('says a contract is clean, alone, without the fix zone; and what the fix zone says when nothing can be fixed', () => {
    const clean = render(<AuditView viewModel={viewModel({
      fix: null, findings: { ...viewModel().findings!, alone: true, rows: [], clean: 'No finding: acme v2' }
    })} />);
    expect(clean.container.querySelector('.columns.alone')).not.toBeNull();
    expect(clean.container.querySelector('#findings tbody td.empty')?.textContent).toBe('No finding: acme v2');
    expect(clean.container.querySelector('#findings tbody td.empty')?.getAttribute('colspan')).toBe('3');
    expect(clean.container.querySelector('#fix')).toBeNull();
    cleanup();
    const stuck = render(<AuditView viewModel={viewModel({
      fix: { summary: 's', preview: { disabled: true, open: noop }, nothing: true, uncorrectable: 'Not yours' }
    })} />);
    expect(stuck.container.querySelectorAll('#fix .hint[role="status"]')).toHaveLength(2);
    expect([...stuck.container.querySelectorAll('#fix .hint')].map(hint => hint.textContent)).toEqual(['[ui.correction.nothing]', 'Not yours']);
    expect((stuck.container.querySelector('#fix button.primary') as HTMLButtonElement).disabled).toBe(true);
  });
});
