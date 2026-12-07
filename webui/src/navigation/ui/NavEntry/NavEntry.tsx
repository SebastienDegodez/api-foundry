import type { NavigationEntry } from '../../../shared/application/navigation';

export type NavEntryProps = { entry: NavigationEntry; onScreen: (screen: string) => void };

// One entry of the navigation: the screen's name, then the figure beside it (what waits for a decision).
export const NavEntry = ({ entry, onScreen }: NavEntryProps) => (
  <button type="button" className="tab" aria-current={entry.current ? 'page' : undefined}
    disabled={entry.disabled} onClick={() => onScreen(entry.screen)}>
    <span>{entry.text}</span>{entry.count !== null ? <span className="count">{entry.count}</span> : null}
  </button>
);
