import { ApiChip } from '../../../shared/ApiChip/ApiChip';
import type { TrafficCoverageViewModel } from '../useTrafficCoverageViewModel';

export type TrafficCountsProps = {
  label: TrafficCoverageViewModel['label'];
  counts: TrafficCoverageViewModel['counts'];
};

// The counts of the traffic every replica kept, summed: for each operation its calls, the calls each declared field
// appears in and the calls of each divergence; « no traffic observed » for an operation nobody called.
export const TrafficCounts = ({ label, counts }: TrafficCountsProps) => (
  <section id="traffic-counts" className="zone card" aria-labelledby="traffic-counts-title">
    <h3 id="traffic-counts-title">{label('ui.counts.title')}</h3>
    {counts.intro ? <p className="intro">{counts.intro}</p> : null}
    {counts.rows.length > 0 ? (
      <div className="scroll">
        <table id="count-list">
          <thead>
            <tr>
              <th scope="col">{label('ui.counts.column.api')}</th>
              <th scope="col">{label('ui.counts.column.operation')}</th>
              <th scope="col">{label('ui.counts.column.calls')}</th>
              <th scope="col">{label('ui.counts.column.fields')}</th>
              <th scope="col">{label('ui.counts.column.divergences')}</th>
              <th scope="col">{label('ui.counts.column.totals')}</th>
            </tr>
          </thead>
          <tbody>
            {counts.rows.map(row => (
              <tr key={row.key} className={`count ${row.observed ? 'observed' : 'unobserved'}`}>
                <td className="api-cell"><ApiChip name={row.api} /></td>
                <td><code className="operation">{row.operation}</code></td>
                <td className="calls">{row.calls}</td>
                <td className="fields">
                  {row.fields.length > 0 ? <ul>{row.fields.map(field => <li key={field.key}>{field.text}</li>)}</ul> : null}
                </td>
                <td className="divergences">
                  {row.divergences.length > 0 ? (
                    <ul>
                      {row.divergences.map(divergence => (
                        <li key={divergence.key} className={divergence.kind}>
                          <span className="impact">{divergence.impact}</span> {divergence.text}
                        </li>
                      ))}
                    </ul>
                  ) : null}
                </td>
                <td className="totals">{row.totals}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    ) : null}
    {counts.none ? <p className="muted">{counts.none}</p> : null}
  </section>
);
