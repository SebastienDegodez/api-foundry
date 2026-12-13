// The page of an API and of its operations (FR-103, FR-105, NFR-03): the way back to the catalogue (« Catalogue › api ›
// group »), the card of the API with the date of the last pass (« ancienne » once stale) and the address of its mock with
// « Copier », and its operations observed in the traffic counted; beside it, its operations by group; then the operation
// chosen, its traffic counted, dated, and one table of the fields of its request: « Champ », « Type », « Règle », and
// « Vu dans le trafic » once the operation was observed (EP-001-S11), never an alert. An operation the version in force
// no longer holds is said here, with the way back to the page of the API. Under the fields, its examples reviewed and
// delivered, each « relu et livré », then apart those the team's rule accepted, « accepté par la règle automatique, non
// relu » (EP-001-S07); never « vérifié ». Read only; every expression is a row of the ViewModel.
import type { ExampleLine } from '../../application/operations';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';

export type OperationPageViewProps = { viewModel: OperationPageViewModel };

// The items of a list of examples, each with its kind, technique, provenance, standing and reviewer.
function exampleItems(lines: ExampleLine[]) {
  return lines.map(line => (
    <li key={line.key}>
      <code className="name">{line.name}</code>
      <span className="kind">{line.kind}</span>
      <span className="technique">{line.technique}</span>
      <span className="provenance">{line.provenance}</span>
      <span className="standing">{line.standing}</span>
      <span className="by">{line.by}</span>
    </li>
  ));
}

export const OperationPageView = ({ viewModel: vm }: OperationPageViewProps) => {
  const { label } = vm;
  return (
    <section id="operations" aria-labelledby="operations-title">
      <nav className="crumbs" aria-label={label('ui.operations.title')}>
        <button type="button" className="link" onClick={vm.back}>{label('ui.operations.catalogue')}</button>
        {' › '}
        {vm.chosen === null ? vm.name : <button type="button" className="link" onClick={vm.backToApi}>{vm.name}</button>}
        {vm.operation?.group ? ` › ${vm.operation.group}` : null}
      </nav>
      <div className="columns">
        <nav className="sidebar" aria-label={label('ui.operations.of', vm.name)}>
          {vm.groups.map(group => (
            <section key={group.name}>
              <h3>{group.name}</h3>
              <ul>
                {group.operations.map(operation => (
                  <li key={operation.key}>
                    <button type="button" className="link" aria-current={operation.operation === vm.chosen ? 'page' : undefined}
                      onClick={() => vm.choose(operation.operation)}>
                      {operation.operation}
                    </button>
                  </li>
                ))}
              </ul>
            </section>
          ))}
        </nav>
        <div className="page">
          <header className="card">
            <h2 id="operations-title">{vm.name}</h2>
            {vm.card ? <p className="line">{vm.card}</p> : null}
            {vm.verified ? <p className={vm.stale ? 'verified stale' : 'verified'}>{vm.verified}</p> : null}
            {vm.traffic ? <p className={vm.trafficStale ? 'traffic stale' : 'traffic'}>{vm.traffic}</p> : null}
            {vm.card && vm.mockUrl ? (
              <p className="mock">
                <span>{label('ui.operations.mock')}</span>
                <code>{vm.mockUrl}</code>
                <button type="button" className="secondary small" onClick={vm.copy}>{label('ui.operations.copy')}</button>
                {vm.copied ? <span className="copied" role="status">{label('ui.operations.copied')}</span> : null}
              </p>
            ) : null}
            {vm.card && !vm.mockUrl ? <p className="mock none">{label('ui.operations.noMock')}</p> : null}
          </header>
          {vm.notFound ? (
            <p className="not-found" role="alert">
              {vm.notFound}{' · '}
              <button type="button" className="link" onClick={vm.backToApi}>{label('ui.operations.backToApi', vm.name)}</button>
            </p>
          ) : null}
          {vm.card && vm.groups.length === 0 ? <p className="empty">{label('ui.operations.none')}</p> : null}
          {vm.card && vm.groups.length > 0 && vm.chosen === null ? <p className="empty">{label('ui.operations.choose')}</p> : null}
          {vm.operation ? (
            <article className="operation">
              <h3>{vm.operation.name}</h3>
              {vm.operation.name === vm.operation.key ? null : <code className="key">{vm.operation.key}</code>}
              {vm.operation.traffic ? <p className={vm.operation.trafficStale ? 'traffic stale' : 'traffic'}>{vm.operation.traffic}</p> : null}
              {vm.operation.rows.length === 0 ? <p className="empty">{label('ui.operations.noField')}</p> : (
                <table>
                  <thead>
                    <tr>
                      <th scope="col">{label('ui.operations.field')}</th>
                      <th scope="col">{label('ui.operations.type')}</th>
                      <th scope="col">{label('ui.operations.rule')}</th>
                      {vm.operation.seenColumn ? <th scope="col">{label('ui.operations.traffic.column')}</th> : null}
                    </tr>
                  </thead>
                  <tbody>
                    {vm.operation.rows.map(row => (
                      <tr key={row.key}>
                        <th scope="row">
                          <code>{row.name}</code>
                          {row.place ? <span className="place">{row.place}</span> : null}
                        </th>
                        <td className="type">{row.type}</td>
                        <td className="rule">{row.rule}</td>
                        {row.seen === null ? null : <td className="seen">{row.seen}</td>}
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
              <section className="examples" aria-labelledby="examples-title">
                <h4 id="examples-title">{label('ui.operations.examples')}</h4>
                {vm.operation.examples.reviewed.length === 0 ? <p className="no-example">{label('ui.operations.examples.none')}</p> : (
                  <ul className="reviewed">
                    {exampleItems(vm.operation.examples.reviewed)}
                  </ul>
                )}
                {vm.operation.examples.automatic.length === 0 ? null : (
                  <>
                    <h5>{label('ui.operations.examples.automaticTitle')}</h5>
                    <ul className="automatic">
                      {exampleItems(vm.operation.examples.automatic)}
                    </ul>
                  </>
                )}
              </section>
            </article>
          ) : null}
        </div>
      </div>
    </section>
  );
};
