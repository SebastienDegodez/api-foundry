import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CatalogueView } from './CatalogueView';
import type { CatalogueViewModel } from '../useCatalogueViewModel/useCatalogueViewModel';

const viewModel = (overrides: Partial<CatalogueViewModel> = {}): CatalogueViewModel => ({
  label: key => `[${key}]`,
  rows: [
    { key: 'acme-payments 2.3.0', name: 'acme-payments', protocol: 'REST', owner: 'payments-team', kind: 'team', version: 'v2.3.0', imported: 'importée le 2026-12-09 à 10:12',
      audit: 'audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20', auditFailed: false, proposal: null,
      divergences: '1 écart cassant · 3 non cassants, dont 1 accepté · vérifié il y a 40 min', operations: true,
      examples: '12 exemples relus et livrés au 2026-12-08' },
    { key: 'orders-events 1.2.0', name: 'orders-events', protocol: 'Événements', owner: 'logistics-team', kind: 'team', version: 'v1.2.0', imported: 'importée le 2026-12-09 à 10:12',
      audit: null, auditFailed: false, proposal: null, divergences: null, operations: false,
      examples: 'aucun exemple relu et livré' },
    { key: 'legacy-invoices 1.0.0', name: 'legacy-invoices', protocol: 'REST', owner: 'propriétaire inconnu', kind: 'unknown', version: 'v1.0.0', imported: 'importée le 2026-12-01 à 08:00',
      audit: 'audit en échec le 2026-12-09 à 10:20', auditFailed: true, proposal: null, divergences: 'pas de trafic observé', operations: true,
      examples: 'aucun exemple relu et livré' }],
  empty: null,
  verification: 'vérifié il y a 8 min',
  verifiedAt: '2026-12-10T09:00:00Z',
  verifiedOn: '2026-12-10 10:00',
  stale: false,
  scopes: [
    { value: 'all', label: 'Toutes', chosen: true },
    { value: 'mine', label: 'Mes API', chosen: false },
    { value: 'common', label: 'Communes', chosen: false }],
  chooseScope: vi.fn(),
  protocol: '',
  protocols: [{ value: 'REST', label: 'REST' }, { value: 'EVENT', label: 'Événements' }, { value: 'GRAPHQL', label: 'GraphQL' }],
  chooseProtocol: vi.fn(),
  state: '',
  states: [{ value: 'without-contract', label: 'Sans contrat' }, { value: 'proposed', label: 'Contrat proposé' },
    { value: 'divergences', label: 'Avec écarts' }],
  chooseState: vi.fn(),
  recentChanges: [{ key: '0 acme-payments 3.0.0', api: 'acme-payments', text: 'acme-payments v2.4.1 → v3.0.0 · 1 cassant · 2026-12-09', breaking: true }],
  recentEmpty: null,
  openChanges: vi.fn(),
  openOperations: vi.fn(),
  openProposed: vi.fn(),
  ...overrides
});

afterEach(cleanup);

describe('CatalogueView', () => {
  it('writes the header and one row per API: its name, protocol, owner, version, import date, the dated summary of its audit and its divergences, none for an Events API', () => {
    const { container } = render(<CatalogueView viewModel={viewModel()} />);
    expect(container.querySelector('section#catalogue')?.getAttribute('aria-labelledby')).toBe('catalogue-title');
    expect(container.querySelector('h2#catalogue-title')?.textContent).toBe('[ui.catalogue.title]');
    expect([...container.querySelectorAll('thead th')].map(cell => cell.textContent))
      .toEqual(['[ui.catalogue.api]', '[ui.catalogue.protocol]', '[ui.catalogue.owner]', '[ui.catalogue.version]', '[ui.catalogue.importedAt]', '[ui.catalogue.lastAudit]',
        '[ui.catalogue.divergences]', '[ui.catalogue.examples]', '[ui.catalogue.operations]']);
    expect([...container.querySelectorAll('tbody tr')].map(row => [...row.children].map(cell => cell.textContent))).toEqual([
      ['acme-payments', 'REST', 'payments-team', 'v2.3.0', 'importée le 2026-12-09 à 10:12', 'audit : 2 erreurs, 5 avertissements · audité le 2026-12-09 à 10:20',
        '1 écart cassant · 3 non cassants, dont 1 accepté · vérifié il y a 40 min', '12 exemples relus et livrés au 2026-12-08',
        '[ui.catalogue.operations.open]'],
      ['orders-events', 'Événements', 'logistics-team', 'v1.2.0', 'importée le 2026-12-09 à 10:12', '', '', 'aucun exemple relu et livré', ''],
      ['legacy-invoices', 'REST', 'propriétaire inconnu', 'v1.0.0', 'importée le 2026-12-01 à 08:00', 'audit en échec le 2026-12-09 à 10:20', 'pas de trafic observé',
        'aucun exemple relu et livré', '[ui.catalogue.operations.open]']]);
    expect([...container.querySelectorAll('tbody td.divergences')]).toHaveLength(3);
    expect(container.querySelector('tbody tr:nth-child(2) td.operations button')).toBeNull();
    // AC-04 of EP-001-S07: the examples of a card are « relus et livrés », never « vérifiés ».
    expect([...container.querySelectorAll('tbody td.examples')].map(cell => cell.textContent)).not.toContainEqual(expect.stringMatching(/vérifié/));
    expect(container.querySelector('tbody tr:last-child td.owner.unknown')).not.toBeNull();
    expect([...container.querySelectorAll('tbody td.audit')].map(cell => cell.classList.contains('failed'))).toEqual([false, false, true]);
    expect(container.querySelector('tbody a')).toBeNull();
    expect(container.querySelector('tbody .proposal')).toBeNull();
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

  it('names the scope group of each catalogue on the page apart', () => {
    const { container } = render(<><CatalogueView viewModel={viewModel()} /><CatalogueView viewModel={viewModel()} /></>);
    const groups = new Set([...container.querySelectorAll<HTMLInputElement>('fieldset.scope input[type="radio"]')].map(radio => radio.name));
    expect(groups.size).toBe(2);
  });

  it('offers « Toutes », « Mes API », « Communes » and the protocols Foundry offers, and hands each choice to the ViewModel', () => {
    const vm = viewModel();
    const { container } = render(<CatalogueView viewModel={vm} />);
    const filters = container.querySelector('.filters[role="group"]');
    expect(filters?.getAttribute('aria-label')).toBe('[ui.catalogue.filters]');
    expect(filters?.querySelector('legend')?.textContent).toBe('[ui.catalogue.scope]');
    const radios = [...container.querySelectorAll<HTMLInputElement>('fieldset.scope input[type="radio"]')];
    expect(radios[0]?.name).not.toBe('');
    expect(radios.map(radio => [radio.name, radio.value, radio.checked, radio.parentElement?.textContent])).toEqual([
      [radios[0]?.name, 'all', true, 'Toutes'], [radios[0]?.name, 'mine', false, 'Mes API'], [radios[0]?.name, 'common', false, 'Communes']]);
    const select = container.querySelector<HTMLSelectElement>('label.protocol select')!;
    expect([...select.options].map(option => [option.value, option.textContent])).toEqual([
      ['', '[ui.catalogue.protocol.any]'], ['REST', 'REST'], ['EVENT', 'Événements'], ['GRAPHQL', 'GraphQL']]);
    fireEvent.click(radios[2]!);
    fireEvent.change(select, { target: { value: 'GRAPHQL' } });
    expect(vm.chooseScope).toHaveBeenCalledWith('common');
    expect(vm.chooseProtocol).toHaveBeenCalledWith('GRAPHQL');
  });

  it('offers « Avec écarts » among the states, and hands that choice to the ViewModel', () => {
    const vm = viewModel();
    const { container } = render(<CatalogueView viewModel={vm} />);
    const state = container.querySelector<HTMLSelectElement>('.filters label.state select')!;
    expect([...state.options].map(option => [option.value, option.textContent])).toContainEqual(['divergences', 'Avec écarts']);
    expect(state.value).toBe('');
    fireEvent.change(state, { target: { value: 'divergences' } });
    expect(vm.chooseState).toHaveBeenLastCalledWith('divergences');
    fireEvent.change(state, { target: { value: '' } });
    expect(vm.chooseState).toHaveBeenLastCalledWith('');
  });

  it('opens the « Changements » page of an API from its name and from the « Changements récents » panel beside the table', () => {
    const openChanges = vi.fn();
    const { container } = render(<CatalogueView viewModel={viewModel({ openChanges })} />);
    fireEvent.click(container.querySelector('tbody tr:last-child th button')!);
    expect(openChanges).toHaveBeenLastCalledWith('legacy-invoices');
    expect(container.querySelector('tbody tr:first-child th button')?.getAttribute('title')).toBe('[ui.catalogue.changes.of]');
    expect(container.querySelector('#recent-changes h3')?.textContent).toBe('[ui.catalogue.recent.title]');
    fireEvent.click(container.querySelector('#recent-changes li button')!);
    expect(openChanges).toHaveBeenLastCalledWith('acme-payments');
  });

  it('opens the page of the operations of an API from its « Opérations » button', () => {
    const openOperations = vi.fn();
    const { container } = render(<CatalogueView viewModel={viewModel({ openOperations })} />);
    const button = container.querySelector<HTMLButtonElement>('tbody tr:first-child td.operations button')!;
    expect([button.textContent, button.getAttribute('title')]).toEqual(['[ui.catalogue.operations.open]', '[ui.catalogue.operations.of]']);
    fireEvent.click(button);
    expect(openOperations).toHaveBeenLastCalledWith('acme-payments');
  });

  it('offers « Tous les états », « Sans contrat », « Contrat proposé » and « Avec écarts », and hands the state chosen to the ViewModel', () => {
    const vm = viewModel({ state: 'proposed' });
    const { container } = render(<CatalogueView viewModel={vm} />);
    const select = container.querySelector<HTMLSelectElement>('.filters label.state select')!;
    expect(container.querySelector('.filters label.state')?.firstChild?.textContent).toBe('[ui.catalogue.state]');
    expect([...select.options].map(option => [option.value, option.textContent]))
      .toEqual([['', '[ui.catalogue.state.any]'], ['without-contract', 'Sans contrat'], ['proposed', 'Contrat proposé'], ['divergences', 'Avec écarts']]);
    expect(select.value).toBe('proposed');
    fireEvent.change(select, { target: { value: 'without-contract' } });
    fireEvent.change(select, { target: { value: '' } });
    expect(vm.chooseState).toHaveBeenNthCalledWith(1, 'without-contract');
    expect(vm.chooseState).toHaveBeenNthCalledWith(2, '');
  });

  it('writes an API without contract « sans contrat » with the dated review of its proposed contract, which opens it', () => {
    const openProposed = vi.fn();
    const openChanges = vi.fn();
    const { container } = render(<CatalogueView viewModel={viewModel({ openProposed, openChanges, rows: [
      { key: 'loyalty-points 0.1.0', name: 'loyalty-points', protocol: 'REST', owner: 'loyalty-team', kind: 'team', version: 'v0.1.0', imported: 'sans contrat',
        audit: 'pas encore audité', auditFailed: false, proposal: 'contrat proposé : en revue depuis le 2026-12-04', divergences: 'pas de trafic observé',
        operations: false, examples: 'aucun exemple relu et livré' }] })} />);
    const cell = container.querySelector('tbody td.imported.without-contract');
    expect(cell?.querySelector('span')?.textContent).toBe('sans contrat');
    const proposal = cell?.querySelector<HTMLButtonElement>('button.proposal');
    expect([proposal?.textContent, proposal?.title]).toEqual(['contrat proposé : en revue depuis le 2026-12-04', '[ui.catalogue.proposal.of]']);
    fireEvent.click(proposal!);
    expect(openProposed).toHaveBeenCalledWith('loyalty-points');
    expect(openChanges).not.toHaveBeenCalled();
    expect(container.querySelector('tbody td.operations button')).toBeNull();
  });
});
