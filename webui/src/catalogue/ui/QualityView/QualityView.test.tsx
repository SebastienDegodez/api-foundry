import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { QualityView } from './QualityView';
import type { QualityViewModel } from '../useQualityViewModel/useQualityViewModel';

const viewModel = (overrides: Partial<QualityViewModel> = {}): QualityViewModel => ({
  label: key => `[${key}]`,
  verification: 'vérifié il y a 8 min', verifiedAt: '2026-12-10T09:00:00Z', verifiedOn: '2026-12-10 10:00', stale: false,
  reliability: [{ key: 'trafficConfronted', label: 'Contrats confrontés au trafic', value: '21 / 24' }, { key: 'owned', label: 'API avec propriétaire', value: '19 / 24' }],
  rows: [
    { key: 'acme-orders 1.2.0', name: 'acme-orders', agents: 'Machine-readable · 60 %', humans: 'Base · 72 %', divergences: '4, dont 1 accepté', examples: '5 relus', audit: '1 erreur' },
    { key: 'orders-events 1.0.0', name: 'orders-events', agents: null, humans: null, divergences: null, examples: 'aucun', audit: null }],
  empty: null,
  order: 'name',
  orders: [{ value: 'name', label: 'nom' }, { value: 'agents', label: 'note pour les agents' }],
  chooseOrder: vi.fn(),
  openQuality: vi.fn(),
  ...overrides
});

afterEach(cleanup);

describe('QualityView', () => {
  it('dates the last verification and counts the whole catalogue', () => {
    render(<QualityView viewModel={viewModel()} />);
    const date = screen.getByText('vérifié il y a 8 min');
    expect([date.getAttribute('datetime'), date.title]).toEqual(['2026-12-10T09:00:00Z', '2026-12-10 10:00']);
    expect(date.closest('.stale')).toBeNull();
    expect(screen.getAllByRole('term').map(term => term.textContent)).toEqual(['Contrats confrontés au trafic', 'API avec propriétaire']);
    expect(screen.getAllByRole('definition').map(count => count.textContent)).toEqual(['21 / 24', '19 / 24']);
  });

  it('marks a stale verification, and writes neither date nor counts before the first pass', () => {
    render(<QualityView viewModel={viewModel({ stale: true })} />);
    expect(screen.getByText('vérifié il y a 8 min').closest('.stale')).not.toBeNull();
    cleanup();
    const { container } = render(<QualityView viewModel={viewModel({ verification: null, reliability: null })} />);
    expect(container.querySelector('.verified, dl')).toBeNull();
  });

  it('puts the APIs side by side, a dash where a fact does not apply', () => {
    render(<QualityView viewModel={viewModel()} />);
    expect(screen.getAllByRole('row').map(row => [...row.children].map(cell => cell.textContent))).toEqual([
      ['[ui.catalogue.api]', '[ui.quality.column.agents]', '[ui.quality.column.humans]', '[ui.quality.column.divergences]', '[ui.quality.column.examples]', '[ui.quality.column.audit]'],
      ['acme-orders', 'Machine-readable · 60 %', 'Base · 72 %', '4, dont 1 accepté', '5 relus', '1 erreur'],
      ['orders-events', '–', '–', '–', 'aucun', '–']]);
  });

  it('opens the quality of an API from its name and hands the order chosen to the ViewModel', () => {
    const vm = viewModel();
    render(<QualityView viewModel={vm} />);
    fireEvent.click(screen.getByRole('button', { name: 'acme-orders' }));
    expect(vm.openQuality).toHaveBeenCalledWith('acme-orders');
    fireEvent.change(screen.getByRole('combobox', { name: '[ui.catalogue.sort]' }), { target: { value: 'agents' } });
    expect(vm.chooseOrder).toHaveBeenCalledWith('agents');
  });

  it('says that there is no API to compare, without table', () => {
    render(<QualityView viewModel={viewModel({ rows: [], empty: 'Aucune API à comparer' })} />);
    expect(screen.getByText('Aucune API à comparer')).toBeTruthy();
    expect(screen.queryByRole('table')).toBeNull();
  });
});
