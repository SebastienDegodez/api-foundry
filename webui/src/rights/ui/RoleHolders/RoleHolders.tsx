import { useContext } from 'react';
import { ChangeButton, ReadOnlyReason } from '../../../shared/ChangeButton/ChangeButton';
import type { SpaceRole } from '../../../shared/kernel/foundry';
import type { RightsViewModel } from '../useRightsViewModel/useRightsViewModel';

export type RoleHoldersProps = Pick<RightsViewModel, 'label' | 'roles'> & { holders: NonNullable<RightsViewModel['holders']> };

// Each group and person with a role in the space: their role, changed in place, who gave it, what they were given on single APIs, and its withdrawal.
export const RoleHolders = ({ label, roles, holders }: RoleHoldersProps) => {
  const reason = useContext(ReadOnlyReason);
  return holders.empty ? <p className="empty">{holders.empty}</p> : (
    <div className="scroll">
      <table aria-labelledby="rights-holders-title" aria-busy={holders.deciding}>
        <thead>
          <tr>
            <th scope="col">{label('ui.rights.holder')}</th>
            <th scope="col">{label('ui.rights.kind')}</th>
            <th scope="col">{label('ui.rights.role')}</th>
            <th scope="col">{label('ui.rights.by')}</th>
            <th scope="col">{label('ui.rights.exceptions')}</th>
            <th scope="col">{label('ui.rights.action')}</th>
          </tr>
        </thead>
        <tbody>
          {holders.rows.map(row => (
            <tr key={row.key}>
              <th scope="row">
                {row.holder.name}
                {row.team ? <span className="detail">{label('ui.rights.team')}</span> : null}
              </th>
              <td>{row.kind}</td>
              <td>
                <select className="foundry-select" aria-label={row.roleLabel} value={row.role} disabled={holders.deciding || reason !== null}
                  aria-describedby={reason ?? undefined}
                  onChange={event => row.change(event.target.value as SpaceRole)}>
                  {roles.map(role => <option key={role.value} value={role.value}>{role.text}</option>)}
                </select>
              </td>
              <td>{row.givenBy}</td>
              <td>{row.exceptions.map(exception => <span key={exception} className="exception">{exception}</span>)}</td>
              <td>
                <ChangeButton className="secondary small" aria-label={row.withdrawLabel} disabled={holders.deciding}
                  onClick={row.withdraw}>{label('ui.rights.withdraw')}</ChangeButton>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
};
