import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CatalogueView } from './CatalogueView';
import type { CatalogueViewModel } from '../useCatalogueViewModel/useCatalogueViewModel';

const viewModel = (overrides: Partial<CatalogueViewModel> = {}): CatalogueViewModel => ({
  label: key => `[${key}]`,
  rows: [
    { key: 'acme-payments 2.3.0', name: 'acme-payments', protocol: 'REST', owner: 'payments-team', kind: 'team', version: 'v2.3.0', description: null, imported: 'importée le 2026-12-09 à 10:12',
      audit: 'audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20', auditFailed: false, proposal: null,
      divergences: '1 écart cassant · 3 non cassants, dont 1 accepté · vérifié il y a 40 min', operations: true,
      examples: '12 exemples relus et livrés au 2026-12-08', protocolKey: 'rest', divergencesTone: 'warn', auditTone: 'warn', examplesTone: 'ok', breaking: null, scores: [], contribution: null },
    { key: 'orders-events 1.2.0', name: 'orders-events', protocol: 'Événements', owner: 'logistics-team', kind: 'team', version: 'v1.2.0', description: null, imported: 'importée le 2026-12-09 à 10:12',
      audit: null, auditFailed: false, proposal: null, divergences: null, operations: false,
      examples: 'aucun exemple relu et livré', protocolKey: 'event', divergencesTone: null, auditTone: null, examplesTone: 'none', breaking: null, scores: [], contribution: null },
    { key: 'legacy-invoices 1.0.0', name: 'legacy-invoices', protocol: 'REST', owner: 'propriétaire inconnu', kind: 'unknown', version: 'v1.0.0', description: null, imported: 'importée le 2026-12-01 à 08:00',
      audit: 'audit en échec le 2026-12-09 à 10:20', auditFailed: true, proposal: null, divergences: 'pas de trafic observé', operations: true,
      examples: 'aucun exemple relu et livré', protocolKey: 'rest', divergencesTone: 'none', auditTone: 'warn', examplesTone: 'none', breaking: null, scores: [], contribution: null }],
  empty: null,
  verification: 'vérifié il y a 8 min',
  verifiedAt: '2026-12-10T09:00:00Z',
  verifiedOn: '2026-12-10 10:00',
  stale: false,
  counts: '24 API · 6 équipes',
  scopes: [
    { value: 'all', label: 'Toutes', chosen: true },
    { value: 'mine', label: 'Mes API', chosen: false },
    { value: 'common', label: 'Sans propriétaire', chosen: false }],
  chooseScope: vi.fn(),
  protocol: '',
  protocols: [{ value: 'REST', label: 'REST', chosen: false }, { value: 'EVENT', label: 'Événements', chosen: false }, { value: 'GRAPHQL', label: 'GraphQL', chosen: false }],
  chooseProtocol: vi.fn(),
  state: '',
  states: [{ value: 'without-contract', label: 'Sans contrat', chosen: false }, { value: 'proposed', label: 'Contrat proposé', chosen: false },
    { value: 'divergences', label: 'Avec écarts', chosen: false }],
  chooseState: vi.fn(),
  sort: 'verified',
  sorts: [{ value: 'verified', label: 'dernière vérification' }, { value: 'name', label: 'nom' }],
  chooseSort: vi.fn(),
  recentChanges: [{ key: '0 acme-payments 3.0.0', api: 'acme-payments', text: 'acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09', breaking: true, verdict: 'cassant', said: null }],
  recentEmpty: null,
  recentDivergences: null,
  reliability: [{ key: 'trafficConfronted', label: 'Contrats confrontés au trafic', value: '21 / 24' },
    { key: 'replayedExamples', label: 'Exemples rejoués dans Microcks', value: '1312' }, { key: 'owned', label: 'API avec propriétaire', value: '19 / 24' }],
  indexUrl: 'http://foundry/llms.txt',
  openChanges: vi.fn(),
  openOperations: vi.fn(),
  openProposed: vi.fn(),
  ...overrides
});

afterEach(cleanup);

describe('CatalogueView', () => {
  it('writes the header, the filters, then one card per API in the order of the ViewModel, beside the « Changements récents » panel', () => {
    const { container } = render(<CatalogueView viewModel={viewModel()} />);
    expect(container.querySelector('section#catalogue')?.getAttribute('aria-labelledby')).toBe('catalogue-title');
    expect(container.querySelector('h2#catalogue-title')?.textContent).toBe('[ui.catalogue.title]');
    expect(container.querySelector('.apis > .filters')).not.toBeNull();
    expect([...container.querySelectorAll('.cards > li > article.api-card h3')].map(title => title.textContent))
      .toEqual(['acme-payments', 'orders-events', 'legacy-invoices']);
    expect(container.querySelector('.columns > .side > #recent-changes h3')?.textContent).toBe('[ui.catalogue.recent.title]');
    expect(container.querySelector('table')).toBeNull();
    expect(container.querySelector('.empty')).toBeNull();
  });

  // EP-001-S20 (FR-102, FR-104): the « Fiabilité du catalogue » panel under « Changements récents ».
  it('writes the « Fiabilité du catalogue » panel under « Changements récents », each count after what it counts', () => {
    const { container } = render(<CatalogueView viewModel={viewModel()} />);
    const panel = screen.getByRole('complementary', { name: '[ui.catalogue.reliability.title]' });
    expect([...panel.querySelectorAll('dt')].map(term => term.textContent)).toEqual(['Contrats confrontés au trafic', 'Exemples rejoués dans Microcks', 'API avec propriétaire']);
    expect(screen.getAllByRole('definition').map(count => count.textContent)).toEqual(['21 / 24', '1312', '19 / 24']);
    expect([...container.querySelectorAll('.side > aside')].map(aside => aside.id)).toEqual(['recent-changes', 'catalogue-reliability']);
  });

  it('writes no « Fiabilité du catalogue » panel before the first pass', () => {
    render(<CatalogueView viewModel={viewModel({ reliability: null })} />);
    expect(screen.queryByRole('complementary', { name: '[ui.catalogue.reliability.title]' })).toBeNull();
  });

  // EP-001-S19 (FR-101, NFR-03): what Foundry counted in the header, and the order of the APIs beside the title.
  it('writes the APIs and teams Foundry counted in the header, none before its first count', () => {
    render(<CatalogueView viewModel={viewModel()} />);
    expect(screen.getByText('24 API · 6 équipes')).toBeTruthy();
    cleanup();
    const { container } = render(<CatalogueView viewModel={viewModel({ counts: null })} />);
    expect(container.querySelector('.zone-header .counts')).toBeNull();
  });

  it('offers to sort by last verification or by name, shows the order chosen and hands the one chosen to the ViewModel', () => {
    const chooseSort = vi.fn();
    render(<CatalogueView viewModel={viewModel({ chooseSort })} />);
    const sort = screen.getByRole<HTMLSelectElement>('combobox', { name: '[ui.catalogue.sort]' });
    expect([...sort.options].map(option => [option.value, option.textContent])).toEqual([['verified', 'dernière vérification'], ['name', 'nom']]);
    expect(sort.value).toBe('verified');
    fireEvent.change(sort, { target: { value: 'name' } });
    expect(chooseSort).toHaveBeenCalledWith('name');
  });

  // EP-002-S02 (FR-202): the index of the catalogue for an agent, linked from the header of the page.
  it('links the index of the catalogue for an agent from its header', () => {
    const { container } = render(<CatalogueView viewModel={viewModel()} />);
    const link = container.querySelector('header.zone-header a.agents-index');
    expect(link?.getAttribute('href')).toBe('http://foundry/llms.txt');
    expect(link?.textContent).toBe('[ui.catalogue.agentsIndex]');
  });

  it('says that the catalogue lists no API, without cards', () => {
    const { container } = render(<CatalogueView viewModel={viewModel({ rows: [], empty: 'Aucune API au catalogue' })} />);
    expect(container.querySelector('.empty')?.textContent).toBe('Aucune API au catalogue');
    expect(container.querySelector('.cards')).toBeNull();
  });

  it('shows only its header until the catalogue is read', () => {
    const { container } = render(<CatalogueView viewModel={viewModel({ rows: null })} />);
    expect(container.querySelector('h2#catalogue-title')).not.toBeNull();
    expect(container.querySelector('.cards')).toBeNull();
  });

  it('dates the last verification under the header, marked stale only when the catalogue is', () => {
    const fresh = render(<CatalogueView viewModel={viewModel()} />);
    expect(fresh.container.querySelector('.zone-header p.verified')?.textContent).toBe('vérifié il y a 8 min');
    const date = fresh.container.querySelector('.zone-header p.verified time');
    expect([date?.getAttribute('datetime'), date?.getAttribute('title')]).toEqual(['2026-12-10T09:00:00Z', '2026-12-10 10:00']);
    expect(fresh.container.querySelector('.verified.stale')).toBeNull();
    cleanup();
    const stale = render(<CatalogueView viewModel={viewModel({ verification: 'ancienne · vérifié il y a 7 j 1 h', stale: true })} />);
    expect(stale.container.querySelector('.zone-header p.verified.stale')?.textContent).toBe('ancienne · vérifié il y a 7 j 1 h');
    cleanup();
    const never = render(<CatalogueView viewModel={viewModel({ verification: null, verifiedAt: null, verifiedOn: null })} />);
    expect(never.container.querySelector('.verified')).toBeNull();
  });

  it('hands each choice of the filters to the ViewModel', () => {
    const vm = viewModel();
    const { container } = render(<CatalogueView viewModel={vm} />);
    fireEvent.click(container.querySelectorAll<HTMLInputElement>('fieldset.scope input[type="radio"]')[1]!);
    fireEvent.click(container.querySelector<HTMLButtonElement>('.protocols button.chip')!);
    fireEvent.click(container.querySelectorAll<HTMLButtonElement>('.states button.chip')[2]!);
    expect(vm.chooseScope).toHaveBeenCalledWith('mine');
    expect(vm.chooseProtocol).toHaveBeenCalledWith('REST');
    expect(vm.chooseState).toHaveBeenCalledWith('divergences');
  });

  it('opens the « Changements » page of an API from its card and from the « Changements récents » panel, its operations and its proposed contract', () => {
    const vm = viewModel();
    const { container } = render(<CatalogueView viewModel={vm} />);
    fireEvent.click(container.querySelector('.cards > li:last-child h3 button')!);
    expect(vm.openChanges).toHaveBeenLastCalledWith('legacy-invoices');
    fireEvent.click(container.querySelector('#recent-changes li button')!);
    expect(vm.openChanges).toHaveBeenLastCalledWith('acme-payments');
    fireEvent.click(container.querySelector('.cards > li:first-child button.operations')!);
    expect(vm.openOperations).toHaveBeenLastCalledWith('acme-payments');
  });

  it('opens the proposed contract of an API without contract from its card', () => {
    const vm = viewModel({ rows: [{ ...viewModel().rows![0]!, name: 'loyalty-points', proposal: 'contrat proposé : en revue depuis le 2026-12-04', operations: false }] });
    const { container } = render(<CatalogueView viewModel={vm} />);
    fireEvent.click(container.querySelector('.cards button.proposal')!);
    expect(vm.openProposed).toHaveBeenCalledWith('loyalty-points');
  });
});
