// The APIs assigned to a team space (A4.1), each to transfer or to withdraw; one the catalogue holds no more is only withdrawn.
import type { ApiAssignmentsPanel } from '../../useApiAssignmentsViewModel/useApiAssignmentsViewModel';
import { AssignmentConfirmation } from '../AssignmentConfirmation/AssignmentConfirmation';

export type AssignedApisProps = Pick<ApiAssignmentsPanel, 'label' | 'nodeOf' | 'assigned' | 'withdrawal'>;

export const AssignedApis = ({ label, nodeOf, assigned, withdrawal }: AssignedApisProps) => (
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
    {withdrawal ? <AssignmentConfirmation id="api-withdrawal" confirmation={withdrawal} label={label} nodeOf={nodeOf} /> : null}
  </>
);
