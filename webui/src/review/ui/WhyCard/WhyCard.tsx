import type { ReviewViewModel } from '../useReviewViewModel';
import { ConfidenceShares } from './ConfidenceShares/ConfidenceShares';

export type WhyCardProps = { why: ReviewViewModel['why']; sources: string[]; label: ReviewViewModel['label'] };

// Zone 5: why the example selected is there, its confidence, every value with its origin, then where values come from.
export const WhyCard = ({ why, sources, label }: WhyCardProps) => (
  <section className="card why" aria-labelledby="why-heading">
    <h3 id="why-heading">{label('ui.review.why')}</h3>
    {why ? (
      <>
        <ul className="short">
          {why.reasons.map(reason => (
            <li key={reason.key} className={reason.tone || undefined}>
              {reason.code ? <><code>{reason.code}</code>{': '}</> : null}{reason.text}
            </li>
          ))}
        </ul>
        <ConfidenceShares confidence={why.confidence} label={label} />
        <details className="all-values">
          <summary>{why.allValues.summary}</summary>
          <ul className="values">
            {why.allValues.values.map(value => <li key={value.path}>{value.text}</li>)}
          </ul>
        </details>
      </>
    ) : null}
    <h4>{label('ui.review.sources')}</h4>
    <ol className="sources">
      {sources.map(source => <li key={source}>{source}</li>)}
    </ol>
  </section>
);
