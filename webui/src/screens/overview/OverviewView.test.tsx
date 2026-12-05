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
  mergeRule: { title: 'Team rule', summary: 'auto-merged 1 pull requests', state: 'merge off' }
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
});
