import type { OverviewViewModel } from '../useOverviewViewModel';

export type WaitingZoneProps = {
  pending: number;
  toJudge: string;
  label: OverviewViewModel['label'];
};

// Zone 1: what waits for a decision, and how many: the examples to review and the divergences to judge.
export const WaitingZone = ({ pending, toJudge, label }: WaitingZoneProps) => (
  <section className="zone waiting" aria-labelledby="waiting-title">
    <div className="waiting-text">
      <h2 id="waiting-title">{label('ui.overview.waiting')}</h2>
      <p>{label('ui.overview.waiting.intro')}</p>
    </div>
    <p className="tile">
      <strong id="pending-count">{pending}</strong>
      <span>{label('ui.overview.toReview')}</span>
    </p>
    <p className="tile">
      <strong id="to-judge-count">{toJudge}</strong>
      <span>{label('ui.overview.toJudge')}</span>
    </p>
  </section>
);
