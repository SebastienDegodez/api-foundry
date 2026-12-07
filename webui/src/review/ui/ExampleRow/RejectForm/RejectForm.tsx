import type { RejecterView, ReviewViewModel } from '../../useReviewViewModel';

export type RejectFormProps = { rejecter: RejecterView; label: ReviewViewModel['label'] };

// The rejection form of an example, under its row: the reason, then the rejection it allows.
export const RejectForm = ({ rejecter, label }: RejectFormProps) => (
  <form className="panel" aria-label={rejecter.heading} onSubmit={event => { event.preventDefault(); rejecter.submit(); }}>
    <label className="field">
      <span>{label('ui.reject.reason')}</span>
      {' '}<input type="text" value={rejecter.reason} onChange={event => rejecter.setReason(event.target.value)} />
    </label>
    <div className="actions">
      <button type="submit" className="primary danger small" disabled={rejecter.disabled}>{label('ui.reject.confirm')}</button>
      {' '}<button type="button" className="secondary small" onClick={rejecter.cancel}>{label('ui.cancel')}</button>
    </div>
  </form>
);
