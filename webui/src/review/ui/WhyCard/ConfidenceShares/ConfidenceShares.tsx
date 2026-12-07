import type { ReviewViewModel } from '../../useReviewViewModel';

export type ConfidenceSharesProps = {
  confidence: NonNullable<ReviewViewModel['why']>['confidence'];
  label: ReviewViewModel['label'];
};

// The confidence score of the example selected: the share of each value origin, then the weights it uses.
export const ConfidenceShares = ({ confidence, label }: ConfidenceSharesProps) => (
  <section className={`confidence${confidence.below ? ' below' : ''}`} aria-labelledby="confidence-heading">
    <h4 id="confidence-heading">
      {confidence.heading}
      {' '}{confidence.belowHeading ? <span className="below-threshold">{confidence.belowHeading}</span> : null}
    </h4>
    {!confidence.none ? (
      <table className="shares">
        <caption className="visually-hidden">{label('ui.review.score.caption')}</caption>
        <tbody>
          {confidence.shares.map(share => (
            <tr key={share.kind} className={`share share-${share.kind}`}>
              <th scope="row"><span className={`origin origin-${share.kind}`}>{share.origin}</span></th>
              <td>{share.text}</td>
              <td className="contribution">{share.contribution}</td>
            </tr>
          ))}
        </tbody>
      </table>
    ) : null}
    <p className="weights">{confidence.weights}</p>
  </section>
);
