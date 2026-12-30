import type { ReactNode } from 'react';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { VerbChip } from '../VerbChip/VerbChip';

// « Qualité »: the points of the contract, which app/ builds, then the dated summary of the last audit, its detail left to
// the owner team, and the contract / traffic divergences of the API, dated, then those of each operation. The audit and the
// divergences give no point: each answers its own question. A dash for those Foundry never reads of the API, as « Qualité » of
// the catalogue shows.
export const ApiQualityTab = ({ vm, scorePanel = null }: { vm: OperationPageViewModel; scorePanel?: ReactNode }) => {
  const { label } = vm;
  if (!vm.quality) {
    return null;
  }
  return (
    <div className="quality">
      {scorePanel}
      <section className="card audit" aria-labelledby="quality-audit">
        <h3 id="quality-audit">{label('ui.api.quality.audit')}</h3>
        <p className="fact">{vm.quality.audit ?? '–'}</p>
        {vm.quality.audit === null ? null : <p className="private">{label('ui.api.quality.auditPrivate')}</p>}
      </section>
      <section className="card divergences" aria-labelledby="quality-divergences">
        <h3 id="quality-divergences">{label('ui.api.quality.divergences')}</h3>
        <p className="fact">{vm.quality.divergences ?? '–'}</p>
        {vm.quality.observed && vm.quality.operations.length === 0 ? <p className="empty">{label('ui.api.quality.noOperation')}</p> : null}
        {vm.quality.operations.length === 0 ? null : (
          <table>
            <thead>
              <tr>
                <th scope="col">{label('ui.api.quality.operation')}</th>
                <th scope="col">{label('ui.api.quality.breaking')}</th>
                <th scope="col">{label('ui.api.quality.nonBreaking')}</th>
                <th scope="col">{label('ui.api.quality.accepted')}</th>
              </tr>
            </thead>
            <tbody>
              {vm.quality.operations.map(row => (
                <tr key={row.key}>
                  <th scope="row" title={row.operation}><VerbChip verb={row.verb} />{row.verb ? ' ' : null}<code>{row.path}</code></th>
                  <td>{row.breaking}</td>
                  <td>{row.nonBreaking}</td>
                  <td>{row.accepted}</td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>
    </div>
  );
};
