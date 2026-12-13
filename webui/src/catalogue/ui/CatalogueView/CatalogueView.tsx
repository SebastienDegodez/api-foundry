// The catalogue page of the portal (FR-101, FR-102, NFR-01, NFR-03): its header with the date of the last verification
// (« ancienne » once stale), the filters (« Toutes », « Mes API », « Communes », and the protocol), then each REST, Events
// and GraphQL API with the label of its protocol (EP-001-S16), its team (or « API commune », or « propriétaire inconnu »),
// its version, when Microcks imported it and, for a REST API only, the dated summary of its last audit, never a link to its
// detail (EP-001-S03), its dated contract / traffic divergences, never a verdict (EP-001-S10), and « Opérations », the page
// of its operations (FR-103); its name opens its « Changements » page; beside them, the « Changements récents » panel (FR-301, NFR-03). The state filter (« Sans contrat »,
// « Contrat proposé », « Avec écarts ») and, for an API seen only in the traffic, « sans contrat » and the dated review of
// its proposed contract, which opens it, in place of its operations (EP-001-S15, FR-107). Read only; every expression is
// a row of the ViewModel.
import { useId } from 'react';
import { RecentChangesPanel } from '../RecentChangesPanel/RecentChangesPanel';
import type { CatalogueViewModel } from '../useCatalogueViewModel/useCatalogueViewModel';

export type CatalogueViewProps = { viewModel: CatalogueViewModel };

export const CatalogueView = ({ viewModel: vm }: CatalogueViewProps) => {
  const { label } = vm;
  // The scope radios of this catalogue form one group of their own, whatever else the page holds.
  const scopeGroup = useId();
  return (
    <section id="catalogue" className="catalogue" aria-labelledby="catalogue-title">
      <header className="zone-header">
        <h2 id="catalogue-title">{label('ui.catalogue.title')}</h2>
        <p>{label('ui.catalogue.intro')}</p>
        {vm.verification ? (
          <p className={vm.stale ? 'verified stale' : 'verified'}>
            <time dateTime={vm.verifiedAt ?? undefined} title={vm.verifiedOn ?? undefined}>{vm.verification}</time>
          </p>
        ) : null}
      </header>
      <div className="columns">
        <div className="apis">
          <div className="filters" role="group" aria-label={label('ui.catalogue.filters')}>
            <fieldset className="scope">
              <legend>{label('ui.catalogue.scope')}</legend>
              {vm.scopes.map(scope => (
                <label key={scope.value}>
                  <input type="radio" name={scopeGroup} value={scope.value} checked={scope.chosen} onChange={() => vm.chooseScope(scope.value)} />
                  {scope.label}
                </label>
              ))}
            </fieldset>
            <label className="protocol">
              {label('ui.catalogue.protocol')}
              <select className="foundry-select" value={vm.protocol} onChange={event => vm.chooseProtocol(event.target.value)}>
                <option value="">{label('ui.catalogue.protocol.any')}</option>
                {vm.protocols.map(protocol => (
                  <option key={protocol.value} value={protocol.value}>{protocol.label}</option>
                ))}
              </select>
            </label>
            <label className="state">
              {label('ui.catalogue.state')}
              <select className="foundry-select" value={vm.state} onChange={event => vm.chooseState(event.target.value as CatalogueViewModel['state'])}>
                <option value="">{label('ui.catalogue.state.any')}</option>
                {vm.states.map(state => (
                  <option key={state.value} value={state.value}>{state.label}</option>
                ))}
              </select>
            </label>
          </div>
          {vm.empty ? <p className="empty">{vm.empty}</p> : null}
          {vm.rows && vm.rows.length > 0 ? (
            <table className="card">
              <thead>
                <tr>
                  <th scope="col">{label('ui.catalogue.api')}</th>
                  <th scope="col">{label('ui.catalogue.protocol')}</th>
                  <th scope="col">{label('ui.catalogue.owner')}</th>
                  <th scope="col">{label('ui.catalogue.version')}</th>
                  <th scope="col">{label('ui.catalogue.importedAt')}</th>
                  <th scope="col">{label('ui.catalogue.lastAudit')}</th>
                  <th scope="col">{label('ui.catalogue.divergences')}</th>
                  <th scope="col">{label('ui.catalogue.examples')}</th>
                  <th scope="col">{label('ui.catalogue.operations')}</th>
                </tr>
              </thead>
              <tbody>
                {vm.rows.map(row => (
                  <tr key={row.key}>
                    <th scope="row">
                      <button type="button" className="link" title={label('ui.catalogue.changes.of', row.name)} onClick={() => vm.openChanges(row.name)}>
                        {row.name}
                      </button>
                    </th>
                    <td className="protocol"><span className="tag">{row.protocol}</span></td>
                    <td className={`owner ${row.kind}`}>{row.owner}</td>
                    <td className="version">{row.version}</td>
                    {row.proposal ? (
                      <td className="imported without-contract">
                        <span>{row.imported}</span>
                        <button type="button" className="link proposal" title={label('ui.catalogue.proposal.of', row.name)} onClick={() => vm.openProposed(row.name)}>
                          {row.proposal}
                        </button>
                      </td>
                    ) : (
                      <td className="imported">{row.imported}</td>
                    )}
                    <td className={row.auditFailed ? 'audit failed' : 'audit'}>{row.audit}</td>
                    <td className="divergences">{row.divergences}</td>
                    <td className="examples">{row.examples}</td>
                    <td className="operations">
                      {row.operations ? (
                        <button type="button" className="secondary small" title={label('ui.catalogue.operations.of', row.name)}
                          onClick={() => vm.openOperations(row.name)}>
                          {label('ui.catalogue.operations.open')}
                        </button>
                      ) : null}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          ) : null}
        </div>
        <RecentChangesPanel title={label('ui.catalogue.recent.title')} lines={vm.recentChanges} empty={vm.recentEmpty} onOpen={vm.openChanges} />
      </div>
    </section>
  );
};
