import { ApiChip } from '../../../shared/ApiChip/ApiChip';
import type { DivergencesViewModel } from '../useDivergencesViewModel';

export type FieldDivergencesProps = {
  label: DivergencesViewModel['label'];
  divergences: DivergencesViewModel['divergences'];
};

// The field-level divergences, filtered breaking or not, each with its finding, impact, level, follow-up and review.
export const FieldDivergences = ({ label, divergences }: FieldDivergencesProps) => (
  <section id="field-divergences" className="zone card" aria-labelledby="field-divergences-title">
    <h3 id="field-divergences-title">{label('ui.divergences.fields')}</h3>
    <p className="intro">{divergences.intro}</p>
    <div id="divergence-filters" className="filters" role="group" aria-label={label('ui.divergences.filters')}>
      {divergences.filters.map(filter => (
        <button key={filter.choice} type="button" className="filter" aria-pressed={filter.pressed} onClick={filter.select}>
          {filter.text} <span className="count">{filter.count}</span>
        </button>
      ))}
    </div>
    {divergences.rows.length > 0 ? (
      <div className="scroll">
        <table id="divergence-list">
          <thead>
            <tr>
              <th scope="col">{label('ui.divergences.api')}</th>
              <th scope="col">{label('ui.divergences.operation')}</th>
              <th scope="col">{label('ui.divergences.finding')}</th>
              <th scope="col">{label('ui.divergences.impact')}</th>
              <th scope="col">{label('ui.divergences.level')}</th>
              <th scope="col">{label('ui.followUp.column')}</th>
              <th scope="col"><span className="hidden">{label('ui.divergences.review')}</span></th>
            </tr>
          </thead>
          <tbody>
            {divergences.rows.map(row => (
              <tr key={row.key} className={`divergence ${row.impact.kind}`}>
                <td className="api-cell"><ApiChip name={row.api} /></td>
                <td>
                  <code className="operation">{row.operation}</code>
                  {' '}{row.unread ? <span className="unread">{row.unread}</span> : null}
                </td>
                <td className="finding">{row.finding}</td>
                <td className={`impact ${row.impact.kind}`}>{row.impact.text}</td>
                <td className={`level ${row.level.kind}`}>{row.level.text}</td>
                <td className="follow-up">{row.followUp}</td>
                <td className="actions">
                  <button type="button" className="link" aria-label={row.review.ariaLabel} onClick={row.review.run}>{row.review.text}</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    ) : divergences.none ? (
      <p className="muted">{label('ui.divergences.none')}</p>
    ) : null}
    {divergences.unreached.map(source => <p key={source.key} className="muted unreached">{source.text}</p>)}
  </section>
);
