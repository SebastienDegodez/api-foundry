import { AgentHistory } from '../../../shared/AgentHistory/AgentHistory';
import { ConfirmationWindow } from '../../../shared/ConfirmationWindow/ConfirmationWindow';
import type { InstanceAgentsViewModel } from '../useInstanceAgentsViewModel/useInstanceAgentsViewModel';
import './InstanceAgents.css';

export type InstanceAgentsProps = { agents: InstanceAgentsViewModel };

// The agents connected to the instance (A6.10): whose each is, what it may do, its last activity, and its end, confirmed in a window.
export const InstanceAgents = ({ agents: { label, rows, refusal, disconnection, history } }: InstanceAgentsProps) => (
  <section className="card instance-agents" aria-labelledby="instance-agents-title">
    <h3 id="instance-agents-title" tabIndex={-1} ref={disconnection.titleNode}>{label('ui.instanceAgents.title')}</h3>
    <p className="hint">{label('ui.instanceAgents.intro')}</p>
    {rows?.length === 0 ? <p className="hint">{label('ui.instanceAgents.none')}</p> : null}
    {rows?.length ? (
      <div className="scrolled">
        <table aria-labelledby="instance-agents-title">
          <thead>
            <tr>
              <th scope="col">{label('ui.connectAgent.agent')}</th>
              <th scope="col">{label('ui.tokens.person')}</th>
              <th scope="col">{label('ui.connectAgent.space')}</th>
              <th scope="col">{label('ui.myAgents.right')}</th>
              <th scope="col">{label('ui.myAgents.activity')}</th>
              <th scope="col">{label('ui.myAgents.decision')}</th>
            </tr>
          </thead>
          <tbody>
            {rows.map(row => (
              <tr key={row.id}>
                <th scope="row">{row.name}</th>
                <td>{row.person}</td>
                <td>{row.space}</td>
                <td>{row.rights}</td>
                <td>{row.activity}</td>
                <td className="buttons">
                  <button type="button" className="secondary small" aria-expanded={history.openOf === row.id} aria-controls={history.openOf === row.id ? 'instance-agent-calls' : undefined}
                    aria-label={row.history} onClick={() => history.toggle(row)}>{label('ui.agentHistory.open')}</button>
                  <button type="button" className="secondary small" ref={disconnection.buttonNode(row.id)} aria-label={row.revoke ?? undefined}
                    onClick={() => disconnection.ask(row)}>{label('ui.myAgents.disconnect')}</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    ) : null}
    {history.openOf ? (
      <>
        <h4>{history.title}</h4>
        <AgentHistory history={history} id="instance-agent-calls" />
      </>
    ) : null}
    {rows?.length ? <p className="hint">{label('ui.myAgents.activity.hint')}</p> : null}
    <output>{disconnection.said}</output>
    {refusal ? <p className="refusal" role="alert">{refusal}</p> : null}
    {disconnection.confirmation ? <ConfirmationWindow confirmation={disconnection.confirmation} /> : null}
  </section>
);
