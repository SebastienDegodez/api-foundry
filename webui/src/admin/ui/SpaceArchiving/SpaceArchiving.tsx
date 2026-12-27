// What is read before a team space is archived (A2.2): what its members lose, what stays, and, once Foundry refused, the APIs to transfer
// first.
import type { Label } from '../../../shared/kernel/labels';
import type { SpaceArchivesViewModel } from '../useSpaceArchivesViewModel/useSpaceArchivesViewModel';

export type SpaceArchivingProps = { label: Label; confirmation: NonNullable<SpaceArchivesViewModel['confirmation']>; deciding: boolean; nodeOf: SpaceArchivesViewModel['nodeOf'] };

export const SpaceArchiving = ({ label, confirmation, deciding, nodeOf }: SpaceArchivingProps) => (
  <fieldset className="confirmation" tabIndex={-1} ref={nodeOf('confirmation')} aria-labelledby="space-archiving-asked" aria-describedby="space-archiving-consequences"
    aria-busy={deciding}>
    <p id="space-archiving-asked" className="asked">{confirmation.asked}</p>
    <div id="space-archiving-consequences">{confirmation.consequences.map(one => <p key={one}>{one}</p>)}</div>
    {confirmation.refusal ? <p className="refusal" role="alert">{confirmation.refusal}</p> : null}
    <button type="button" className="primary small" onClick={confirmation.confirm}>{confirmation.go}</button>
    <button type="button" className="secondary small" onClick={confirmation.cancel}>{label('ui.admin.spaces.cancel')}</button>
  </fieldset>
);
