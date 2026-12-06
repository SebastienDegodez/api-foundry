import type { NavigationEntry } from '../../usecases/navigation';
import type { NavigationViewModel } from './useNavigationViewModel';

// Zone 2 of Foundry standalone (PRD §19): the navigation, the Overview first, then the screens grouped by what they are
// for. Inside a host page the same entries are its tabs, without groups.
export const NavigationView = ({ viewModel }: { viewModel: NavigationViewModel }) => {
  const { label, grouped, home, groups, onScreen, links, onConnect } = viewModel;
  const entry = (item: NavigationEntry) => (
    <button key={item.screen} type="button" className="tab" aria-current={item.current ? 'page' : undefined}
      disabled={item.disabled} onClick={() => onScreen(item.screen)}>
      <span>{item.text}</span>{item.count !== null ? <span className="count">{item.count}</span> : null}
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
      {links ? (
        <section id="connections" className="connections" aria-labelledby="connections-title">
          <h2 id="connections-title" className="eyebrow">{label('ui.connections')}</h2>
          <p id="connection-microcks">
            {links.microcks === 'connected' ? <><span className="ok" aria-hidden="true">✓</span> {label('ui.connections.microcks.connected')}</>
              : links.microcks === 'none' ? (
                <>{label('ui.connections.microcks.none')}{' '}
                  <a href="#connect-microcks" onClick={event => { event.preventDefault(); onConnect(); }}>{label('ui.connections.connect')}</a></>
              ) : links.microcks === 'unavailable' ? <><span className="off" aria-hidden="true">●</span> {label('ui.connections.microcks.unavailable')}</>
                : label('ui.connections.microcks.unknown')}
          </p>
          <p id="connection-repository">
            {links.repository
              ? <><span className="ok" aria-hidden="true">✓</span> {label('ui.connections.repository', label(`ui.setup.forge.${links.forge}`), links.repository)}</>
              : label('ui.connections.repository.none')}
          </p>
          <p id="connection-traffic">
            {links.traffic === 'receiving' ? <><span className="live" aria-hidden="true">●</span> {label('ui.connections.traffic.receiving')}</>
              : links.traffic === 'silent' ? label('ui.connections.traffic.silent') : label('ui.connections.traffic.unknown')}
          </p>
        </section>
      ) : null}
    </nav>
  );
};
