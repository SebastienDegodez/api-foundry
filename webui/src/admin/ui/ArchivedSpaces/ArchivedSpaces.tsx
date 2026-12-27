// The archived team spaces in the Administration (A2.2), inside the zone « Espaces »: each one with who archived it and when, « Rétablir »,
// then the journal.
import type { Label } from '../../../shared/kernel/labels';
import type { SpaceArchivesViewModel } from '../useSpaceArchivesViewModel/useSpaceArchivesViewModel';

export type ArchivedSpacesProps = { label: Label; archives: SpaceArchivesViewModel };

export const ArchivedSpaces = ({ label, archives: vm }: ArchivedSpacesProps) => (
  <>
    <h4 id="archived-spaces-title" tabIndex={-1} ref={vm.nodeOf('title')}>{label('ui.admin.spaces.archives')}</h4>
    {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
    <output className="said">{vm.said}</output>
    {vm.empty ? <p className="empty">{vm.empty}</p> : null}
    {vm.archived.length > 0 ? (
      <ul className="spaces" aria-labelledby="archived-spaces-title" aria-busy={vm.deciding}>
        {vm.archived.map(({ space, text, trace, restoreLabel, restore }) => (
          <li key={space}>
            <span className="named">{text} <span className="trace">· {trace}</span></span>
            <button type="button" className="secondary small" aria-label={restoreLabel} onClick={restore}>{label('ui.admin.spaces.archives.restore')}</button>
          </li>
        ))}
      </ul>
    ) : null}
    {vm.journal.length > 0 ? (
      <>
        <h4 id="archived-spaces-journal">{label('ui.admin.spaces.archives.journal')}</h4>
        <ul className="journal" aria-labelledby="archived-spaces-journal">
          {vm.journal.map(({ key, what, trace }) => <li key={key}>{what} <span className="trace">{trace}</span></li>)}
        </ul>
      </>
    ) : null}
  </>
);
