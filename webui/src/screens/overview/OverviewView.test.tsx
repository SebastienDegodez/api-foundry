import { render, screen, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { OverviewView } from './OverviewView';
import type { OverviewViewModel } from './useOverviewViewModel';

const viewModel: OverviewViewModel = {
  label: key => `[${key}]`,
  pending: 7,
  contractsFigure: '3',
  contractsHint: '3 from Microcks',
  builtByFigure: '75%',
  builtByHint: '25% by AI',
  pullRequests: [{ address: 'https://github.com/o/r/pull/42', forge: 'GitHub', number: '42', kind: 'examples', file: 'openapi.yaml', status: 'Opened' }],
  archives: [{ name: 'order-1.zip', href: 'http://foundry/a.zip' }],
  noDelivery: false,
  log: [{ key: 0, who: 'Ada', what: 'accepted getOrder', when: 'GET /orders · 10:00' }],
  teamRule: { title: 'Team rule', summary: 'auto-accepted 2 examples', state: 'on' },
  mergeRule: { title: 'Team rule', summary: 'auto-merged 1 pull requests', state: 'merge off' },
  contractTraffic: {
    rows: [{ key: 'undocumented', kind: 'undocumented', api: 'Order API 1.3', operationParts: ['GET ', 'orders', '{orderId}', 'history'],
      finding: 'Called 8 times, not in the contract', impact: 'Non-breaking', quiet: false }],
    more: '3 more findings',
    omitted: [{ key: 'a', text: 'Order API 1.3: 1 parameter name withheld' }],
    empty: null
  },
  operationCoverage: {
    summary: '2 of 3 operations, 1 with an error case',
    rows: [
      { operation: 'GET /orders', techniques: ['Nominal'], errorCase: true },
      { operation: 'POST /orders', techniques: [], errorCase: false }
    ]
  },
  techniqueCoverage: {
    bars: [{ code: 'nominal', name: 'Nominal', figure: '2 / 3 ops', width: '66%' }],
    transitions: { code: 'transitions', name: 'State transitions', figure: '1 / 2', width: '50%', missing: ['Not covered: status A → B'] },
    gherkin: { code: 'gherkin', name: 'Gherkin', figure: '4 / 5', width: '80%' }
  },
  noCoverage: '[no coverage]'
};

describe('OverviewView', () => {
  it('writes the zones with the ids of the Svelte front', () => {
    const { container } = render(<OverviewView viewModel={viewModel} />);
    expect(container.querySelector('#pending-count')?.textContent).toBe('7');
    expect(container.querySelector('#contracts-count')?.textContent).toBe('3');
    expect(screen.getByRole('heading', { name: '[ui.overview.waiting]' })).toBeTruthy();
    const pullRequests = container.querySelector('#delivered-pull-requests') as HTMLElement;
    const link = within(pullRequests).getByRole('link', { name: '#42' });
    expect(link.getAttribute('href')).toBe('https://github.com/o/r/pull/42');
    expect(link.getAttribute('rel')).toBe('noopener');
    expect(pullRequests.textContent).toContain('openapi.yaml');
    const log = container.querySelector('#decision-log') as HTMLElement;
    expect(log.textContent).toContain('Ada accepted getOrder');
    expect(container.querySelector('#team-rule')?.textContent).toContain('auto-accepted 2 examples');
    expect(container.querySelector('#merge-rule')?.textContent).toContain('merge off');
  });

  it('says so when nothing was delivered or decided', () => {
    const { container } = render(<OverviewView viewModel={{ ...viewModel, pullRequests: [], archives: [], noDelivery: true, log: [] }} />);
    expect(container.querySelector('#delivered-pull-requests')).toBeNull();
    expect(screen.getByText('[ui.overview.deliveries.none]')).toBeTruthy();
    expect(screen.getByText('[ui.overview.log.none]')).toBeTruthy();
  });

  it('writes zone 6 and zone 7 with their figures, bars and flags', () => {
    const { container } = render(<OverviewView viewModel={viewModel} />);
    const traffic = container.querySelector('.contract-traffic') as HTMLElement;
    expect(traffic.textContent).toContain('Order API 1.3');
    expect(traffic.textContent).toContain('GET /orders/{orderId}/history');
    expect(traffic.querySelector('tr')?.parentElement?.tagName).toBe('THEAD');
    expect(traffic.querySelector('.impact.non-breaking')?.textContent).toBe('Non-breaking');
    expect(traffic.querySelector('.omitted.more')?.textContent).toBe('3 more findings');
    expect(container.querySelector('#coverage-summary')?.textContent).toBe('2 of 3 operations, 1 with an error case');
    const operations = container.querySelector('.operations') as HTMLElement;
    expect(within(operations).getByText('Nominal')).toBeTruthy();
    expect(within(operations).getByText('[ui.coverage.noExample]')).toBeTruthy();
    expect(within(operations).getByText('[ui.coverage.noErrorCase]')).toBeTruthy();
    const coverage = container.querySelector('.coverage') as HTMLElement;
    expect(coverage.querySelector('.fill')?.getAttribute('style')).toContain('66%');
    expect(coverage.querySelector('#state-transitions')?.textContent).toContain('Not covered: status A → B');
    expect(coverage.textContent).toContain('4 / 5');
    expect(coverage.textContent).toContain('[ui.coverage.artefacts]');
  });

  it('says why zone 7 is empty and shows the empty table of zone 6 without traffic', () => {
    const { container } = render(
      <OverviewView viewModel={{ ...viewModel, contractTraffic: null, operationCoverage: null, techniqueCoverage: null }} />
    );
    expect(container.querySelector('#coverage-summary')).toBeNull();
    expect(screen.getAllByText('[no coverage]')).toHaveLength(2);
    expect(container.querySelector('.contract-traffic td.empty')?.textContent).toBe('[ui.overview.contractVsTraffic.none]');
  });

  it('says so when the traffic shows nothing', () => {
    const { container } = render(
      <OverviewView viewModel={{ ...viewModel, contractTraffic: { rows: [], more: null, omitted: [], empty: 'Nothing to report' } }} />
    );
    expect(container.querySelector('.coverage-table')).toBeNull();
    expect(screen.getByText('Nothing to report')).toBeTruthy();
  });
});
