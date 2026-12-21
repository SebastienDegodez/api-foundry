import { fireEvent, render, screen, within } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { OverviewView } from './OverviewView';
import type { OverviewViewModel } from './useOverviewViewModel';

const viewModel: OverviewViewModel = {
  label: key => `[${key}]`,
  tagline: 'Foundry proposes, you decide.',
  actions: [],
  pending: 7,
  toJudge: '2',
  mode: 'Mode: Alert, PR on demand',
  contractsFigure: '3',
  contractsHint: '3 from Microcks',
  builtByFigure: '75%',
  builtByHint: '25% by AI',
  pullRequests: [{ address: 'https://github.com/o/r/pull/42', forge: 'GitHub', number: '42', kind: 'examples', file: 'openapi.yaml', status: 'Opened' }],
  archives: [{ name: 'order-1.zip', href: 'http://foundry/a.zip' }],
  noDelivery: false,
  deliveredExamples: { rows: [], empty: '[ui.deliveredExamples.empty]', reading: null, stale: null },
  proposedContracts: { intro: '[ui.overview.proposedContracts.intro]', rows: [], empty: '[ui.overview.proposedContracts.empty]', refusal: null },
  consumerNotices: { intro: '[ui.overview.consumerNotices.intro]', rows: [], empty: '[ui.overview.consumerNotices.empty]' },
  log: [{ key: 0, who: 'Ada', what: 'accepted getOrder', when: 'GET /orders · 10:00' }],
  teamRule: { title: 'Team rule', summary: 'auto-accepted 2 examples', state: 'on' },
  mergeRule: { title: 'Team rule', summary: 'auto-merged 1 pull requests', state: 'merge off' },
  contractTraffic: {
    reviewHeading: 'Review',
    rows: [{ key: 'undocumented', kind: 'undocumented', api: 'Order API 1.3', operationParts: ['GET ', 'orders', '{orderId}', 'history'],
      finding: 'Called 8 times, not in the contract', impact: 'Non-breaking', quiet: false,
      review: { ariaLabel: 'Review GET /orders/{orderId}/history of Order API 1.3', text: 'Review', run: () => {} } }],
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
  it('writes the zones with their ids', () => {
    const { container } = render(<OverviewView viewModel={viewModel} />);
    expect(container.querySelector('#pending-count')?.textContent).toBe('7');
    expect(container.querySelector('#to-judge-count')?.textContent).toBe('2');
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

  it('closes the main column with the delivered examples journal of the team space', () => {
    const { container } = render(<OverviewView viewModel={viewModel} />);
    const journal = within(container).getByRole('region', { name: '[ui.overview.deliveredExamples]' });
    expect(container.querySelector('.columns .main')?.lastElementChild).toBe(journal);
    expect(journal.textContent).toContain('[ui.deliveredExamples.empty]');
  });

  it('puts the proposed contracts of the team space right after the coverage of the contracts', () => {
    const { container } = render(<OverviewView viewModel={viewModel} />);
    const proposed = within(container).getByRole('region', { name: '[ui.overview.proposedContracts]' });
    expect(proposed.previousElementSibling?.getAttribute('aria-labelledby')).toBe('contract-traffic-title');
    expect(proposed.textContent).toContain('[ui.overview.proposedContracts.empty]');
  });

  it('writes an opening of an API to a partner company as a line of the decision log (FR-601)', () => {
    const { container } = render(<OverviewView viewModel={{ ...viewModel,
      log: [{ key: 0, who: 'Inès', what: 'opened acme-payments to Lumen Bank', when: '2026-12-10', day: '2026-12-10' }, ...viewModel.log] }} />);
    const log = within(container).getByRole('region', { name: '[ui.overview.log]' });
    expect(within(log).getAllByRole('listitem').map(item => item.textContent))
      .toEqual(['Inès opened acme-payments to Lumen Bank · 2026-12-10', 'Ada accepted getOrder · GET /orders · 10:00']);
    expect(within(log).getByText('2026-12-10').getAttribute('datetime')).toBe('2026-12-10');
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

  it('writes the mode of zone 6 and opens the review of a finding from its row', () => {
    const run = vi.fn();
    const shown = viewModel.contractTraffic!;
    const row = { ...shown.rows[0]!, review: { ...shown.rows[0]!.review!, run } };
    const quietRow = { ...row, key: 'unobserved', kind: 'unobserved', quiet: true, review: null };
    const { container } = render(<OverviewView viewModel={{ ...viewModel, contractTraffic: { ...shown, rows: [row, quietRow] } }} />);
    expect(container.querySelector('#divergence-mode')?.textContent).toBe('Mode: Alert, PR on demand');
    const traffic = container.querySelector('.contract-traffic') as HTMLElement;
    fireEvent.click(within(traffic).getByRole('button', { name: 'Review GET /orders/{orderId}/history of Order API 1.3' }));
    expect(run).toHaveBeenCalledOnce();
    expect(within(traffic).getAllByRole('button', { name: /^Review / })).toHaveLength(1);
  });

  it('shows no mode while it is unread', () => {
    const { container } = render(<OverviewView viewModel={{ ...viewModel, mode: null }} />);
    expect(container.querySelector('#divergence-mode')).toBeNull();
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
      <OverviewView viewModel={{ ...viewModel, contractTraffic: { reviewHeading: 'Review', rows: [], more: null, omitted: [], empty: 'Nothing to report' } }} />
    );
    expect(container.querySelector('.coverage-table')).toBeNull();
    expect(screen.getByText('Nothing to report')).toBeTruthy();
  });
});
