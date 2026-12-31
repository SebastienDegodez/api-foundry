import type { ConsumerNoticesZone, OverviewViewModel } from '../useOverviewViewModel';

export type ConsumerNoticesProps = {
  zone: ConsumerNoticesZone;
  label: OverviewViewModel['label'];
};

// The notices to the consumers of the team space (FR-303, NFR-02): each version proposed, before its merge, that breaks an
// operation a service of the team calls, dated, with the way to the « Changements » page of the API. Names and dates only.
export const ConsumerNotices = ({ zone, label }: ConsumerNoticesProps) => (
  <section className="zone panel" aria-labelledby="consumer-notices-title">
    <h3 id="consumer-notices-title">{label('ui.overview.consumerNotices')}</h3>
    <p className="intro">{zone.intro}</p>
    {zone.rows.length > 0 && (
      <ul id="consumer-notices" className="rows">
        {zone.rows.map(row => (
          <li key={row.key}>
            <span className="notice">{row.text}</span>
            {row.changes ? <button type="button" className="secondary small" onClick={row.changes.run}>{row.changes.text}</button> : null}
          </li>
        ))}
      </ul>
    )}
    {zone.unavailable === null ? null : <p className="empty">{zone.unavailable}</p>}
  </section>
);
