import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CatalogueView } from './CatalogueView';
import type { CatalogueRow } from '../../application/catalogue';
import type { CatalogueViewModel } from '../useCatalogueViewModel/useCatalogueViewModel';

const row = (name: string, overrides: Partial<CatalogueRow> = {}): CatalogueRow => ({
  key: name, name, protocol: 'REST', protocolKey: 'rest', owner: 'payments-team', kind: 'team', version: 'v2.3.0', description: null, breaking: null,
  opens: 'operations', ...overrides
});

const viewModel = (overrides: Partial<CatalogueViewModel> = {}): CatalogueViewModel => ({
  label: key => `[${key}]`,
  rows: [row('acme-payments'), row('orders-events'), row('loyalty-points', { opens: 'proposed' })],
  empty: null,
  staleness: null,
  counts: '24 API · 6 équipes',
  scopes: [{ value: 'all', label: 'Toutes', chosen: true }, { value: 'mine', label: 'Mes API', chosen: false }],
  chooseScope: vi.fn(),
  protocol: '',
  protocols: [{ value: 'REST', label: 'REST', chosen: false }],
  chooseProtocol: vi.fn(),
  state: '',
  states: [{ value: 'divergences', label: 'Avec écarts', chosen: false }],
  chooseState: vi.fn(),
  refined: 0,
  sort: 'verified',
  sorts: [{ value: 'verified', label: 'dernière vérification' }, { value: 'name', label: 'nom' }],
  chooseSort: vi.fn(),
  open: vi.fn(),
  ...overrides
});

const cards = () => screen.queryAllByRole('article');

afterEach(cleanup);

describe('CatalogueView', () => {
  it('writes its title, the APIs and teams counted, the filters, then one card per API in the order of the ViewModel, and no panel beside them', () => {
    render(<CatalogueView viewModel={viewModel()} />);
    const page = screen.getByRole('region', { name: '[ui.catalogue.title]' });
    expect(within(page).getByText('24 API · 6 équipes')).toBeTruthy();
    expect(within(page).getByRole('group', { name: '[ui.catalogue.filters]' })).toBeTruthy();
    expect(cards().map(card => within(card).getByRole('heading').textContent)).toEqual(['acme-payments', 'orders-events', 'loyalty-points']);
    expect(within(page).queryByRole('complementary')).toBeNull();
  });

  it('puts what is asked of the person above the APIs', () => {
    render(<CatalogueView viewModel={viewModel()} notice={<p>À valider</p>} />);
    expect(screen.getByText('À valider').compareDocumentPosition(cards()[0]!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('warns that the last verification is stale, only when it is', () => {
    render(<CatalogueView viewModel={viewModel({ staleness: 'ancienne · vérifié il y a 7 j 1 h' })} />);
    expect(screen.getByText('ancienne · vérifié il y a 7 j 1 h')).toBeTruthy();
    cleanup();
    const { container } = render(<CatalogueView viewModel={viewModel()} />);
    expect(container.querySelector('.stale')).toBeNull();
  });

  it('says that the catalogue lists no API, without cards', () => {
    render(<CatalogueView viewModel={viewModel({ rows: [], empty: 'Aucune API au catalogue' })} />);
    expect(screen.getByText('Aucune API au catalogue')).toBeTruthy();
    expect(screen.queryByRole('list')).toBeNull();
  });

  it('shows only its header and its filters until the catalogue is read', () => {
    render(<CatalogueView viewModel={viewModel({ rows: null, counts: null })} />);
    expect(screen.getByRole('heading', { name: '[ui.catalogue.title]' })).toBeTruthy();
    expect(cards()).toHaveLength(0);
  });

  it('opens what each card opens', () => {
    const vm = viewModel();
    render(<CatalogueView viewModel={vm} />);
    fireEvent.click(screen.getByRole('button', { name: 'loyalty-points' }));
    expect(vm.open).toHaveBeenCalledWith('proposed', 'loyalty-points');
  });
});
