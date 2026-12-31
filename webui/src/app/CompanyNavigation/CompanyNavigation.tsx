import type { ReactNode } from 'react';
import type { NavigationEntry } from '../../shared/application/navigation';
import { Popover } from '../../shared/Popover/Popover';
import type { Label } from '../../shared/kernel/labels';

export type CompanyNavigationProps = {
  label: Label;
  entries: NavigationEntry[];
  onEntry: (screen: string) => void;
  // What « Connecter un agent » opens under it, without leaving the screen.
  renderAgent: (close: () => void) => ReactNode;
};

const agentMark = (
  <svg viewBox="0 0 16 16" fill="none" stroke="currentColor" strokeWidth="1.4" strokeLinejoin="round" strokeLinecap="round" aria-hidden="true">
    <path d="M3 5h10v8H3zM8 5V2.500M6 8.500v1M10 8.500v1" />
  </svg>
);

// What the whole company shares, in the top bar of every page: the catalogue and how to connect an agent.
export const CompanyNavigation = ({ label, entries, onEntry, renderAgent }: CompanyNavigationProps) => (
  <nav className="company" aria-label={label('ui.top.company')}>
    <ul>
      {entries.map(({ screen, text, current }) => (
        <li key={screen}>
          {screen === 'agents' ? (
            <Popover id="agent-menu" className="agent" name={text} current={current} button={<>{agentMark}<span className="text">{text}</span></>} renderPanel={renderAgent} />
          ) : (
            <button type="button" className="page" aria-current={current ? 'page' : undefined} onClick={() => onEntry(screen)}>{text}</button>
          )}
        </li>
      ))}
    </ul>
  </nav>
);
