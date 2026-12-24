import { ChangeButton } from '../../../../shared/ChangeButton/ChangeButton';
import type { ItemRow, ReviewViewModel } from '../../useReviewViewModel';

export type ItemDecisionProps = { row: ItemRow; label: ReviewViewModel['label'] };

// The decision cell of an example: Accept, Edit and Reject while it waits, else what was decided and why.
export const ItemDecision = ({ row, label }: ItemDecisionProps) => (
  <div className="decision">
    {row.corrected ? <span className="corrected">{label('ui.decision.corrected')}</span> : null}
    {row.pending && !row.editor ? (
      <div className="actions">
        <ChangeButton className="primary small" onClick={row.accept}>{label('ui.accept')}</ChangeButton>
        {' '}<ChangeButton className="secondary small" onClick={row.edit}>{label('ui.edit')}</ChangeButton>
        {' '}<ChangeButton className="secondary small" onClick={row.startRejecting}>{label('ui.reject')}</ChangeButton>
      </div>
    ) : null}
    {row.decided ? (
      <>
        <p className={`verdict ${row.decision}`}>{row.decided.text}</p>
        {row.decided.cancellable ? (
          <ChangeButton className="secondary small cancel-acceptance" title={label('ui.decision.cancelAcceptance.title')}
            onClick={row.cancelAcceptance}>
            {label('ui.decision.cancelAcceptance')}
          </ChangeButton>
        ) : null}
        {row.decided.reason ? <p className="reason">{row.decided.reason}</p> : null}
      </>
    ) : null}
  </div>
);
