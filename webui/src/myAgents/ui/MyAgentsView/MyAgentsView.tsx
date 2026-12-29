// The page « Mes agents » (A6.10): those that wait, then each agent connected with what it may do, and what no agent does.
import { ConfirmationWindow } from '../../../shared/ConfirmationWindow/ConfirmationWindow';
import { AgentCard } from '../AgentCard/AgentCard';
import type { MyAgentsViewModel } from '../useMyAgentsViewModel/useMyAgentsViewModel';
import './MyAgentsView.css';

export type MyAgentsViewProps = { viewModel: MyAgentsViewModel };

export const MyAgentsView = ({ viewModel }: MyAgentsViewProps) => {
  const { label, waiting, rows, said, disconnection } = viewModel;
  return (
    <section id="my-agents" aria-labelledby="my-agents-title">
      <h2 id="my-agents-title">{label('ui.myAgents.title')}</h2>
      <p className="lead">{label('ui.myAgents.intro')}</p>
      {waiting ? (
        <p className="card waiting">
          {waiting.text}
          <button type="button" className="secondary small" onClick={waiting.answer}>{label('ui.myAgents.waiting.answer')}</button>
        </p>
      ) : null}
      <h3 id="my-agents-list-title" tabIndex={-1} ref={disconnection.titleNode}>{label('ui.myAgents.list')}</h3>
      <output>{said}</output>
      {rows?.length === 0 ? <p className="card">{label('ui.myAgents.none')}</p> : null}
      {rows?.map(row => <AgentCard key={row.id} viewModel={viewModel} row={row} />)}
      {rows?.length ? (
        <p className="hint"><strong>{label('ui.connectAgent.locked')}</strong> {label('ui.connectAgent.locked.text')} {label('ui.myAgents.activity.hint')}</p>
      ) : null}
      {disconnection.confirmation ? <ConfirmationWindow confirmation={disconnection.confirmation} /> : null}
    </section>
  );
};
