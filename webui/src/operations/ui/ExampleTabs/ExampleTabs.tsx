// The reviewed examples of an operation by tabs, as the mock-up draws them (docs/portal/maquettes/portal-api.png,
// EP-001-S22, FR-104): one tab per example, named by the example and, for an error, its status (« montant-trop-eleve ·
// 422 »), the first four then « +2 » for the others; under the tab chosen, its request and its response side by side, as
// Microcks imported them from the example delivered, never a value of the traffic (NFR-02), then its facts in chips:
// « ✓ Rejoué dans Microcks », its technique, the provenance of its values, its standing and its reviewer.
import { useRef, type KeyboardEvent } from 'react';
import type { ExampleTabsView } from '../useOperationPageViewModel/useOperationPageViewModel';

export type ExampleTabsProps = {
  label: (key: string, ...parameters: unknown[]) => string;
  operation: string;
  view: ExampleTabsView;
  show: (example: string) => void;
  showAll: () => void;
};

export const ExampleTabs = ({ label, operation, view, show, showAll }: ExampleTabsProps) => {
  const tabs = useRef<Record<string, HTMLButtonElement | null>>({});
  const shown = view.shown;
  // The arrows move from tab to tab, Home and End to the first and the last, as the tabs pattern of WAI-ARIA asks.
  const onKey = (event: KeyboardEvent<HTMLButtonElement>, from: string) => {
    const keys = view.tabs.map(line => line.key);
    const at = keys.indexOf(from);
    const moves: Record<string, number> = { ArrowRight: at + 1, ArrowLeft: at - 1 + keys.length, Home: 0, End: keys.length - 1 };
    const to = moves[event.key];
    if (to === undefined) {
      return;
    }
    event.preventDefault();
    const next = keys[to % keys.length] ?? from;
    show(next);
    tabs.current[next]?.focus();
  };
  return (
    <div className="example-tabs">
      <div className="tab-row">
        <div role="tablist" aria-label={label('ui.operations.examples.tabs', operation)}>
          {view.tabs.map((line, index) => (
            <button key={line.key} type="button" role="tab" id={`example-tab-${index}`} aria-controls="example-panel"
              aria-selected={line.key === shown?.key} tabIndex={line.key === shown?.key ? 0 : -1}
              ref={element => { tabs.current[line.key] = element; }}
              onClick={() => show(line.key)} onKeyDown={event => onKey(event, line.key)}>
              {line.tab}
            </button>
          ))}
        </div>
        {view.more > 0 ? (
          <button type="button" className="more" aria-label={label('ui.operations.examples.moreLabel', view.more)} onClick={showAll}>
            {label('ui.operations.examples.more', view.more)}
          </button>
        ) : null}
      </div>
      {shown ? (
        <div role="tabpanel" id="example-panel" aria-labelledby={`example-tab-${view.tabs.indexOf(shown)}`}>
          {shown.exchange ? (
            <div className="exchange">
              <figure>
                <figcaption>{shown.exchange.requestTitle}</figcaption>
                <pre><code>{shown.exchange.request}</code></pre>
              </figure>
              <figure>
                <figcaption>{shown.exchange.responseTitle}</figcaption>
                <pre><code>{shown.exchange.response}</code></pre>
              </figure>
            </div>
          ) : <p className="no-exchange">{label('ui.operations.examples.noExchange')}</p>}
          <ul className={shown.verified ? 'facts verified' : 'facts'} aria-label={label('ui.operations.examples.facts', shown.name)}>
            {shown.badge ? <li className="badge">{shown.badge}</li> : null}
            <li className="kind">{shown.kind}</li>
            <li className="technique">{shown.technique}</li>
            <li className="provenance">{shown.provenance}</li>
            <li className="standing">{shown.standing}</li>
            {shown.replayed ? <li className="replayed">{shown.replayed}</li> : null}
            <li className="by">{shown.by}</li>
          </ul>
        </div>
      ) : null}
    </div>
  );
};
