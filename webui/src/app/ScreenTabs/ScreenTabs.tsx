import type { NavigationEntry } from '../../shared/application/navigation';

export type ScreenTabsProps = {
  // What gathers the screens: « Exemples », « Réglages », « Catalogue ».
  name: string;
  tabs: NavigationEntry[];
  onScreen: (screen: string) => void;
};

// The screens an entry of the menu gathers, above the one open, which is current.
export const ScreenTabs = ({ name, tabs, onScreen }: ScreenTabsProps) => (
  <nav className="screen-tabs" aria-label={name}>
    <ul>
      {tabs.map(({ screen, text, current, disabled, count }) => (
        <li key={screen}>
          <button type="button" aria-current={current ? 'page' : undefined} disabled={disabled} onClick={() => onScreen(screen)}>
            {text}{count !== null ? <span className="count">{count}</span> : null}
          </button>
        </li>
      ))}
    </ul>
  </nav>
);
