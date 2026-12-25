// What a person reads before an API open to partner companies changes hands (A4.3): their names, then what becomes of the API.
import type { Label } from '../../../../shared/kernel/labels';
import type { FocusNode } from '../../../../shared/useFocus/useFocus';
import type { AssignmentConfirmation as Asked } from '../../useApiAssignmentsViewModel/useApiAssignmentsViewModel';

export type AssignmentConfirmationProps = { id: string; confirmation: Asked; label: Label; nodeOf: (...keys: string[]) => FocusNode };

export const AssignmentConfirmation = ({ id, confirmation, label, nodeOf }: AssignmentConfirmationProps) => (
  <div role="group" className="confirmation" tabIndex={-1} ref={nodeOf('confirmation')} aria-labelledby={`${id}-asked`} aria-describedby={`${id}-consequence`}>
    <p id={`${id}-asked`} className="asked">{confirmation.asked}</p>
    <p id={`${id}-consequence`}>{confirmation.consequence}</p>
    <button type="button" className="primary small" onClick={confirmation.confirm}>{confirmation.go}</button>
    <button type="button" className="secondary small" onClick={confirmation.cancel}>{label('ui.admin.spaces.cancel')}</button>
  </div>
);
