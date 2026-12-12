import type { DeliveredExamplesZone, OverviewViewModel } from '../useOverviewViewModel';

export type DeliveredExamplesProps = {
  journal: DeliveredExamplesZone;
  label: OverviewViewModel['label'];
};

// The delivered examples journal of the team space (FR-104): each example a pull request delivers, with its pull request,
// its state, what Microcks holds of it and, once merged, « delivered »; then the day Microcks was last read and, beyond
// the staleness threshold, « stale » (NFR-03).
export const DeliveredExamples = ({ journal, label }: DeliveredExamplesProps) => (
  <section className="zone panel" aria-labelledby="delivered-examples-title">
    <h3 id="delivered-examples-title">{label('ui.overview.deliveredExamples')}</h3>
    {journal.rows.length > 0 && (
      <ul id="delivered-examples" className="rows">
        {journal.rows.map(row => (
          <li key={row.key}>
            <span>
              {row.entry}{' · '}
              {row.pullRequest.href
                ? <a className="mono" href={row.pullRequest.href} target="_blank" rel="noopener">{row.pullRequest.text}</a>
                : <span className="mono">{row.pullRequest.text}</span>}
              {' · '}<span className="state">{row.state}</span>
              {row.microcks === null ? null : <>{' · '}<span className="microcks">{row.microcks}</span></>}
            </span>
            {row.delivered === null ? null : <> <span className="delivered">{row.delivered}</span></>}
          </li>
        ))}
      </ul>
    )}
    {journal.empty === null ? null : <p className="empty">{journal.empty}</p>}
    {journal.reading === null ? null : (
      <p className="reading">
        {journal.reading}
        {journal.stale === null ? null : <> <span className="stale">{journal.stale}</span></>}
      </p>
    )}
  </section>
);
