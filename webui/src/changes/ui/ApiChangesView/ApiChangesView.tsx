// The « Changements » page of an API (FR-301, NFR-03): the way back to the catalogue, the name of the API, then each
// version a pull request proposes, the most recent first: « v2.4.1 → v3.0.0 », its pull request (or « fusionnée le »),
// « comparée le », and one table of its changes, grouped by operation, each with the verdict of diff.classifier v1. Read
// only; every expression is a row of the ViewModel: the view classifies and reclassifies nothing.
import type { ApiChangesViewModel } from '../useApiChangesViewModel/useApiChangesViewModel';

export type ApiChangesViewProps = { viewModel: ApiChangesViewModel };

export const ApiChangesView = ({ viewModel: vm }: ApiChangesViewProps) => {
  const { label } = vm;
  return (
    <section id="changes" aria-labelledby="changes-title">
      <nav className="crumbs" aria-label={label('ui.changes.title')}>
        <button type="button" className="link" onClick={vm.back}>{label('ui.changes.catalogue')}</button> › {label('ui.changes.title')} › {vm.name}
      </nav>
      <h2 id="changes-title">{vm.name}</h2>
      {vm.empty ? <p className="empty">{vm.empty}</p> : null}
      {vm.comparisons?.map(comparison => (
        <article key={comparison.key} className="comparison">
          <header>
            <h3>{comparison.versions}</h3>
            <p className={comparison.merged ? 'state merged' : 'state'}>
              <a href={comparison.address} target="_blank" rel="noreferrer">{comparison.stateText}</a>
            </p>
            <p className="compared">{comparison.compared}</p>
          </header>
          {comparison.note ? <p className="note">{comparison.note}</p> : null}
          {comparison.operations.length > 0 ? (
            <table>
              <thead>
                <tr>
                  <th scope="col">{label('ui.changes.operation')}</th>
                  <th scope="col">{label('ui.changes.change')}</th>
                  <th scope="col">{label('ui.changes.verdict')}</th>
                </tr>
              </thead>
              {comparison.operations.map(operation => (
                <tbody key={operation.key}>
                  {operation.rows.map((row, rank) => (
                    <tr key={row.key}>
                      {rank === 0 ? (
                        <th scope="rowgroup" rowSpan={operation.rows.length}>
                          {operation.operation}
                          {operation.path ? <code>{operation.path}</code> : null}
                        </th>
                      ) : null}
                      <td className="change">{row.text}</td>
                      <td><span className={`verdict ${row.verdict}`}>{row.label}</span></td>
                    </tr>
                  ))}
                </tbody>
              ))}
            </table>
          ) : null}
        </article>
      ))}
    </section>
  );
};
