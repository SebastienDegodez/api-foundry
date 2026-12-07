import { Fragment } from 'react';
import { ApiChip } from '../../shared/ApiChip/ApiChip';
import type { ContractCoverageViewModel } from './useContractCoverageViewModel';

export type ContractCoverageViewProps = { viewModel: ContractCoverageViewModel };

// The coverage of the contracts, full (Contract vs traffic, zone 3): markup only, everything it shows comes ready
// from the ViewModel.
export const ContractCoverageView = ({ viewModel: vm }: ContractCoverageViewProps) => {
  const { label } = vm;
  return (
    <>
      {vm.rows.length > 0 ? (
        <table className="coverage-table">
          <thead>
            <tr>
              <th scope="col">{label('ui.overview.column.api')}</th>
              <th scope="col">{label('ui.overview.column.operation')}</th>
              <th scope="col">{label('ui.overview.column.finding')}</th>
              <th scope="col">{label('ui.overview.column.impact')}</th>
              <th scope="col">{label('ui.coverage.traffic.status')}</th>
              <th scope="col"><span className="hidden">{label('ui.coverage.traffic.propose')}</span></th>
            </tr>
          </thead>
          <tbody>
            {vm.rows.map(row => (
              <Fragment key={row.key}>
                <tr data-kind={row.kind}>
                  <td><ApiChip name={row.api} /></td>
                  <td>
                    <code className="operation">
                      {row.operationParts.map((part, index) => (
                        <Fragment key={index}>{index > 0 ? <><wbr />/</> : null}{part}</Fragment>
                      ))}
                    </code>
                  </td>
                  <td className="finding">{row.finding}</td>
                  <td className={`impact ${row.impact.quiet ? 'quiet' : 'non-breaking'}`}>{row.impact.text}</td>
                  <td className="status">{row.status}</td>
                  <td className="actions">
                    {row.propose ? (
                      <button type="button" className="link" aria-expanded={row.propose.expanded} aria-label={row.propose.ariaLabel} onClick={row.propose.run}>
                        {row.propose.text}
                      </button>
                    ) : null}
                  </td>
                </tr>
                {row.addition ? (
                  <tr className="addition">
                    <td colSpan={6}>
                      <pre id="addition-snippet" tabIndex={-1} ref={row.addition.node}><code>{row.addition.snippet}</code></pre>
                      <p className="hint">{row.addition.hint}</p>
                    </td>
                  </tr>
                ) : null}
              </Fragment>
            ))}
          </tbody>
        </table>
      ) : null}
      {vm.more ? <p className="omitted more">{vm.more}</p> : null}
      {vm.omitted.map(line => <p key={line.key} className="omitted">{line.text}</p>)}
      {vm.empty ? <p className="empty">{vm.empty}</p> : null}
    </>
  );
};
