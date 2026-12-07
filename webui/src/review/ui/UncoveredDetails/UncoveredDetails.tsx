import type { ReviewViewModel } from '../useReviewViewModel';

export type UncoveredDetailsProps = { uncovered: ReviewViewModel['uncovered'] };

// What no example covers, folded under its count.
export const UncoveredDetails = ({ uncovered }: UncoveredDetailsProps) => (
  <section className="card">
    <details className="uncovered">
      <summary><h3 id="uncovered-heading">{uncovered.heading}</h3></summary>
      <ul id="uncovered" aria-labelledby="uncovered-heading">
        {uncovered.lines.map((line, index) => <li key={index}>{line}</li>)}
      </ul>
    </details>
  </section>
);
