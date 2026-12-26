import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CatalogueFilters, type CatalogueFiltersProps } from './CatalogueFilters';

const filters = (overrides: Partial<CatalogueFiltersProps['viewModel']> = {}): CatalogueFiltersProps['viewModel'] => ({
  label: key => `[${key}]`,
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

  it('offers the protocols Foundry offers and the states as pressed chips, and hands each chip chosen to the ViewModel', () => {
    const vm = filters();
    const { container } = render(<CatalogueFilters viewModel={vm} />);
    const chips = (group: string) => [...container.querySelectorAll<HTMLButtonElement>(`.${group}[role="group"] button.chip`)];
    expect(container.querySelector('.protocols')?.getAttribute('aria-label')).toBe('[ui.catalogue.protocol]');
    expect(container.querySelector('.states')?.getAttribute('aria-label')).toBe('[ui.catalogue.state]');
    expect(chips('protocols').map(chip => [chip.textContent, chip.getAttribute('aria-pressed')]))
      .toEqual([['REST', 'false'], ['Événements', 'true'], ['GraphQL', 'false']]);
    expect(chips('states').map(chip => [chip.textContent, chip.getAttribute('aria-pressed')]))
      .toEqual([['Sans contrat', 'false'], ['Contrat proposé', 'false'], ['Avec écarts', 'true']]);
    fireEvent.click(chips('protocols')[2]!);
    fireEvent.click(chips('states')[1]!);
    expect(vm.chooseProtocol).toHaveBeenCalledWith('GRAPHQL');
    expect(vm.chooseState).toHaveBeenCalledWith('proposed');
  });
});
