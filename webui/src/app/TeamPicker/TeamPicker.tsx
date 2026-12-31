import { Popover } from '../../shared/Popover/Popover';
import type { Label } from '../../shared/kernel/labels';
import type { SpaceChoice } from '../../shared/kernel/spaces';

export type TeamPickerProps = {
  label: Label;
  spaces: SpaceChoice[];
  chosen: string | undefined;
  onSpace: (space: string) => void;
  // Asks to join another team; none inside a host page, where there is no page for it.
  onJoin?: (() => void) | undefined;
};

const mark = (path: string) => (
  <svg viewBox="0 0 16 16" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d={path} /></svg>
);

// The team the person works in, on the left of the top bar on every page, and the way to another one of theirs or to one they join.
export const TeamPicker = ({ label, spaces, chosen, onSpace, onJoin }: TeamPickerProps) => {
  const team = spaces.find(({ id }) => id === chosen)?.text ?? chosen ?? '—';
  // Nothing to choose: the name alone.
  if (spaces.length < 2 && !onJoin) {
    return <span id="space" className="only-team">{team}</span>;
  }
  return (
    <Popover id="team-menu" className="team" name={label('ui.top.team', team)}
      button={<><span id="space" className="name">{team}</span>{mark('M4 6l4 4 4-4')}</>}
      renderPanel={close => (
        <>
          {spaces.map(({ id, text }) => (
            <button key={id} type="button" className="entry" aria-current={id === chosen ? 'true' : undefined} onClick={() => {
              close();
              if (id !== chosen) {
                onSpace(id);
              }
            }}>{text}{id === chosen ? mark('M3 8.500l3.500 3.500L13 5') : null}</button>
          ))}
          {onJoin ? (
            <>
              {spaces.length > 0 ? <hr /> : null}
              <button type="button" className="entry" onClick={() => {
                close();
                onJoin();
              }}>{label('ui.top.joinAnother')}</button>
            </>
          ) : null}
        </>
      )} />
  );
};
