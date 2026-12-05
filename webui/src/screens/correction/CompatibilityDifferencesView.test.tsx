import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CompatibilityDifferencesView } from './CompatibilityDifferencesView';
import type { CompatibilityDifferencesViewModel } from './useCompatibilityDifferencesViewModel';

const noop = () => {};

const viewModel = (overrides: Partial<CompatibilityDifferencesViewModel> = {}): CompatibilityDifferencesViewModel => ({
  label: key => `[${key}]`,
  api: 'Payments API 1.0.0',
  crumb: '[ui.tab.audit]',
  back: noop,
  audit: noop,
  chips: { source: 'Read from git', path: 'contracts/payments.yaml', compared: 'Compared by diff.classifier v1', version: 'version 1 → 2' },
  blocks: [{ operation: 'POST /payments', verdict: 'breaking', text: '✕ Breaking', rows: [
    { key: '0', field: 'request · email', contract: 'optional', proposed: 'required', verdict: 'breaking', text: '✕ Breaking' }] }],
  none: 'Nothing changes',
  ...overrides
});

afterEach(cleanup);

describe('CompatibilityDifferencesView', () => {
  it('writes one article per operation with its chips and its rows', () => {
    const { container } = render(<CompatibilityDifferencesView viewModel={viewModel()} />);
    expect(container.querySelector('section#differences.differences')?.getAttribute('aria-labelledby')).toBe('differences-heading');
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('[ui.tab.audit] / [ui.preview.proposed] / Payments API 1.0.0');
    expect(container.querySelector('h2#differences-heading')?.textContent).toBe('[ui.differences.heading]');
    expect(container.querySelector('#differences-none')).toBeNull();
    expect(container.querySelector('article.operation')?.getAttribute('aria-label')).toBe('POST /payments');
    expect(container.querySelector('h3.title .api-chip')?.textContent).toBe('RESTPayments API 1.0.0');
    expect(container.querySelector('h3.title code.operation-name')?.textContent).toBe('POST /payments');
    expect(container.querySelector('h3.title .verdict-chip.breaking')?.textContent).toBe('✕ Breaking');
    expect([...container.querySelectorAll('.chips .chip')].map(chip => chip.textContent)).toEqual([
      'Read from git · contracts/payments.yaml', 'Compared by diff.classifier v1', 'version 1 → 2']);
    expect([...container.querySelectorAll('table.fields tbody td')].map(cell => [cell.className, cell.textContent])).toEqual([
      ['field', 'request · email'], ['contract', 'optional'], ['proposed', 'required'], ['impact breaking', '✕ Breaking']]);
  });

  it('names the screen the correction came from in its crumb', () => {
    const { container } = render(<CompatibilityDifferencesView viewModel={viewModel({ crumb: 'Traffic' })} />);
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('Traffic / [ui.preview.proposed] / Payments API 1.0.0');
  });

  it('says nothing changed when no operation has a change', () => {
    const { container } = render(<CompatibilityDifferencesView viewModel={viewModel({ blocks: [] })} />);
    expect(container.querySelector('#differences-none.none')?.textContent).toBe('Nothing changes');
    expect(container.querySelector('article')).toBeNull();
  });

  it('goes back to the preview and out to the Audit', () => {
    const back = vi.fn();
    const audit = vi.fn();
    const { container } = render(<CompatibilityDifferencesView viewModel={viewModel({ back, audit })} />);
    const crumbs = container.querySelectorAll('nav.crumbs button');
    fireEvent.click(crumbs[0]!);
    fireEvent.click(crumbs[1]!);
    fireEvent.click(container.querySelector('.actions button')!);
    expect(audit).toHaveBeenCalledTimes(1);
    expect(back).toHaveBeenCalledTimes(2);
  });
});
