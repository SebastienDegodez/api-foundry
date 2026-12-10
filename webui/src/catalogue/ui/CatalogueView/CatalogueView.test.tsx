import { cleanup, render } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { CatalogueView } from './CatalogueView';
import type { CatalogueViewModel } from '../useCatalogueViewModel/useCatalogueViewModel';

const viewModel = (overrides: Partial<CatalogueViewModel> = {}): CatalogueViewModel => ({
  label: key => `[${key}]`,
  rows: [
    { key: 'acme-payments 2.3.0', name: 'acme-payments', owner: 'payments-team', kind: 'team', version: 'v2.3.0', imported: 'importée le 2026-12-09 à 10:12' },
    { key: 'legacy-invoices 1.0.0', name: 'legacy-invoices', owner: 'propriétaire inconnu', kind: 'unknown', version: 'v1.0.0', imported: 'importée le 2026-12-01 à 08:00' }],
  empty: null,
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
});
