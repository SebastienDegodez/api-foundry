import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { OverviewView } from './OverviewView';
import type { OverviewViewModel } from './useOverviewViewModel';

afterEach(cleanup);

const viewModel: OverviewViewModel = {
  label: key => `[${key}]`,
  subtitle: 'What is waiting for payments-team',
  waiting: {
    title: '13 findings to handle', levels: '7 errors · 6 warnings', action: { text: 'See the findings', run: () => {} },
    types: [{ key: 'security', name: 'Security', count: 9, open: () => {} }, { key: 'agents', name: 'Agents', count: 4, open: () => {} }],
    notes: ['7 examples to review']
  },
  pullRequests: [{ address: 'https://github.com/o/r/pull/42', forge: 'GitHub', number: '42', kind: 'examples', file: 'openapi.yaml', status: 'Opened' }],
  archives: [{ name: 'order-1.zip', href: 'http://foundry/a.zip' }],
  noDelivery: false,
  deliveredExamples: { rows: [], empty: '[ui.deliveredExamples.empty]', reading: null, stale: null },
  proposedContracts: null,
  contractEvolutions: null,
  sentEvolutions: null,
  consumerNotices: null,
  log: [{ key: 0, who: 'Ada', what: 'accepted getOrder', when: 'GET /orders · 10:00' }],
  teamRule: { title: 'Team rule', summary: 'auto-accepted 2 examples', state: 'on' },
  mergeRule: { title: 'Team rule', summary: 'auto-merged 1 pull requests', state: 'merge off' },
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
  }
};

const pendingContract: OverviewViewModel['proposedContracts'] = { intro: '', unavailable: null, refusal: null, rows: [{
  key: 'a', flow: 'webhooks', proposed: 'proposed on 2026-12-09', operations: '3 operations', state: 'pending review', decided: false,
  read: { text: 'Read', expanded: false, run: () => {} }, reading: null,
  decisions: [{ id: 'accept', text: 'Accept', disabled: false, run: () => {} }, { id: 'reject', text: 'Reject', disabled: false, run: () => {} }]
}] };

describe('OverviewView', () => {
  it('begins with what waits: a sentence, one main action, then each type with its number (#1165 AC-01)', () => {
    const [see, agents] = [vi.fn(), vi.fn()];
    const { waiting } = viewModel;
    const { container } = render(<OverviewView viewModel={{ ...viewModel, proposedContracts: pendingContract, waiting: {
      ...waiting, action: { text: 'See the findings', run: see }, types: [waiting.types[0]!, { ...waiting.types[1]!, open: agents }]
    } }} />);
    const page = within(container);
    expect(page.getAllByRole('heading').slice(0, 2).map(heading => [heading.tagName, heading.textContent])).toEqual([['H2', '[ui.tab.overview]'], ['H3', '13 findings to handle']]);
    const zone = within(page.getByRole('region', { name: '13 findings to handle' }));
    expect(zone.getByText('7 errors · 6 warnings')).toBeTruthy();
    expect(zone.getByText('7 examples to review')).toBeTruthy();
    const types = zone.getByRole('list', { name: '[ui.overview.findings.byType]' });
    expect(within(types).getAllByRole('listitem').map(item => within(item).getByRole('button').textContent)).toEqual(['Security 9', 'Agents 4']);
    expect(page.getAllByRole('button').filter(button => button.classList.contains('primary')).map(button => button.textContent)).toEqual(['See the findings']);
    fireEvent.click(zone.getByRole('button', { name: 'See the findings' }));
    fireEvent.click(zone.getByRole('button', { name: 'Agents 4' }));
    expect([see.mock.calls.length, agents.mock.calls.length]).toEqual([1, 1]);
  });

  it('says that nothing waits in one sentence, without any action (#1165 AC-03)', () => {
    const { container } = render(<OverviewView viewModel={{ ...viewModel, waiting: { title: 'Nothing is waiting.', levels: '', action: null, types: [], notes: [] } }} />);
    const zone = within(container).getByRole('region', { name: 'Nothing is waiting.' });
    expect(zone.textContent).toBe('Nothing is waiting.');
    expect(within(zone).queryByRole('button')).toBeNull();
  });

  it('writes the zones with their ids', () => {
    const { container } = render(<OverviewView viewModel={viewModel} />);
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

  it('shows the proposed contracts, the notices to the consumers and the coverage of a proposal only when there is something to say', () => {
    const names = (shown: OverviewViewModel) => {
      const { container, unmount } = render(<OverviewView viewModel={shown} />);
      const main = within(container.querySelector('.columns') as HTMLElement).getAllByRole('region').map(region => region.getAttribute('aria-labelledby'));
      unmount();
      return main;
    };
    expect(names({ ...viewModel, operationCoverage: null, techniqueCoverage: null })).toEqual(['waiting-title', 'delivered-examples-title', 'deliveries-title', 'log-title']);
    expect(names({ ...viewModel, proposedContracts: pendingContract,
      contractEvolutions: { title: 'Agents', intro: '', waiting: [], decided: null, unavailable: 'Not read this time.', refusal: null, outcome: null, deciding: false,
        accept: () => undefined, reject: () => undefined },
      sentEvolutions: { title: 'Asked', intro: '', rows: [], unavailable: 'Not read this time.' }, consumerNotices: { intro: '', rows: [], unavailable: 'Not read this time.' } })).toEqual([
      'waiting-title', 'contract-evolutions-title', 'proposed-contracts-title', 'sent-evolutions-title', 'consumer-notices-title', 'operations-coverage-title', 'delivered-examples-title', 'coverage-title', 'deliveries-title', 'log-title']);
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

  it('writes the coverage of the proposal with its figures, bars and flags', () => {
    const { container } = render(<OverviewView viewModel={viewModel} />);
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
});
