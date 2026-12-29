import { useId } from 'react';
import type { AdministrationForm } from '../useAgentAdministration/useAgentAdministration';
import './AgentAdministration.css';

export type AgentAdministrationProps = { form: AdministrationForm; withNothing?: boolean };

// What an agent administers (A6.8): one API or the roles of the space, never both, and for how long.
export const AgentAdministration = ({ form, withNothing = false }: AgentAdministrationProps) => {
  const { label, charges, nothing, api, apis, chooseApi, days, durations, chooseDays } = form;
  const id = useId();
  return (
    <fieldset className="agent-administration" aria-describedby={`${id}-intro`}>
      <legend>{label('ui.agentAdministration.title')}</legend>
      <p className="hint" id={`${id}-intro`}>{label('ui.agentAdministration.intro')}</p>
      {withNothing ? (
        <div className="charge">
          <input id={`${id}-nothing`} type="radio" name={id} checked={nothing.chosen} onChange={nothing.choose} />
          <label htmlFor={`${id}-nothing`}>{nothing.text}</label>
        </div>
      ) : null}
      {charges.map(({ key, text, hint, chosen, choose }) => (
        <div key={key} className="charge">
          <input id={`${id}-${key}`} type="radio" name={id} checked={chosen} aria-describedby={`${id}-${key}-hint`} onChange={choose} />
          <label htmlFor={`${id}-${key}`}>{text}</label>
          <p id={`${id}-${key}-hint`} className="hint">{hint}</p>
          {chosen ? (
            <div className="limits">
              {key === 'api' ? (
                <label>
                  {label('ui.agentAdministration.which')}
                  <select className="foundry-select" value={api} onChange={event => chooseApi(event.target.value)}>
                    {apis.map(name => <option key={name} value={name}>{name}</option>)}
                  </select>
                </label>
              ) : null}
              <label>
                {label('ui.agentAdministration.for')}
                <select className="foundry-select" value={days} onChange={event => chooseDays(Number(event.target.value))}>
                  {durations.map(({ value, text: duration }) => <option key={value} value={value}>{duration}</option>)}
                </select>
              </label>
            </div>
          ) : null}
        </div>
      ))}
    </fieldset>
  );
};
