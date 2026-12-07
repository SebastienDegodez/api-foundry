import { ApiChip } from '../../shared/ApiChip/ApiChip';
import type { SourceContractsViewModel } from './useSourceContractsViewModel';

export type SourceContractsViewProps = { viewModel: SourceContractsViewModel };

// The contracts zone of the Sources screen (PRD §19, Sources, zone 2): markup only.
export const SourceContractsView = ({ viewModel: vm }: SourceContractsViewProps) => {
  const { label } = vm;
  return (
    <section id="source-contracts" className="zone card" aria-labelledby="source-contracts-title">
      <h3 id="source-contracts-title">{label('ui.flows.contracts')}</h3>
      <p className="intro">{label('ui.flows.contracts.intro')}</p>
      {vm.unreached.map(source => (
        <p key={source.key} className="unreached" role="status">{source.text}</p>
      ))}
      {vm.rows.length > 0 ? (
        <div className="scroll">
          <table>
            <thead>
              <tr>
                <th scope="col">{label('ui.flows.api')}</th>
                <th scope="col">{label('ui.flows.primary')}</th>
                <th scope="col">{label('ui.flows.secondary')}</th>
                <th scope="col">{label('ui.flows.mapping')}</th>
              </tr>
            </thead>
            <tbody>
              {vm.rows.map(row => (
                <tr key={row.key} data-api={row.api}>
                  <th scope="row" className="api-cell"><ApiChip name={row.api} /></th>
                  <td className="primary-source"><span className="chip primary">{row.primary}</span></td>
                  <td className="secondary-source">
                    {row.secondary ? (
                      <>
                        <span className="chip">{row.secondary.text}</span>
                        {' '}<span className={`comparison ${row.secondary.comparison}`}>{row.secondary.comparisonText}</span>
                      </>
                    ) : (
                      <span className="muted">{label('ui.flows.none')}</span>
                    )}
                  </td>
                  <td className="mapping">
                    <ul>
                      {row.correspondences.map(correspondence => (
                        <li key={correspondence.key}><code>{correspondence.text}</code></li>
                      ))}
                    </ul>
                    {row.flows.length > 0 ? (
                      <ul className="bound">
                        {row.flows.map(flow => <li key={flow.key}>{flow.text}</li>)}
                        {row.unlisted ? <li className="unlisted">{row.unlisted}</li> : null}
                      </ul>
                    ) : null}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : null}
      {vm.noContract ? <p className="muted">{label('ui.flows.noContract')}</p> : null}
    </section>
  );
};
