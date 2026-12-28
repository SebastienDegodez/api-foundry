import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RecentChangesPanel } from './RecentChangesPanel';

afterEach(cleanup);

const lines = [
  { key: '0 acme-payments 3.1.0', api: 'acme-payments', text: 'acme-payments v3.0.0 → v3.1.0 · 0 cassant · 2026-12-11', breaking: false, verdict: 'compatible', said: null },
  { key: '1 acme-orders 3.0.0', api: 'acme-orders', text: 'acme-orders v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09', breaking: true, verdict: 'cassant', said: 'PENDING retirée de l\'énumération status de la réponse, et 2 autres changements' }
];

describe('RecentChangesPanel', () => {
  it('writes each recent change in the order given after the chip of its verdict, marks the breaking ones and opens the page of its API', () => {
    const onOpen = vi.fn();
    const { container } = render(<RecentChangesPanel title="Changements récents" lines={lines} divergences={null} empty={null} onOpen={onOpen} />);
    expect(container.querySelector('aside#recent-changes h3')?.textContent).toBe('Changements récents');
    expect([...container.querySelectorAll('li')].map(item => [item.querySelector('.verdict')?.textContent, item.querySelector('button')?.textContent, item.className])).toEqual([
      ['compatible', 'acme-payments v3.0.0 → v3.1.0 · 0 cassant · 2026-12-11', ''],
      ['cassant', 'acme-orders v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09', 'breaking']]);
    fireEvent.click(container.querySelector('li.breaking button')!);
    expect(onOpen).toHaveBeenCalledWith('acme-orders');
    expect(container.querySelector('.none')).toBeNull();
  });

  // EP-001-S21: what each version proposed changes, under its line, then the divergences no team accepted.
  it('writes under a line what its version changes, then each divergence after the chip « écart », which opens the page of its API', () => {
    const onOpen = vi.fn();
    render(<RecentChangesPanel title="Changements récents" lines={lines} empty={null} onOpen={onOpen}
      divergences={[{ key: '0 acme-geo', api: 'acme-geo', text: 'acme-geo · GET /zones · status : une valeur hors de son enum · 2026-12-08', verdict: 'écart' }]} />);
    const items = screen.getAllByRole('listitem');
    expect(items.map(item => item.textContent)).toEqual([
      'compatibleacme-payments v3.0.0 → v3.1.0 · 0 cassant · 2026-12-11',
      'cassantacme-orders v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09PENDING retirée de l\'énumération status de la réponse, et 2 autres changements',
      'écartacme-geo · GET /zones · status : une valeur hors de son enum · 2026-12-08']);
    fireEvent.click(screen.getByRole('button', { name: 'acme-geo · GET /zones · status : une valeur hors de son enum · 2026-12-08' }));
    expect(onOpen).toHaveBeenCalledWith('acme-geo');
  });

  it('lists the divergences alone when no version is being compared', () => {
    render(<RecentChangesPanel title="Changements récents" lines={[]} empty={null} onOpen={() => {}}
      divergences={[{ key: '0 acme-geo', api: 'acme-geo', text: 'acme-geo · GET /zones · status : une valeur hors de son enum · 2026-12-08', verdict: 'écart' }]} />);
    expect(screen.getAllByRole('listitem')).toHaveLength(1);
  });

  it('says that no version is being compared, without a list', () => {
    const { container } = render(<RecentChangesPanel title="Changements récents" lines={[]} divergences={null} empty="Aucune version proposée" onOpen={() => {}} />);
    expect(container.querySelector('.none')?.textContent).toBe('Aucune version proposée');
    expect(container.querySelector('ul')).toBeNull();
  });

  it('shows only its title until the catalogue is read', () => {
    const { container } = render(<RecentChangesPanel title="Changements récents" lines={null} divergences={null} empty={null} onOpen={() => {}} />);
    expect(container.querySelector('h3')).not.toBeNull();
    expect(container.querySelector('ul, .none')).toBeNull();
  });
});
