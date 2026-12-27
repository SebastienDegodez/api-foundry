// The catalogue page of the portal (FR-101, FR-102, NFR-01, NFR-03), as the mock-up draws it
// (docs/portal/maquettes/portal-catalogue.png): its header with the date of the last verification (« ancienne » once
// stale) and the link to the index of the catalogue for an agent (EP-002-S02), the APIs and teams Foundry counted and the
// order of the APIs, « Trier : dernière vérification » by name (EP-001-S19) or by points, the filters as chips (« Toutes », « Mes API », « Sans propriétaire », the protocols, the states), then a card per REST,
// Events and GraphQL API (ApiCard); beside them, the « Changements récents » panel (FR-301, NFR-03) and under it the
// « Fiabilité du catalogue » panel (EP-001-S20). Read only; every
// expression is a row of the ViewModel.
import type { ReactNode } from 'react';
import type { CatalogueOrder } from '../../application/catalogue';
import { ApiCard } from '../ApiCard/ApiCard';
import { CatalogueFilters } from '../CatalogueFilters/CatalogueFilters';
import { RecentChangesPanel } from '../RecentChangesPanel/RecentChangesPanel';
import { ReliabilityPanel } from '../ReliabilityPanel/ReliabilityPanel';
import type { CatalogueViewModel } from '../useCatalogueViewModel/useCatalogueViewModel';

// « aside »: what app/ puts above the panels beside the APIs, null for nothing.
export type CatalogueViewProps = { viewModel: CatalogueViewModel; aside?: ReactNode };

export const CatalogueView = ({ viewModel: vm, aside }: CatalogueViewProps) => {
  const { label } = vm;
  return (
    <section id="catalogue" className="catalogue" aria-labelledby="catalogue-title">
      <header className="zone-header">
        <div className="heading">
          <h2 id="catalogue-title">{label('ui.catalogue.title')}</h2>
          <label className="sort">
            {label('ui.catalogue.sort')}
            <select id="catalogue-sort" value={vm.sort} onChange={event => vm.chooseSort(event.currentTarget.value as CatalogueOrder)}>
              {vm.sorts.map(sort => <option key={sort.value} value={sort.value}>{sort.label}</option>)}
            </select>
          </label>
        </div>
        {vm.counts ? <p className="counts">{vm.counts}</p> : null}
        <p>{label('ui.catalogue.intro')}</p>
        {vm.verification ? (
          <p className={vm.stale ? 'verified stale' : 'verified'}>
            <time dateTime={vm.verifiedAt ?? undefined} title={vm.verifiedOn ?? undefined}>{vm.verification}</time>
          </p>
        ) : null}
        <p className="agents"><a id="catalogue-agents-index" className="agents-index" href={vm.indexUrl}>{label('ui.catalogue.agentsIndex')}</a></p>
      </header>
      <div className="columns">
        <div className="apis">
          <CatalogueFilters viewModel={vm} />
          {vm.empty ? <p className="empty">{vm.empty}</p> : null}
          {vm.rows && vm.rows.length > 0 ? (
            <ul id="catalogue-apis" className="cards">
              {vm.rows.map(row => (
                <li key={row.key}>
                  <ApiCard row={row} label={label} onChanges={vm.openChanges} onOperations={vm.openOperations} onProposed={vm.openProposed} />
                </li>
              ))}
            </ul>
          ) : null}
        </div>
        <div className="side">
          {aside}
          <RecentChangesPanel title={label('ui.catalogue.recent.title')} lines={vm.recentChanges} divergences={vm.recentDivergences} empty={vm.recentEmpty} onOpen={vm.openChanges} />
          <ReliabilityPanel title={label('ui.catalogue.reliability.title')} lines={vm.reliability} />
        </div>
      </div>
    </section>
  );
};
