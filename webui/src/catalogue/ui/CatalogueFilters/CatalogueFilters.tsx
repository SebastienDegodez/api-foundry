// The filters of the catalogue (FR-101): « Toutes », « Mes API », « Sans propriétaire » as chips, one radio group; then, behind
// « Filtrer et trier », the protocols Foundry offers, the states (« Sans contrat », « Contrat proposé », « Avec écarts »), each
// a chip pressed while chosen, and the order of the APIs. They add up; Foundry filters. Put away, the button counts the
// protocols and states chosen.
import { useId, useState } from 'react';
import { FilterChips } from './FilterChips/FilterChips';
import type { CatalogueSort } from '../../../shared/kernel/foundry';
import type { CatalogueViewModel } from '../useCatalogueViewModel/useCatalogueViewModel';

export type CatalogueFiltersProps = {
  viewModel: Pick<CatalogueViewModel, 'label' | 'scopes' | 'chooseScope' | 'protocols' | 'chooseProtocol' | 'states' | 'chooseState' | 'refined' | 'sort' | 'sorts' | 'chooseSort'>;
};

export const CatalogueFilters = ({ viewModel: vm }: CatalogueFiltersProps) => {
  // The scope radios of this catalogue form one group of their own, whatever else the page holds.
  const scopeGroup = useId();
  const panel = useId();
  const [open, setOpen] = useState(false);
  return (
    <div id="catalogue-filters" className="filters" role="group" aria-label={vm.label('ui.catalogue.filters')}>
      <div className="row">
        <fieldset className="scope">
          <legend>{vm.label('ui.catalogue.scope')}</legend>
          {vm.scopes.map(scope => (
            <label key={scope.value} className={scope.chosen ? 'chip chosen' : 'chip'}>
              <input type="radio" name={scopeGroup} value={scope.value} checked={scope.chosen} onChange={() => vm.chooseScope(scope.value)} />
              {scope.label}
            </label>
          ))}
        </fieldset>
        <button id="catalogue-refine" type="button" className="secondary small refine" aria-expanded={open} aria-controls={panel} onClick={() => setOpen(!open)}>
          {vm.refined > 0 ? vm.label('ui.catalogue.refine.counted', vm.refined) : vm.label('ui.catalogue.refine')}
        </button>
      </div>
      <div id={panel} className="refinements" hidden={!open}>
        <FilterChips name={vm.label('ui.catalogue.protocol')} chips={vm.protocols} onChoose={vm.chooseProtocol} />
        <FilterChips name={vm.label('ui.catalogue.state')} chips={vm.states} onChoose={vm.chooseState} />
        <label className="chips">
          <span className="name">{vm.label('ui.catalogue.sort')}</span>
          <select value={vm.sort} onChange={event => vm.chooseSort(event.currentTarget.value as CatalogueSort)}>
            {vm.sorts.map(sort => <option key={sort.value} value={sort.value}>{sort.label}</option>)}
          </select>
        </label>
      </div>
    </div>
  );
};
