import type { ReviewViewModel } from '../useReviewViewModel';

export type WithdrawalProps = { withdrawal: NonNullable<ReviewViewModel['withdrawal']>; label: ReviewViewModel['label'] };

// A withdrawal proposed for this proposal, and the button that opens it.
export const Withdrawal = ({ withdrawal, label }: WithdrawalProps) => (
  <p id="withdrawal" className="withdrawal" role="status">
    {label('ui.decision.withdrawalProposed')}{' '}
    {' '}<button type="button" className="secondary small" onClick={withdrawal.open}>{label('ui.decision.withdrawalOpen')}</button>
  </p>
);
