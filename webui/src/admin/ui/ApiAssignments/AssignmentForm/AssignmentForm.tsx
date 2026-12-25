// Assigns an API to a team space or transfers it (A4.1): what follows the API and what does not is read before the choice, then the
// partners it is open to before the decision.
import type { ApiAssignmentsPanel } from '../../useApiAssignmentsViewModel/useApiAssignmentsViewModel';
import { AssignmentConfirmation } from '../AssignmentConfirmation/AssignmentConfirmation';

export type AssignmentFormProps = Pick<ApiAssignmentsPanel, 'label' | 'nodeOf' | 'form'>;

const CONSEQUENCES = ['rights', 'follows', 'repository', 'private'];

export const AssignmentForm = ({ label, nodeOf, form }: AssignmentFormProps) => (
  <form aria-labelledby="api-assignment-title" noValidate onSubmit={form.submit}>
    <h4 id="api-assignment-title">{label('ui.admin.apis.form.title')}</h4>
    <ul className="hint" aria-labelledby="api-assignment-title">
      {CONSEQUENCES.map(one => <li key={one}>{label(`ui.admin.apis.form.${one}`)}</li>)}
    </ul>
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
    {form.refusal ? <p id="api-assignment-refusal" className="refusal" role="alert">{form.refusal}</p> : null}
    {form.confirmation ? <AssignmentConfirmation id="api-assignment" confirmation={form.confirmation} label={label} nodeOf={nodeOf} /> : null}
  </form>
);
