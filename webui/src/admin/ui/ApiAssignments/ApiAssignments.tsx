// The assignments of the APIs in the Administration (A4.1): « API sans propriétaire » first, then those assigned to a space, the form
// that assigns or transfers one, with the partners to read before it changes hands, then the journal.
import type { ApiAssignmentsPanel } from '../useApiAssignmentsViewModel/useApiAssignmentsViewModel';
import { AssignedApis } from './AssignedApis/AssignedApis';
import { AssignmentForm } from './AssignmentForm/AssignmentForm';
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
          <AssignmentForm label={label} nodeOf={nodeOf} form={form} />
        </>
      ) : null}
      {assigned.length > 0 ? <AssignedApis label={label} nodeOf={nodeOf} assigned={assigned} withdrawal={panel.withdrawal} /> : null}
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
