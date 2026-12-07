import type { NavigationViewModel } from '../useNavigationViewModel';

export type ConnectionsProps = Pick<NavigationViewModel, 'label' | 'onConnect'> & { links: NonNullable<NavigationViewModel['links']> };

// The Connections panel under the entries, standalone: what the page read of Microcks, the repository and the traffic.
export const Connections = ({ label, links, onConnect }: ConnectionsProps) => (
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
);
