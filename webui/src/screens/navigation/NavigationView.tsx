import type { NavigationViewModel } from './useNavigationViewModel';

// Zone 2 of Foundry standalone (PRD §19): the navigation, the Overview first, then the screens grouped by what they are
// for. Inside a host page the same entries are its tabs, without groups.
export const NavigationView = ({ viewModel }: { viewModel: NavigationViewModel }) => {
  const { label, grouped, home, groups, onScreen } = viewModel;
  const entry = (item: { screen: string; text: string; current: boolean }) => (
    <button key={item.screen} type="button" className="tab" aria-current={item.current ? 'page' : undefined}
      onClick={() => onScreen(item.screen)}>
      <span>{item.text}</span>
    </button>
  );
  return (
    <nav className={`navigation${grouped ? ' grouped' : ''}`} aria-label={label('ui.screens')}>
      <div className="entries">
        {entry(home)}
        {groups.map(group => (grouped ? (
          <section key={group.key} className="group" aria-labelledby={`group-${group.key}`}>
            <h2 id={`group-${group.key}`} className="eyebrow">{group.heading}</h2>
            {group.entries.map(entry)}
          </section>
        ) : group.entries.map(entry)))}
      </div>
    </nav>
  );
};
