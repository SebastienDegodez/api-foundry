import type { ItemRow } from '../../useReviewViewModel';

export type ItemScoreProps = { score: ItemRow['score'] };

// The confidence score of an example, and whether it is below the team threshold.
export const ItemScore = ({ score }: ItemScoreProps) => (
  <div className={`score${score.below ? ' below' : ''}`}>
    {score.value ? (
      <>
        <span className="score-value">{score.value}</span>
        {' '}{score.below ? <span className="below-threshold">{score.belowText}</span> : null}
      </>
    ) : <span aria-hidden="true">—</span>}
  </div>
);
