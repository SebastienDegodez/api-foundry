import { ApiChip } from '../../../../shared/ApiChip/ApiChip';
import type { ContractTraffic as ContractTrafficModel } from '../../useOverviewViewModel';

export type ContractTrafficProps = {
  traffic: ContractTrafficModel;
  label: (key: string, ...parameters: unknown[]) => string;
};

// The coverage of the contracts as the Overview shows it (compact): the findings of the contracts some call
// counted for, what was not listed, or the empty sentence.
export const ContractTraffic = ({ traffic, label }: ContractTrafficProps) => (
  <>
    {traffic.rows.length > 0 && (
      <table className="coverage-table">
        <thead>
          <tr>
            <th scope="col">{label('ui.overview.column.api')}</th>
            <th scope="col">{label('ui.overview.column.operation')}</th>
            <th scope="col">{label('ui.overview.column.finding')}</th>
            <th scope="col">{label('ui.overview.column.impact')}</th>
            <th scope="col"><span className="hidden">{traffic.reviewHeading}</span></th>
          </tr>
        </thead>
        <tbody>
          {traffic.rows.map(row => (
            <tr key={row.key} data-kind={row.kind}>
              <td><ApiChip name={row.api} /></td>
              <td>
                <code className="operation">
                  {row.operationParts.map((part, index) => (
                    <span key={index}>{index > 0 && <><wbr />/</>}{part}</span>
                  ))}
                </code>
              </td>
              <td className="finding">{row.finding}</td>
              <td className={`impact ${row.quiet ? 'quiet' : 'non-breaking'}`}>{row.impact}</td>
              <td className="actions">
                {row.review && (
                  <button type="button" className="link" aria-label={row.review.ariaLabel} onClick={row.review.run}>{row.review.text}</button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    )}
    {traffic.more && <p className="omitted more">{traffic.more}</p>}
    {traffic.omitted.map(line => (
      <p key={line.key} className="omitted">{line.text}</p>
    ))}
    {traffic.empty && <p className="empty">{traffic.empty}</p>}
  </>
);
