// The filters of the catalogue as the chips of the mock-up (FR-101): « Toutes », « Mes API », « Sans propriétaire », one radio group;
// then the protocols Foundry offers and the states (« Sans contrat », « Contrat proposé », « Avec écarts »), each a chip
// pressed while chosen. They add up; Foundry filters.
import { useId } from 'react';
import type { CatalogueViewModel } from '../useCatalogueViewModel/useCatalogueViewModel';

export type CatalogueFiltersProps = {
  viewModel: Pick<CatalogueViewModel, 'label' | 'scopes' | 'chooseScope' | 'protocols' | 'chooseProtocol' | 'states' | 'chooseState'>;
};

export const CatalogueFilters = ({ viewModel: vm }: CatalogueFiltersProps) => {
  // The scope radios of this catalogue form one group of their own, whatever else the page holds.
  const scopeGroup = useId();
  return (
    <div id="catalogue-filters" className="filters" role="group" aria-label={vm.label('ui.catalogue.filters')}>
      <fieldset className="scope">
        <legend>{vm.label('ui.catalogue.scope')}</legend>
        {vm.scopes.map(scope => (
          <label key={scope.value} className={scope.chosen ? 'chip chosen' : 'chip'}>
            <input type="radio" name={scopeGroup} value={scope.value} checked={scope.chosen} onChange={() => vm.chooseScope(scope.value)} />
            {scope.label}
          </label>
        ))}
      </fieldset>
      <div className="protocols" role="group" aria-label={vm.label('ui.catalogue.protocol')}>
        {vm.protocols.map(protocol => (
          <button key={protocol.value} type="button" className="chip" aria-pressed={protocol.chosen} onClick={() => vm.chooseProtocol(protocol.value)}>
            {protocol.label}
          </button>
        ))}
      </div>
      <div className="states" role="group" aria-label={vm.label('ui.catalogue.state')}>
        {vm.states.map(state => (
          <button key={state.value} type="button" className="chip" aria-pressed={state.chosen} onClick={() => vm.chooseState(state.value)}>
            {state.label}
          </button>
        ))}
      </div>
    </div>
  );
};
