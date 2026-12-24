import type { RightsViewModel } from '../useRightsViewModel/useRightsViewModel';
import './RolePermissions.css';

export type RolePermissionsProps = Pick<RightsViewModel, 'label' | 'roles' | 'permissions'>;

// What each role allows in the space.
export const RolePermissions = ({ label, roles, permissions }: RolePermissionsProps) => (
  <section className="card" aria-labelledby="rights-permissions-title">
    <h3 id="rights-permissions-title">{label('ui.rights.permissions.title')}</h3>
    <p className="hint">{label('ui.rights.permissions.intro')}</p>
    <div className="scroll">
      <table className="role-permissions" aria-labelledby="rights-permissions-title">
        <thead>
          <tr>
            <th scope="col">{label('ui.rights.action')}</th>
            {roles.map(role => <th key={role.value} scope="col">{role.text}</th>)}
          </tr>
        </thead>
        <tbody>
          {permissions.map(row => (
            <tr key={row.key}>
              <th scope="row">{row.action}</th>
              {row.allowed.map(cell => <td key={cell.role} className={cell.yes ? 'yes' : 'no'}>{cell.text}</td>)}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  </section>
);
