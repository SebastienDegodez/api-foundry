// The claims on the APIs without owner in the Administration (A4.5): which space wants which API, who asked and when, each to validate or to
// refuse, with the partners to read before an API open to them is given; then whether another team may validate (A4.7), its children. Its look is
// that of the assignments, under it.
import type { ReactNode } from 'react';
import { AssignmentConfirmation } from '../ApiAssignments/AssignmentConfirmation/AssignmentConfirmation';
import type { ApiClaimsPanel } from '../useApiClaimsViewModel/useApiClaimsViewModel';
import '../ApiAssignments/ApiAssignments.css';

export type ApiClaimsProps = { panel: ApiClaimsPanel; children?: ReactNode };

export const ApiClaims = ({ panel, children }: ApiClaimsProps) => {
  const { label, nodeOf, rows, deciding } = panel;
  return (
    <section className="card api-claims" aria-labelledby="api-claims-title">
      <h3 id="api-claims-title" tabIndex={-1} ref={nodeOf('title')}>{label('ui.admin.claims.title')}</h3>
      <p className="hint">{label('ui.admin.claims.intro')}</p>
      {panel.refusal ? <p className="refusal" role="alert">{panel.refusal}</p> : null}
      <output className="said">{panel.said}</output>
      {panel.empty ? <p className="hint">{panel.empty}</p> : null}
      {rows.length > 0 ? (
        <ul className="apis" aria-labelledby="api-claims-title" aria-busy={deciding}>
          {rows.map(row => (
            <li key={row.id}>
              <span className="named">{row.what} <span className="owner">· {row.asked}</span></span>
              <button type="button" className="primary small" aria-label={row.validateLabel} disabled={deciding} ref={nodeOf(`validate:${row.id}`)}
                onClick={row.validate}>{label('ui.admin.claims.validate')}</button>
              <button type="button" className="secondary small" aria-label={row.refuseLabel} disabled={deciding} onClick={row.refuse}>{label('ui.admin.claims.refuse')}</button>
            </li>
          ))}
        </ul>
      ) : null}
      {panel.confirmation ? <AssignmentConfirmation id="api-claim-validation" confirmation={panel.confirmation} label={label} nodeOf={nodeOf} /> : null}
      {children}
    </section>
  );
};
