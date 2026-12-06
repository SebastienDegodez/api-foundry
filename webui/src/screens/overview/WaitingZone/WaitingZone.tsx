import type { OverviewViewModel } from '../useOverviewViewModel';

export type WaitingZoneProps = {
  pending: number;
  label: OverviewViewModel['label'];
};

// Zone 1: what waits for a review, and how many.
export const WaitingZone = ({ pending, label }: WaitingZoneProps) => (
  <section className="zone waiting" aria-labelledby="waiting-title">
    <div className="waiting-text">
      <h2 id="waiting-title">{label('ui.overview.waiting')}</h2>
      <p>{label('ui.overview.waiting.intro')}</p>
    </div>
    <p className="tile">
      <strong id="pending-count">{pending}</strong>
      <span>{label('ui.overview.toReview')}</span>
    </p>
  </section>
);
