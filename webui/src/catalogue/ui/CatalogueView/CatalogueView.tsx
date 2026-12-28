// The catalogue page of the portal (FR-101, FR-102, NFR-01, NFR-03): its title, the APIs and teams Foundry counted, the
// warning « ancienne » once the last verification is stale, the filters, then a card per API (ApiCard). Only what finds an API:
// its facts are on its page, what compares the APIs in « Qualité », what moves in « Changements ». Read only; every expression
// is a row of the ViewModel.
import type { ReactNode } from 'react';
import { ApiCard } from '../ApiCard/ApiCard';
import { CatalogueFilters } from '../CatalogueFilters/CatalogueFilters';
import type { CatalogueViewModel } from '../useCatalogueViewModel/useCatalogueViewModel';

// « notice »: what app/ asks of the person above the APIs, null for nothing.
export type CatalogueViewProps = { viewModel: CatalogueViewModel; notice?: ReactNode };

export const CatalogueView = ({ viewModel: vm, notice }: CatalogueViewProps) => {
  const { label } = vm;
  return (
    <section id="catalogue" className="catalogue" aria-labelledby="catalogue-title">
      <header className="zone-header">
        <h2 id="catalogue-title">{label('ui.catalogue.title')}</h2>
        {vm.counts ? <p className="counts">{vm.counts}</p> : null}
        {vm.staleness ? <p className="stale">{vm.staleness}</p> : null}
      </header>
      {notice}
      <CatalogueFilters viewModel={vm} />
      {vm.empty ? <p className="empty">{vm.empty}</p> : null}
      {vm.rows && vm.rows.length > 0 ? (
        <ul id="catalogue-apis" className="cards">
          {vm.rows.map(row => <li key={row.key}><ApiCard row={row} label={label} onOpen={vm.open} /></li>)}
        </ul>
      ) : null}
    </section>
  );
};
