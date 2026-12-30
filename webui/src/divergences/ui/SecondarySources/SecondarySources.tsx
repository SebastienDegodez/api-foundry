import { ApiChip } from '../../../shared/ApiChip/ApiChip';
import type { TrafficCoverageViewModel } from '../useTrafficCoverageViewModel';

export type SecondarySourcesProps = {
  label: TrafficCoverageViewModel['label'];
  secondaries: TrafficCoverageViewModel['secondaries'];
};

// The secondary source of each contract, compared with its primary, never changed.
export const SecondarySources = ({ label, secondaries }: SecondarySourcesProps) => (
  <section id="secondary-sources" className="zone card" aria-labelledby="secondary-sources-title">
    <h3 id="secondary-sources-title">{label('ui.divergences.secondary')}</h3>
    <p className="intro">{label('ui.divergences.secondary.intro')}</p>
    {secondaries.rows.length > 0 ? (
      <div className="scroll">
        <table className="secondaries">
          <thead>
            <tr>
              <th scope="col">{label('ui.divergences.api')}</th>
              <th scope="col">{label('ui.flows.secondary')}</th>
              <th scope="col">{label('ui.divergences.secondary.differs')}</th>
            </tr>
          </thead>
          <tbody>
            {secondaries.rows.map(source => (
              <tr key={source.key} data-api={source.key}>
                <th scope="row" className="api-cell"><ApiChip name={source.api} /></th>
                <td>
                  <code className="source">{source.secondary}</code>
                  <span className="against">{source.against}</span>
                </td>
                <td className={`comparison ${source.comparison.kind}`}>{source.comparison.text}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    ) : null}
    {secondaries.none ? <p className="muted">{label('ui.divergences.secondary.none')}</p> : null}
  </section>
);
