import { useContext, type ReactNode } from 'react';
import type { Label } from '../../shared/kernel/labels';
import { Popover } from '../../shared/Popover/Popover';
import { HostAccountContext } from './HostAccount';
import { initialsOf } from './initials';

export type AccountMenuProps = {
  label: Label;
  language: string;
  // What the person is here (« Member of payments-team »); none on a page that tells nothing of it.
  membership?: string | undefined;
  // The tutorial, above the preferences, and the screens of the person, under them.
  renderTutorial?: (close: () => void) => ReactNode;
  renderScreens?: (close: () => void) => ReactNode;
};

const personMark = (
  <svg viewBox="0 0 16 16" fill="none" stroke="currentColor" strokeWidth="1.4" strokeLinecap="round" aria-hidden="true">
    <circle cx="8" cy="5" r="2.7" /><path d="M2.8 14c.5-3 2.500-4.500 5.200-4.500s4.700 1.500 5.200 4.500" />
  </svg>
);

// The account of the person at the end of the top bar: the tutorial, the language, the colours, their own screens and the sign-out.
// Nothing inside a host page, which keeps its own.
export const AccountMenu = ({ label, language, membership, renderTutorial, renderScreens }: AccountMenuProps) => {
  const account = useContext(HostAccountContext);
  if (!account) {
    return null;
  }
  const { person, languages, dark, onLanguage, onDark } = account;
  const colours = [{ key: 'light', chosen: !dark }, { key: 'dark', chosen: dark }];
  return (
    <Popover id="account-menu" className="account" name={person ? label('ui.account.of', person.name) : label('ui.account')}
      button={<span className="avatar" aria-hidden="true">{person ? initialsOf(person.name) : personMark}</span>}
      renderPanel={close => (
        <>
          {person || membership ? <p className="who">{person ? <strong>{person.name}</strong> : null}{membership ? <span>{membership}</span> : null}</p> : null}
          {renderTutorial?.(close)}
          <div className="setting" role="group" aria-labelledby="account-language">
            <span id="account-language">{label('ui.account.language')}</span>
            {languages.map(({ code, name }) => (
              <button key={code} type="button" lang={code} aria-pressed={code === language} onClick={() => onLanguage(code)}>{name}</button>
            ))}
          </div>
          <div className="setting" role="group" aria-labelledby="account-colours">
            <span id="account-colours">{label('ui.account.colours')}</span>
            {colours.map(({ key, chosen }) => (
              <button key={key} type="button" aria-pressed={chosen} onClick={() => onDark(key === 'dark')}>{label(`ui.account.colours.${key}`)}</button>
            ))}
          </div>
          {renderScreens ? <><hr />{renderScreens(close)}</> : null}
          {person ? <><hr /><button type="button" className="entry" onClick={person.signOut}>{label('ui.account.signOut')}</button></> : null}
        </>
      )} />
  );
};
