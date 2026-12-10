import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CatalogueView } from './CatalogueView';
import type { CatalogueViewModel } from '../useCatalogueViewModel/useCatalogueViewModel';

const viewModel = (overrides: Partial<CatalogueViewModel> = {}): CatalogueViewModel => ({
  label: key => `[${key}]`,
  rows: [
    { key: 'acme-payments 2.3.0', name: 'acme-payments', owner: 'payments-team', kind: 'team', version: 'v2.3.0', imported: 'importée le 2026-12-09 à 10:12' },
    { key: 'legacy-invoices 1.0.0', name: 'legacy-invoices', owner: 'propriétaire inconnu', kind: 'unknown', version: 'v1.0.0', imported: 'importée le 2026-12-01 à 08:00' }],
  empty: null,
  verification: 'vérifié il y a 8 min',
  stale: false,
  scopes: [
    { value: 'all', label: 'Toutes', chosen: true },
    { value: 'mine', label: 'Mes API', chosen: false },
    { value: 'common', label: 'Communes', chosen: false }],
  chooseScope: vi.fn(),
  protocol: '',
  protocols: ['REST'],
  chooseProtocol: vi.fn(),
  ...overrides
});

afterEach(cleanup);

describe('CatalogueView', () => {
  it('writes the header and one row per API: its name, owner, version and import date', () => {
    const { container } = render(<CatalogueView viewModel={viewModel()} />);
    expect(container.querySelector('section#catalogue')?.getAttribute('aria-labelledby')).toBe('catalogue-title');
    expect(container.querySelector('h2#catalogue-title')?.textContent).toBe('[ui.catalogue.title]');
    expect([...container.querySelectorAll('thead th')].map(cell => cell.textContent))
      .toEqual(['[ui.catalogue.api]', '[ui.catalogue.owner]', '[ui.catalogue.version]', '[ui.catalogue.importedAt]']);
    expect([...container.querySelectorAll('tbody tr')].map(row => [...row.children].map(cell => cell.textContent))).toEqual([
      ['acme-payments', 'payments-team', 'v2.3.0', 'importée le 2026-12-09 à 10:12'],
      ['legacy-invoices', 'propriétaire inconnu', 'v1.0.0', 'importée le 2026-12-01 à 08:00']]);
    expect(container.querySelector('tbody tr:last-child td.owner.unknown')).not.toBeNull();
    expect(container.querySelector('.empty')).toBeNull();
  });

  it('says that the catalogue lists no API, without a table', () => {
    const { container } = render(<CatalogueView viewModel={viewModel({ rows: [], empty: 'Aucune API au catalogue' })} />);
    expect(container.querySelector('.empty')?.textContent).toBe('Aucune API au catalogue');
    expect(container.querySelector('table')).toBeNull();
  });

  it('shows only its header until the catalogue is read', () => {
    const { container } = render(<CatalogueView viewModel={viewModel({ rows: null })} />);
    expect(container.querySelector('h2#catalogue-title')).not.toBeNull();
    expect(container.querySelector('table')).toBeNull();
  });

  it('dates the last verification under the header, marked stale only when the catalogue is', () => {
    const fresh = render(<CatalogueView viewModel={viewModel()} />);
    expect(fresh.container.querySelector('.zone-header p.verified')?.textContent).toBe('vérifié il y a 8 min');
    expect(fresh.container.querySelector('.verified.stale')).toBeNull();
    cleanup();
    const stale = render(<CatalogueView viewModel={viewModel({ verification: 'ancienne · vérifié il y a 7 j 1 h', stale: true })} />);
    expect(stale.container.querySelector('.zone-header p.verified.stale')?.textContent).toBe('ancienne · vérifié il y a 7 j 1 h');
    cleanup();
    const never = render(<CatalogueView viewModel={viewModel({ verification: null })} />);
    expect(never.container.querySelector('.verified')).toBeNull();
  });

  it('offers « Toutes », « Mes API », « Communes » and the protocols Foundry offers, and hands each choice to the ViewModel', () => {
    const vm = viewModel();
    const { container } = render(<CatalogueView viewModel={vm} />);
    const filters = container.querySelector('.filters[role="group"]');
    expect(filters?.getAttribute('aria-label')).toBe('[ui.catalogue.filters]');
    expect(filters?.querySelector('legend')?.textContent).toBe('[ui.catalogue.scope]');
    const radios = [...container.querySelectorAll<HTMLInputElement>('input[type="radio"][name="catalogue-scope"]')];
    expect(radios.map(radio => [radio.value, radio.checked, radio.parentElement?.textContent])).toEqual([
      ['all', true, 'Toutes'], ['mine', false, 'Mes API'], ['common', false, 'Communes']]);
    const select = container.querySelector<HTMLSelectElement>('label.protocol select')!;
    expect([...select.options].map(option => [option.value, option.textContent])).toEqual([['', '[ui.catalogue.protocol.any]'], ['REST', 'REST']]);
    fireEvent.click(radios[2]!);
    fireEvent.change(select, { target: { value: 'REST' } });
    expect(vm.chooseScope).toHaveBeenCalledWith('common');
    expect(vm.chooseProtocol).toHaveBeenCalledWith('REST');
  });
});
