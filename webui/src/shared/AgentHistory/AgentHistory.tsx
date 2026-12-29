import type { AgentHistoryViewModel } from '../useAgentHistory/useAgentHistory';
import './AgentHistory.css';

export type AgentHistoryProps = { history: AgentHistoryViewModel; id: string };

// What an agent did (A6.11): each of its calls, those refused too, the last first.
export const AgentHistory = ({ history: { label, title, rows, refusal, page, newer, older }, id }: AgentHistoryProps) => (
  <section className="agent-history" id={id} aria-label={title}>
    {refusal ? <p className="refusal" role="alert">{refusal}</p> : null}
    {rows?.length === 0 ? <p className="hint">{label('ui.agentHistory.none')}</p> : null}
    {rows?.length ? (
      <div className="scrolled">
        <table aria-label={title}>
          <thead>
            <tr>
              <th scope="col">{label('ui.agentHistory.when')}</th>
              <th scope="col">{label('ui.agentHistory.action')}</th>
              <th scope="col">{label('ui.agentHistory.target')}</th>
              <th scope="col">{label('ui.agentHistory.right')}</th>
              <th scope="col">{label('ui.agentHistory.result')}</th>
            </tr>
          </thead>
          <tbody>
            {rows.map(row => (
              <tr key={row.key}>
                <th scope="row">{row.when}</th>
                <td>{row.action}</td>
                <td>{row.target}</td>
                <td>{row.right}</td>
                <td className={row.outcome}>{row.result}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    ) : null}
    {page ? (
      <p className="pages">
        <button type="button" className="secondary small" aria-disabled={!newer} onClick={() => newer?.()}>{label('ui.agentHistory.newer')}</button>
        <output>{page}</output>
        <button type="button" className="secondary small" aria-disabled={!older} onClick={() => older?.()}>{label('ui.agentHistory.older')}</button>
      </p>
    ) : null}
    {rows ? <p className="hint">{label('ui.agentHistory.hint')}</p> : null}
  </section>
);
