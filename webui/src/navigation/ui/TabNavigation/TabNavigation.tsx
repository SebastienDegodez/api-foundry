import { NavEntry } from '../NavEntry/NavEntry';
import type { NavigationViewModel } from '../useNavigationViewModel';

export type TabNavigationProps = Pick<NavigationViewModel, 'label' | 'entries' | 'onScreen'>;

// Inside a host page: every screen in one row of tabs.
export const TabNavigation = ({ label, entries, onScreen }: TabNavigationProps) => (
  <nav className="navigation" aria-label={label('ui.screens')}>
    <div className="entries">
      {entries.map(entry => <NavEntry key={entry.screen} entry={entry} onScreen={onScreen} />)}
    </div>
  </nav>
);
