import type { TrafficCoverageViewModel } from '../useTrafficCoverageViewModel';

export type UnmatchedFlowProps = { flow: TrafficCoverageViewModel['unmatched']['flows'][number] };

// One flow no contract claims, and, once opened, the mapping line that would bind it to the API chosen.
export const UnmatchedFlow = ({ flow }: UnmatchedFlowProps) => (
  <>
    <tr className="flow" data-service={flow.service}>
      <td>
        <code className="service">{flow.service}</code>
        {' '}{flow.unknownApi ? <span className="unknown-api">{flow.unknownApi}</span> : null}
      </td>
      <td><code className="host">{flow.host}</code></td>
      <td className="number">{flow.exchanges}</td>
      <td className="actions">
        <button type="button" className="link" aria-expanded={flow.mapping.expanded} aria-label={flow.mapping.ariaLabel}
          disabled={flow.mapping.disabled} onClick={flow.mapping.toggle}>{flow.mapping.text}</button>
      </td>
    </tr>
    {flow.panel ? (
      <tr className="mapping">
        <td colSpan={4}>
          <label htmlFor="mapping-api">{flow.panel.label}</label>
          {' '}<select className="foundry-select" id="mapping-api" value={flow.panel.value} onChange={event => flow.panel?.choose(Number(event.target.value))}>
            {flow.panel.options.map((option, index) => <option key={option.key} value={index}>{option.text}</option>)}
          </select>
          <pre id="mapping-snippet" tabIndex={-1} ref={flow.panel.snippetNode}><code>{flow.panel.snippet}</code></pre>
          <p className="hint">{flow.panel.hint}</p>
        </td>
      </tr>
    ) : null}
  </>
);
