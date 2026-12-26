// What a person reads before a repository changes who owns its APIs: the spaces it has, or the partners who lose one, then what follows.
import type { Label } from '../../../../shared/kernel/labels';
import type { FocusNode } from '../../../../shared/useFocus/useFocus';
import type { Confirmation } from '../../useSpaceRepositoriesViewModel/useSpaceRepositoriesViewModel';

export type RepositoryConfirmationProps = { id: string; confirmation: Confirmation; label: Label; nodeOf: (...keys: string[]) => FocusNode };

export const RepositoryConfirmation = ({ id, confirmation, label, nodeOf }: RepositoryConfirmationProps) => (
  <div role="group" className="confirmation" tabIndex={-1} ref={nodeOf('confirmation')} aria-labelledby={`${id}-asked`} aria-describedby={`${id}-consequence`}>
    <p id={`${id}-asked`} className="asked">{confirmation.asked}</p>
    <p id={`${id}-consequence`}>{confirmation.consequence}</p>
    <button type="button" className="primary small" onClick={confirmation.confirm}>{confirmation.go}</button>
    <button type="button" className="secondary small" onClick={confirmation.cancel}>{label('ui.admin.spaces.cancel')}</button>
  </div>
);
