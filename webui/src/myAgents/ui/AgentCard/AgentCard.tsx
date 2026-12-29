import { AgentHistory } from '../../../shared/AgentHistory/AgentHistory';
import type { AgentRow } from '../../application/myAgents';
import type { MyAgentsViewModel } from '../useMyAgentsViewModel/useMyAgentsViewModel';
import './AgentCard.css';

export type AgentCardProps = { viewModel: MyAgentsViewModel; row: AgentRow };

// One agent: its space, its last activity, its two rights, and its end. To read is what being connected gives: only the end takes it back.
export const AgentCard = ({ viewModel: { label, change, changing, refusalOf, disconnection, history }, row }: AgentCardProps) => {
  const title = `agent-${row.id}`;
  const calls = `${title}-calls`;
  const refusal = refusalOf(row.id);
  return (
    <article className="card agent-card" aria-labelledby={title}>
      <header>
        <div>
          <h4 id={title}>{row.name}</h4>
          <p>{row.given}</p>
          <p>{row.activity}</p>
        </div>
        <div className="buttons">
          <button type="button" className="secondary small" aria-expanded={history.openOf === row.id} aria-controls={history.openOf === row.id ? calls : undefined}
            aria-label={row.history} onClick={() => history.toggle(row)}>{label('ui.agentHistory.open')}</button>
          <button type="button" className="secondary small" ref={disconnection.buttonNode(row.id)} aria-label={row.revoke}
            onClick={() => disconnection.ask(row)}>{label('ui.myAgents.disconnect')}</button>
        </div>
      </header>
      <table aria-label={label('ui.myAgents.rights', row.name)}>
        <thead>
          <tr>
            <th scope="col">{label('ui.myAgents.right')}</th>
            <th scope="col">{label('ui.myAgents.state')}</th>
            <th scope="col">{label('ui.myAgents.decision')}</th>
          </tr>
        </thead>
        <tbody>
          <tr>
            <th scope="row">{label('ui.connectAgent.read')}</th>
            <td>{label('ui.myAgents.held')}</td>
            <td>{label('ui.myAgents.whileConnected')}</td>
          </tr>
          <tr>
            <th scope="row">{label('ui.connectAgent.propose')}</th>
            <td>{row.proposes}</td>
            <td>
              <button type="button" className="secondary small" aria-disabled={changing} aria-label={row.changeTitle} onClick={() => change(row)}>{row.change}</button>
            </td>
          </tr>
        </tbody>
      </table>
      {refusal ? <p className="refusal" role="alert">{refusal}</p> : null}
      {history.openOf === row.id ? <AgentHistory history={history} id={calls} /> : null}
    </article>
  );
};
