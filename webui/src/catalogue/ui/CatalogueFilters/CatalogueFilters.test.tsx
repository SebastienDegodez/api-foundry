import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CatalogueFilters, type CatalogueFiltersProps } from './CatalogueFilters';

const filters = (overrides: Partial<CatalogueFiltersProps['viewModel']> = {}): CatalogueFiltersProps['viewModel'] => ({
  label: (key, ...parameters) => `[${[key, ...parameters].join(' ')}]`,
  scopes: [
    { value: 'all', label: 'Toutes', chosen: true },
    { value: 'mine', label: 'Mes API', chosen: false },
    { value: 'common', label: 'Sans propriétaire', chosen: false }],
  chooseScope: vi.fn(),
  protocols: [{ value: 'REST', label: 'REST', chosen: false }, { value: 'EVENT', label: 'Événements', chosen: true }, { value: 'GRAPHQL', label: 'GraphQL', chosen: false }],
  chooseProtocol: vi.fn(),
  states: [{ value: 'without-contract', label: 'Sans contrat', chosen: false }, { value: 'proposed', label: 'Contrat proposé', chosen: false },
    { value: 'divergences', label: 'Avec écarts', chosen: true }],
  chooseState: vi.fn(),
  refined: 0,
  sort: 'verified',
  sorts: [{ value: 'verified', label: 'dernière vérification' }, { value: 'name', label: 'nom' }],
  chooseSort: vi.fn(),
  ...overrides
});

afterEach(cleanup);

describe('CatalogueFilters', () => {
  it('offers « Toutes », « Mes API » and « Communes » as one group of radio chips, and hands the scope chosen to the ViewModel', () => {
    const vm = filters();
    const { container } = render(<CatalogueFilters viewModel={vm} />);
    expect(container.querySelector('.filters[role="group"]')?.getAttribute('aria-label')).toBe('[ui.catalogue.filters]');
    expect(container.querySelector('fieldset.scope legend')?.textContent).toBe('[ui.catalogue.scope]');
    const radios = [...container.querySelectorAll<HTMLInputElement>('fieldset.scope input[type="radio"]')];
    expect(radios[0]?.name).not.toBe('');
    expect(radios.map(radio => [radio.name, radio.value, radio.checked, radio.parentElement?.textContent, radio.parentElement?.className])).toEqual([
      [radios[0]?.name, 'all', true, 'Toutes', 'chip chosen'], [radios[0]?.name, 'mine', false, 'Mes API', 'chip'],
      [radios[0]?.name, 'common', false, 'Sans propriétaire', 'chip']]);
    fireEvent.click(radios[2]!);
    expect(vm.chooseScope).toHaveBeenCalledWith('common');
  });

  it('names the scope group of each catalogue on the page apart', () => {
    const { container } = render(<><CatalogueFilters viewModel={filters()} /><CatalogueFilters viewModel={filters()} /></>);
    const groups = new Set([...container.querySelectorAll<HTMLInputElement>('fieldset.scope input[type="radio"]')].map(radio => radio.name));
    expect(groups.size).toBe(2);
  });

  it('keeps the protocols, the states and the order put away until « Filtrer et trier » is opened, and puts them away again', () => {
    render(<CatalogueFilters viewModel={filters()} />);
    const refine = screen.getByRole('button', { name: '[ui.catalogue.refine]' });
    expect(refine.getAttribute('aria-expanded')).toBe('false');
    expect(screen.queryByRole('group', { name: '[ui.catalogue.protocol]' })).toBeNull();
    expect(screen.queryByRole('combobox')).toBeNull();
    fireEvent.click(refine);
    expect(refine.getAttribute('aria-expanded')).toBe('true');
    expect(screen.getByRole('group', { name: '[ui.catalogue.protocol]' })).toBeTruthy();
    fireEvent.click(refine);
    expect(screen.queryByRole('group', { name: '[ui.catalogue.protocol]' })).toBeNull();
  });

  it('counts the protocols and states chosen on its button, so that a filter put away is still seen', () => {
    render(<CatalogueFilters viewModel={filters({ refined: 2 })} />);
    expect(screen.getByRole('button', { name: '[ui.catalogue.refine.counted 2]' })).toBeTruthy();
  });

  it('offers the protocols, the states and the order, and hands each choice to the ViewModel', () => {
    const vm = filters();
    render(<CatalogueFilters viewModel={vm} />);
    fireEvent.click(screen.getByRole('button', { name: '[ui.catalogue.refine]' }));
    const chips = (group: string) => within(screen.getByRole('group', { name: group })).getAllByRole('button');
    expect(chips('[ui.catalogue.protocol]').map(chip => [chip.textContent, chip.getAttribute('aria-pressed')]))
      .toEqual([['REST', 'false'], ['Événements', 'true'], ['GraphQL', 'false']]);
    expect(chips('[ui.catalogue.state]').map(chip => [chip.textContent, chip.getAttribute('aria-pressed')]))
      .toEqual([['Sans contrat', 'false'], ['Contrat proposé', 'false'], ['Avec écarts', 'true']]);
    fireEvent.click(chips('[ui.catalogue.protocol]')[2]!);
    fireEvent.click(chips('[ui.catalogue.state]')[1]!);
    const sort = screen.getByRole<HTMLSelectElement>('combobox', { name: '[ui.catalogue.sort]' });
    expect([...sort.options].map(option => option.textContent)).toEqual(['dernière vérification', 'nom']);
    fireEvent.change(sort, { target: { value: 'name' } });
    expect(vm.chooseProtocol).toHaveBeenCalledWith('GRAPHQL');
    expect(vm.chooseState).toHaveBeenCalledWith('proposed');
    expect(vm.chooseSort).toHaveBeenCalledWith('name');
  });
});
