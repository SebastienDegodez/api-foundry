import { ApiChip } from '../../../shared/ApiChip/ApiChip';
import type { DivergencesViewModel } from '../useDivergencesViewModel';

export type SecondarySourcesProps = {
  label: DivergencesViewModel['label'];
  secondaries: DivergencesViewModel['secondaries'];
};

// The secondary source of each contract, compared with its primary, never changed.
export const SecondarySources = ({ label, secondaries }: SecondarySourcesProps) => (
  <section id="secondary-sources" className="zone card" aria-labelledby="secondary-sources-title">
    <h3 id="secondary-sources-title">{label('ui.divergences.secondary')}</h3>
    <p className="intro">{label('ui.divergences.secondary.intro')}</p>
    <ul className="secondaries">
      {secondaries.rows.map(source => (
        <li key={source.key} data-api={source.key}>
          <ApiChip name={source.api} />
          {' '}<span className="chip">{source.secondary}</span>
          {' '}<span className="against">{source.against}</span>
          {' '}<span className={`comparison ${source.comparison.kind}`}>{source.comparison.text}</span>
        </li>
      ))}
      {secondaries.none ? <li className="muted">{label('ui.divergences.secondary.none')}</li> : null}
    </ul>
  </section>
);
