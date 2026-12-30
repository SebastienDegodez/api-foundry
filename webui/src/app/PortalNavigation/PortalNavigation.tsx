import type { PortalEntry } from '../../shared/application/navigation';
import type { Label } from '../../shared/kernel/labels';

export type PortalNavigationProps = {
  label: Label;
  entries: PortalEntry[];
  onEntry: (screen: string) => void;
};

// The pages of the catalogue under the top bar (EP-001-S17): the APIs, their changes, their quality; the one open is current.
export const PortalNavigation = ({ label, entries, onEntry }: PortalNavigationProps) => (
  <nav className="portal-pages" aria-label={label('ui.nav.portal')}>
    <ul>
      {entries.map(entry => (
        <li key={entry.screen}>
          <button type="button" aria-current={entry.current ? 'page' : undefined} onClick={() => onEntry(entry.screen)}>{entry.text}</button>
        </li>
      ))}
    </ul>
  </nav>
);
