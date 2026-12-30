import { Connections } from '../Connections/Connections';
import { NavEntry } from '../NavEntry/NavEntry';
import type { NavigationViewModel } from '../useNavigationViewModel';

export type SideNavigationProps = Pick<NavigationViewModel, 'label' | 'entries' | 'onScreen' | 'links' | 'onConnect'>;

// Standalone: the entries of the team one under the other, then the Connections panel.
export const SideNavigation = ({ label, entries, onScreen, links, onConnect }: SideNavigationProps) => (
  <nav className="navigation side" aria-label={label('ui.screens')}>
    <ul className="entries">
      {entries.map(entry => <li key={entry.screen}><NavEntry entry={entry} onScreen={onScreen} /></li>)}
    </ul>
    {links ? <Connections label={label} links={links} onConnect={onConnect} /> : null}
  </nav>
);
