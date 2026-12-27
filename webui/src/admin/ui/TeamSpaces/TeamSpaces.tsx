// The team spaces in the Administration (A2.2): each one by its name and its identifier, « Renommer » and « Membres », the
// repositories of the one chosen (A2.8), « Archiver », the creation of a new one, the journal, then the archived ones. Every expression is a field of the ViewModel.
import { ArchivedSpaces } from '../ArchivedSpaces/ArchivedSpaces';
import { SpaceArchiving } from '../SpaceArchiving/SpaceArchiving';
import { SpaceRepositories } from '../SpaceRepositories/SpaceRepositories';
import type { SpaceArchivesViewModel } from '../useSpaceArchivesViewModel/useSpaceArchivesViewModel';
import type { SpaceRepositoriesViewModel } from '../useSpaceRepositoriesViewModel/useSpaceRepositoriesViewModel';
import type { Refused, TeamSpacesViewModel } from '../useTeamSpacesViewModel/useTeamSpacesViewModel';
import './TeamSpaces.css';

export type TeamSpacesProps = { spaces: TeamSpacesViewModel; repositories: SpaceRepositoriesViewModel; archives: SpaceArchivesViewModel };

// What is read with a field: its hint, then the refusal when it is about it.
const about = (form: 'creation' | 'renaming', field: 'space' | 'name', refusal: Refused | null) => {
  const refused = refusal?.field === field;
  return {
    'aria-describedby': `team-space-${form}-${field}-hint${refused ? ` team-space-${form}-refusal` : ''}`,
    'aria-invalid': refused || undefined
  };
};

export const TeamSpaces = ({ spaces: vm, repositories, archives }: TeamSpacesProps) => {
  const { label, creation, renaming } = vm;
  return (
    <section className="card team-spaces" aria-labelledby="team-spaces-title">
      <h3 id="team-spaces-title">{label('ui.admin.spaces.title')}</h3>
      <p className="hint">{label('ui.admin.spaces.intro')}</p>
      {vm.empty ? <p className="empty">{vm.empty}</p> : null}
      <ul className="spaces" aria-labelledby="team-spaces-title">
        {vm.rows.map(({ id, text }) => (
          <li key={id}>
            <span id={`team-space-${id}`} className="named">{text}</span>
            <button type="button" className="secondary small" aria-describedby={`team-space-${id}`} ref={vm.nodeOf(`rename:${id}`)}
              onClick={() => vm.rename(id)}>{label('ui.admin.spaces.rename')}</button>
            <button type="button" className="secondary small" aria-describedby={`team-space-${id}`} ref={vm.nodeOf(`members:${id}`)}
              onClick={() => vm.members(id)}>{label('ui.admin.spaces.members')}</button>
            <button type="button" className="secondary small" aria-describedby={`team-space-${id}`} ref={repositories.nodeOf(`open:${id}`)}
              onClick={() => repositories.open(id, text)}>{label('ui.admin.spaces.repositories')}</button>
            <button type="button" className="secondary small" aria-label={archives.archiveLabel(text)} ref={archives.nodeOf(`archive:${id}`)}
              onClick={() => archives.ask(id)}>{label('ui.admin.spaces.archives.archive')}</button>
          </li>
        ))}
      </ul>
      {archives.confirmation ? <SpaceArchiving label={label} confirmation={archives.confirmation} deciding={archives.deciding} nodeOf={archives.nodeOf} /> : null}
      <output className="created">{vm.created}</output>
      {repositories.panel ? <SpaceRepositories key={repositories.panel.space} label={label} panel={repositories.panel} nodeOf={repositories.nodeOf} /> : null}
      {renaming ? (
        <form aria-labelledby="team-space-renaming-title" noValidate onSubmit={renaming.save}>
          <h4 id="team-space-renaming-title">{renaming.title}</h4>
          <label>
            {label('ui.admin.spaces.field.name')}
            <input type="text" ref={vm.nodeOf('renaming')} value={renaming.name} onChange={event => renaming.write(event.target.value)}
              {...about('renaming', 'name', renaming.refusal)} required spellCheck={false} autoComplete="off" />
          </label>
          <button type="submit" className="primary small" disabled={!renaming.ready}>{label('ui.admin.spaces.save')}</button>
          <button type="button" className="secondary small" onClick={renaming.cancel}>{label('ui.admin.spaces.cancel')}</button>
          <p id="team-space-renaming-name-hint" className="hint">{label('ui.admin.spaces.name.hint')}</p>
          {renaming.refusal ? <p id="team-space-renaming-refusal" className="refusal" role="alert">{renaming.refusal.text}</p> : null}
        </form>
      ) : null}
      <form aria-labelledby="team-space-creation-title" noValidate onSubmit={creation.create}>
        <h4 id="team-space-creation-title">{label('ui.admin.spaces.create.title')}</h4>
        <label>
          {label('ui.admin.spaces.field.space')}
          <input type="text" ref={vm.nodeOf('creation:space')} value={creation.space} onChange={event => creation.writeSpace(event.target.value)}
            {...about('creation', 'space', creation.refusal)} required spellCheck={false} autoCapitalize="none"
            autoComplete="off" />
        </label>
        <label>
          {label('ui.admin.spaces.field.name')}
          <input type="text" ref={vm.nodeOf('creation:name')} value={creation.name} onChange={event => creation.writeName(event.target.value)}
            {...about('creation', 'name', creation.refusal)} required spellCheck={false} autoComplete="off" />
        </label>
        <button type="submit" className="primary small" disabled={!creation.ready}>{label('ui.admin.spaces.create')}</button>
        <p id="team-space-creation-space-hint" className="hint">{label('ui.admin.spaces.create.hint')}</p>
        <p id="team-space-creation-name-hint" className="hint">{label('ui.admin.spaces.name.hint')}</p>
        {creation.refusal ? <p id="team-space-creation-refusal" className="refusal" role="alert">{creation.refusal.text}</p> : null}
      </form>
      {vm.journal.length > 0 ? (
        <>
          <h4 id="team-spaces-journal">{label('ui.admin.spaces.journal')}</h4>
          <ul className="journal" aria-labelledby="team-spaces-journal">
            {vm.journal.map(({ key, what, trace }) => <li key={key}>{what} <span className="trace">{trace}</span></li>)}
          </ul>
        </>
      ) : null}
      <ArchivedSpaces label={label} archives={archives} />
    </section>
  );
};
