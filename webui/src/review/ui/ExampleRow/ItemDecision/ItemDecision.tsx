import type { ItemRow, ReviewViewModel } from '../../useReviewViewModel';

export type ItemDecisionProps = { row: ItemRow; label: ReviewViewModel['label'] };

// The decision cell of an example: Accept, Edit and Reject while it waits, else what was decided and why.
export const ItemDecision = ({ row, label }: ItemDecisionProps) => (
  <div className="decision">
    {row.corrected ? <span className="corrected">{label('ui.decision.corrected')}</span> : null}
    {row.pending && !row.editor ? (
      <div className="actions">
        <button type="button" className="primary small" onClick={row.accept}>{label('ui.accept')}</button>
        {' '}<button type="button" className="secondary small" onClick={row.edit}>{label('ui.edit')}</button>
        {' '}<button type="button" className="secondary small" onClick={row.startRejecting}>{label('ui.reject')}</button>
      </div>
    ) : null}
    {row.decided ? (
      <>
        <p className={`verdict ${row.decision}`}>{row.decided.text}</p>
        {row.decided.cancellable ? (
          <button type="button" className="secondary small cancel-acceptance" title={label('ui.decision.cancelAcceptance.title')}
            onClick={row.cancelAcceptance}>
            {label('ui.decision.cancelAcceptance')}
          </button>
        ) : null}
        {row.decided.reason ? <p className="reason">{row.decided.reason}</p> : null}
      </>
    ) : null}
  </div>
);
