// The assignments of the APIs in the Administration (A4.1): « API sans propriétaire » first, then those assigned to a space, the form
// that assigns or transfers one, with the partners to read before it changes hands, then the journal.
import type { ApiAssignmentsPanel } from '../useApiAssignmentsViewModel/useApiAssignmentsViewModel';
import { AssignmentConfirmation } from './AssignmentConfirmation/AssignmentConfirmation';
import './ApiAssignments.css';

export type ApiAssignmentsProps = { panel: ApiAssignmentsPanel };

export const ApiAssignments = ({ panel }: ApiAssignmentsProps) => {
  const { label, nodeOf, ownerless, assigned, form, journal } = panel;
  return (
    <section className="card api-assignments" aria-labelledby="api-assignments-title">
      <h3 id="api-assignments-title" tabIndex={-1} ref={nodeOf('title')}>{label('ui.admin.apis.title')}</h3>
      <p className="hint">{label('ui.admin.apis.intro')}</p>
      {panel.refusal ? <p className="refusal" role="alert">{panel.refusal}</p> : null}
      <output className="said">{panel.said}</output>
      {ownerless ? (
        <>
          <h4 id="api-assignments-ownerless">{label('ui.admin.apis.ownerless')}</h4>
          <p id="api-assignments-ownerless-hint" className="hint">{label(ownerless.length > 0 ? 'ui.admin.apis.ownerless.hint' : 'ui.admin.apis.ownerless.none')}</p>
          {ownerless.length > 0 ? (
            <ul className="apis" aria-labelledby="api-assignments-ownerless" aria-describedby="api-assignments-ownerless-hint">
              {ownerless.map(({ api, choose }, index) => (
                <li key={api}>
                  <span id={`api-ownerless-${index}`} className="named">{api}</span>
                  <button type="button" className="secondary small" aria-describedby={`api-ownerless-${index}`} onClick={choose}>{label('ui.admin.apis.assign')}</button>
                </li>
              ))}
            </ul>
          ) : null}
          <form aria-labelledby="api-assignment-title" noValidate onSubmit={form.submit}>
            <h4 id="api-assignment-title">{label('ui.admin.apis.form.title')}</h4>
            <label>
              {label('ui.admin.apis.field.api')}
              <select ref={nodeOf('api')} value={form.api} onChange={event => form.chooseApi(event.target.value)}
                aria-describedby={form.refusal ? 'api-assignment-refusal' : undefined} aria-invalid={form.refusal ? true : undefined}>
                <option value="">{label('ui.admin.apis.field.choose')}</option>
                {form.apis.map(({ value, text }) => <option key={value} value={value}>{text}</option>)}
              </select>
            </label>
            <label>
              {label('ui.admin.apis.field.space')}
              <select ref={nodeOf('space')} value={form.space} onChange={event => form.chooseSpace(event.target.value)}>
                <option value="">{label('ui.admin.apis.field.choose')}</option>
                {form.spaces.map(({ id, text }) => <option key={id} value={id}>{text}</option>)}
              </select>
            </label>
            <button type="submit" className="primary small" disabled={!form.ready}>{form.go}</button>
            <p className="hint">{label('ui.admin.apis.form.hint')}</p>
            {form.refusal ? <p id="api-assignment-refusal" className="refusal" role="alert">{form.refusal}</p> : null}
            {form.confirmation ? <AssignmentConfirmation id="api-assignment" confirmation={form.confirmation} label={label} nodeOf={nodeOf} /> : null}
          </form>
        </>
      ) : null}
      {assigned.length > 0 ? (
        <>
          <h4 id="api-assignments-assigned">{label('ui.admin.apis.assigned')}</h4>
          <ul className="apis" aria-labelledby="api-assignments-assigned">
            {assigned.map(({ api, space, gone, transfer, withdraw }, index) => (
              <li key={api}>
                <span className="named"><span id={`api-assigned-${index}`}>{api}</span><span className="owner"> · {space}{gone ? ` · ${gone}` : null}</span></span>
                {transfer ? (
                  <button type="button" className="secondary small" aria-describedby={`api-assigned-${index}`} onClick={transfer}>{label('ui.admin.apis.transfer')}</button>
                ) : null}
                <button type="button" className="secondary small" aria-describedby={`api-assigned-${index}`} ref={nodeOf(`withdraw:${api}`)}
                  onClick={withdraw}>{label('ui.admin.apis.withdraw')}</button>
              </li>
            ))}
          </ul>
          {panel.withdrawal ? <AssignmentConfirmation id="api-withdrawal" confirmation={panel.withdrawal} label={label} nodeOf={nodeOf} /> : null}
        </>
      ) : null}
      {journal.length > 0 ? (
        <>
          <h4 id="api-assignments-journal">{label('ui.admin.apis.journal')}</h4>
          <ul className="journal" aria-labelledby="api-assignments-journal">
            {journal.map(({ key, what, trace }) => <li key={key}>{what} <span className="trace">{trace}</span></li>)}
          </ul>
        </>
      ) : null}
    </section>
  );
};
