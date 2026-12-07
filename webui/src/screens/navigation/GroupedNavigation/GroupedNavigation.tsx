import { Connections } from '../Connections/Connections';
import { NavEntry } from '../NavEntry/NavEntry';
import type { NavigationViewModel } from '../useNavigationViewModel';

export type GroupedNavigationProps = Pick<NavigationViewModel, 'label' | 'home' | 'groups' | 'onScreen' | 'links' | 'onConnect'>;

// Standalone: the Overview first, then the screens under the heading of what they are for, then the Connections panel.
export const GroupedNavigation = ({ label, home, groups, onScreen, links, onConnect }: GroupedNavigationProps) => (
  <nav className="navigation grouped" aria-label={label('ui.screens')}>
    <div className="entries">
      <NavEntry entry={home} onScreen={onScreen} />
      {groups.map(group => (
        <section key={group.key} className="group" aria-labelledby={`group-${group.key}`}>
          <h2 id={`group-${group.key}`} className="eyebrow">{group.heading}</h2>
          {group.entries.map(entry => <NavEntry key={entry.screen} entry={entry} onScreen={onScreen} />)}
        </section>
      ))}
    </div>
    {links ? <Connections label={label} links={links} onConnect={onConnect} /> : null}
  </nav>
);
