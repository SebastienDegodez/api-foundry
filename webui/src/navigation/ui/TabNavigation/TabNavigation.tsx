import { NavEntry } from '../NavEntry/NavEntry';
import type { NavigationViewModel } from '../useNavigationViewModel';

export type TabNavigationProps = Pick<NavigationViewModel, 'label' | 'home' | 'groups' | 'onScreen'>;

// Inside a host page: the Overview then every screen in one row of tabs, without groups.
export const TabNavigation = ({ label, home, groups, onScreen }: TabNavigationProps) => (
  <nav className="navigation" aria-label={label('ui.screens')}>
    <div className="entries">
      <NavEntry entry={home} onScreen={onScreen} />
      {groups.map(group => group.entries.map(entry => <NavEntry key={entry.screen} entry={entry} onScreen={onScreen} />))}
    </div>
  </nav>
);
