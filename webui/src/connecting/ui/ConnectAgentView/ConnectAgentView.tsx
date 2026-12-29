// The page « Connecter un agent » (A6.5): what the person gives the agent that asks, or what there is to read instead.
import type { ConnectAgentViewModel } from '../useConnectAgentViewModel/useConnectAgentViewModel';
import { RightsForm } from '../RightsForm/RightsForm';
import './ConnectAgentView.css';

export type ConnectAgentViewProps = { viewModel: ConnectAgentViewModel };

export const ConnectAgentView = ({ viewModel: { label, form, said, goOn, refusal } }: ConnectAgentViewProps) => (
  <section id="connect-agent" aria-labelledby="connect-agent-title">
    <h2 id="connect-agent-title">{said?.title ?? label('ui.connectAgent.title')}</h2>
    {said ? <p className="lead" role="status">{said.text}</p> : null}
    {goOn ? <button type="button" className="primary" disabled={goOn.busy} onClick={goOn.go}>{goOn.text}</button> : null}
    {form ? <RightsForm label={label} form={form} /> : null}
    {refusal ? <p className="refusal" role="alert">{refusal}</p> : null}
  </section>
);
