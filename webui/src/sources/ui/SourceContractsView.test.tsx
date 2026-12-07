import { cleanup, render } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { SourceContractsView } from './SourceContractsView';
import type { SourceContractsViewModel } from './useSourceContractsViewModel';

const viewModel = (overrides: Partial<SourceContractsViewModel> = {}): SourceContractsViewModel => ({
  label: key => `[${key}]`,
  unreached: [{ key: 'git', text: 'git did not answer' }],
  rows: [
    {
      key: 'microcks:acme-payments', api: 'Acme Payments API 1.0.0', primary: 'Microcks · Acme Payments API-1.0.0.yaml',
      secondary: { text: 'git · openapi.yaml', comparison: 'differs', comparisonText: 'Differs from primary on 2 operations' },
      correspondences: [{ key: 'service.name payments-svc', text: 'service.name = payments-svc' }],
      flows: [{ key: 'payments-svc', text: 'payments-svc · 12 exchanges' }], unlisted: '3 more flows not listed'
    },
    { key: 'git:refunds', api: 'Acme Refunds API 2.1.0', primary: 'git · refunds.yaml', secondary: null, correspondences: [], flows: [], unlisted: null }
  ],
  noContract: false,
  ...overrides
});

afterEach(cleanup);

describe('SourceContractsView', () => {
  it('writes each contract with the ids and classes of the Svelte zone', () => {
    const { container } = render(<SourceContractsView viewModel={viewModel()} />);
    expect(container.querySelector('section#source-contracts.zone.card')?.getAttribute('aria-labelledby')).toBe('source-contracts-title');
    expect(container.querySelector('h3#source-contracts-title')?.textContent).toBe('[ui.flows.contracts]');
    expect(container.querySelector('p.unreached[role="status"]')?.textContent).toBe('git did not answer');
    expect([...container.querySelectorAll('thead th')].map(cell => cell.textContent)).toEqual(['[ui.flows.api]', '[ui.flows.primary]', '[ui.flows.secondary]', '[ui.flows.mapping]']);
    const [payments, refunds] = [...container.querySelectorAll('tbody tr')];
    expect(payments?.getAttribute('data-api')).toBe('Acme Payments API 1.0.0');
    expect(payments?.querySelector('th[scope="row"] .api-chip .api')?.textContent).toBe('Acme Payments API 1.0.0');
    expect(payments?.querySelector('td.primary-source .chip.primary')?.textContent).toBe('Microcks · Acme Payments API-1.0.0.yaml');
    expect(payments?.querySelector('td.secondary-source .chip')?.textContent).toBe('git · openapi.yaml');
    expect(payments?.querySelector('td.secondary-source .comparison.differs')?.textContent).toBe('Differs from primary on 2 operations');
    expect(payments?.querySelector('td.mapping li code')?.textContent).toBe('service.name = payments-svc');
    expect([...payments!.querySelectorAll('td.mapping ul.bound li')].map(item => [item.className, item.textContent])).toEqual([
      ['', 'payments-svc · 12 exchanges'], ['unlisted', '3 more flows not listed']]);
    expect(refunds?.querySelector('td.secondary-source .muted')?.textContent).toBe('[ui.flows.none]');
    expect(refunds?.querySelector('td.mapping ul.bound')).toBeNull();
    expect(container.querySelector('.scroll table')).not.toBeNull();
  });

  it('writes no table before the contracts are read, and « no contract » once they are, none', () => {
    const waiting = render(<SourceContractsView viewModel={viewModel({ rows: [], unreached: [] })} />);
    expect(waiting.container.querySelector('table')).toBeNull();
    expect(waiting.container.querySelector('.muted')).toBeNull();
    cleanup();
    const empty = render(<SourceContractsView viewModel={viewModel({ rows: [], noContract: true })} />);
    expect(empty.container.querySelector('table')).toBeNull();
    expect(empty.container.querySelector('p.muted')?.textContent).toBe('[ui.flows.noContract]');
  });
});
