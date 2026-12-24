import type { SpaceRole } from '../../../shared/kernel/foundry';
import type { RightsViewModel } from '../useRightsViewModel/useRightsViewModel';
import './RoleForm.css';

export type RoleFormProps = Pick<RightsViewModel, 'label' | 'roles'> & { form: NonNullable<RightsViewModel['form']> };

// Gives a role to a group, named as the identity provider names it, or to a person by their e-mail address.
export const RoleForm = ({ label, roles, form }: RoleFormProps) => (
  <form className="role-form" onSubmit={form.give} noValidate aria-label={label('ui.rights.give')}>
    <label className="who">
      {label('ui.rights.who')}
      <input type="text" value={form.who} onChange={event => form.writeWho(event.target.value)}
        placeholder={label('ui.rights.whoExample')} spellCheck={false} autoComplete="off" />
    </label>
    <label>
      {label('ui.rights.role')}
      <select className="foundry-select" value={form.role} onChange={event => form.chooseRole(event.target.value as SpaceRole)}>
        {roles.map(role => <option key={role.value} value={role.value}>{role.text}</option>)}
      </select>
    </label>
    <button type="submit" className="primary" disabled={!form.ready}>{label('ui.rights.give')}</button>
    <p className="hint">{label('ui.rights.verified')}</p>
    {form.refusal ? <p className="refusal" role="alert">{form.refusal}</p> : null}
  </form>
);
