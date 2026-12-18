import type { PortalEntry } from '../../shared/application/navigation';
import type { Label } from '../../shared/kernel/labels';

export type PortalNavigationProps = {
  label: Label;
  entries: PortalEntry[];
  onEntry: (screen: string) => void;
};

// The middle of the top bar on a page of the portal (EP-001-S17): « Portail », then its entries, the one of the page open
// current, in place of the team space of the tooling screens.
export const PortalNavigation = ({ label, entries, onEntry }: PortalNavigationProps) => (
  <>
    <span className="portal-name">{label('ui.nav.portal')}</span>
    <nav className="portal" aria-label={label('ui.nav.portal')}>
      <ul>
        {entries.map(entry => (
          <li key={entry.screen}>
            <button type="button" aria-current={entry.current ? 'page' : undefined} onClick={() => onEntry(entry.screen)}>{entry.text}</button>
          </li>
        ))}
      </ul>
    </nav>
  </>
);
