import type { ReviewViewModel } from '../useReviewViewModel';

export type MergeLineProps = { line: NonNullable<ReviewViewModel['mergeLine']>; label: ReviewViewModel['label'] };

// Where the automatic merge of the proposal stands, with its pull request when there is one.
export const MergeLine = ({ line, label }: MergeLineProps) => (
  <p id="automatic-merge" className={`automatic-merge ${line.tone}`} role="status">
    {line.text}{' '}
    {line.address ? (
      <a href={line.address} target="_blank" rel="noopener noreferrer">{label('ui.review.autoMerge.pullRequest')}</a>
    ) : null}
  </p>
);
