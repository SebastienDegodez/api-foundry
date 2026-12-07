import { HarImport } from '../HarImport/HarImport';
import { ListenerProtocols } from '../ListenerProtocols/ListenerProtocols';
import { TeamToken } from '../TeamToken/TeamToken';
import { TrafficCandidates } from '../TrafficCandidates/TrafficCandidates';
import type { SourcesViewModel } from '../useSourcesViewModel';

export type TrafficListenerProps = Pick<SourcesViewModel, 'label' | 'listener' | 'har' | 'candidates'>;

// The traffic listener (zone 3): what it receives, from whom, what it read, and the candidates it found.
export const TrafficListener = ({ label, listener, har, candidates }: TrafficListenerProps) => (
  <section id="traffic-listener" className="zone card" aria-labelledby="traffic-listener-title">
    <h3 id="traffic-listener-title">{label('ui.sources.listener')}</h3>
    <p id="reception-status" className={`status ${listener.status.kind}`} role="status">
      <span className="dot" aria-hidden="true" />
      {' '}{listener.status.text}
    </p>
    <ListenerProtocols protocols={listener.protocols} />

    <TeamToken label={label} token={listener.token} />

    <h4>{label('ui.sources.bodyAttributes')}</h4>
    <p className="attributes"><code>http.request.body.content</code>, <code>http.response.body.content</code></p>
    {listener.aliases.length > 0 ? (
      <p id="aliases" className="aliases">
        {label('ui.sources.aliases')}{' '}
        {listener.aliases.map(alias => (
          <span key={alias.key}>{alias.separator}<code>{alias.name}</code></span>
        ))}
      </p>
    ) : null}

    <h4>{label('ui.sources.reception')}</h4>
    <p id="reception-report" className="report">{listener.report}</p>

    <HarImport label={label} har={har} />

    <TrafficCandidates label={label} candidates={candidates} />
  </section>
);
