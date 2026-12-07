import type { OperationCoverage as OperationCoverageModel, OverviewViewModel } from '../useOverviewViewModel';

export type OperationCoverageProps = {
  coverage: OperationCoverageModel | null;
  noCoverage: string;
  label: OverviewViewModel['label'];
};

// Zone 7, by operation: the techniques each operation is covered by, and whether it has an error case.
export const OperationCoverage = ({ coverage, noCoverage, label }: OperationCoverageProps) => (
  <section className="zone operations" aria-labelledby="operations-coverage-title">
    <header>
      <h3 id="operations-coverage-title">{label('ui.coverage.byOperation')}</h3>
      {coverage && <p id="coverage-summary" className="summary">{coverage.summary}</p>}
    </header>
    {coverage ? (
      <table>
        <thead>
          <tr>
            <th scope="col">{label('ui.coverage.operation')}</th>
            <th scope="col">{label('ui.coverage.techniques')}</th>
            <th scope="col">{label('ui.coverage.errorCase')}</th>
          </tr>
        </thead>
        <tbody>
          {coverage.rows.map(operation => (
            <tr key={operation.operation}>
              <td className="operation">{operation.operation}</td>
              <td>
                {operation.techniques.length > 0 ? (
                  operation.techniques.map(technique => (
                    <span key={technique} className="technique">{technique}</span>
                  ))
                ) : (
                  <span className="none">{label('ui.coverage.noExample')}</span>
                )}
              </td>
              <td>
                {operation.errorCase ? (
                  <span className="covered"><span aria-hidden="true">✓</span> {label('ui.coverage.withErrorCase')}</span>
                ) : (
                  <span className="flag">{label('ui.coverage.noErrorCase')}</span>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    ) : (
      <p className="hint">{noCoverage}</p>
    )}
  </section>
);
