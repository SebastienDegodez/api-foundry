import { AgentAdministration } from '../../../shared/AgentAdministration/AgentAdministration';
import type { Label } from '../../../shared/kernel/labels';
import type { ConnectForm } from '../useConnectAgentViewModel/useConnectAgentViewModel';
import './RightsForm.css';

export type RightsFormProps = { label: Label; form: ConnectForm };

// The agent that asks, the one space it is for, what the person ticks for it, and what no agent does.
export const RightsForm = ({ label, form }: RightsFormProps) => (
  <>
    <p className="lead">{form.intro}</p>
    <form aria-labelledby="connect-agent-title" onSubmit={event => {
      event.preventDefault();
      form.connect();
    }}>
      {form.agents ? (
        <label className="choice">
          {label('ui.connectAgent.agent')}
          <select className="foundry-select" value={form.agents.chosen} onChange={event => form.agents?.choose(event.target.value)}>
            {form.agents.all.map(client => <option key={client} value={client}>{client}</option>)}
          </select>
        </label>
      ) : null}
      <div className="choice">
        <label htmlFor="connect-agent-space">{label('ui.connectAgent.space')}</label>
        <select id="connect-agent-space" className="foundry-select" value={form.space} aria-describedby="connect-agent-space-hint"
          onChange={event => form.chooseSpace(event.target.value)}>
          {form.spaces.map(space => <option key={space} value={space}>{space}</option>)}
        </select>
        <span id="connect-agent-space-hint" className="hint">{label('ui.connectAgent.space.hint')}</span>
      </div>
      <fieldset>
        <legend>{label('ui.connectAgent.work')}</legend>
        {form.rights.map(({ key, text, hint, ticked, closed, tick }) => (
          <div key={key} className="right">
            <input id={`connect-agent-${key}`} type="checkbox" checked={ticked} disabled={closed} aria-describedby={`connect-agent-${key}-hint`}
              onChange={event => tick(event.target.checked)} />
            <label htmlFor={`connect-agent-${key}`}>{text}</label>
            <p id={`connect-agent-${key}-hint`} className="hint">{hint}</p>
          </div>
        ))}
      </fieldset>
      {form.administration ? <AgentAdministration form={form.administration} withNothing /> : null}
      <p className="locked"><strong>{label('ui.connectAgent.locked')}</strong> {label('ui.connectAgent.locked.text')}</p>
      <div className="actions">
        <button type="submit" className="primary" disabled={!form.ready || form.busy}>{form.submit}</button>
        <button type="button" className="secondary" disabled={form.busy} onClick={form.refuse}>{label('ui.connectAgent.refuse')}</button>
      </div>
    </form>
  </>
);
