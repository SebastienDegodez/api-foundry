import type { SentEvolutionsZone } from '../useContractEvolutions/useContractEvolutions';
import type { OverviewViewModel } from '../useOverviewViewModel';

export type SentEvolutionsProps = { zone: SentEvolutionsZone; label: OverviewViewModel['label'] };

// What became of the changes of contracts the agents of the team proposed to other teams (FR-204): in review, accepted with its pull
// request, or rejected.
export const SentEvolutions = ({ zone, label }: SentEvolutionsProps) => (
  <section className="zone panel" aria-labelledby="sent-evolutions-title">
    <h3 id="sent-evolutions-title">{zone.title}</h3>
    <p className="intro">{zone.intro}</p>
    {zone.rows.length > 0 && (
      <ul className="rows">
        {zone.rows.map(row => (
          <li key={row.key}>
            <p className="mono">{row.api}</p>
            <p className="intro">{row.by}{' · '}{row.proposed}</p>
            <p className="reason">{row.reason}</p>
            <p className="state">{row.state}</p>
            {row.pullRequest === null ? null : <p><a href={row.pullRequest}>{label('ui.overview.contractEvolutions.pullRequest')}</a></p>}
          </li>
        ))}
      </ul>
    )}
    {zone.unavailable === null ? null : <p className="intro">{zone.unavailable}</p>}
  </section>
);
