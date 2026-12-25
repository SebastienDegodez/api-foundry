import type { SpaceRole } from '../../../shared/kernel/foundry';
import type { Label } from '../../../shared/kernel/labels';
import type { JoinRequestsCard as Card } from '../useJoinRequestsViewModel/useJoinRequestsViewModel';
import type { RoleOption } from '../useRightsViewModel/useRightsViewModel';
import './JoinRequestsCard.css';

export type JoinRequestsCardProps = { label: Label; card: Card; roles: RoleOption[] };

// Who asks to join a space the person administers: the role to give, Accept or Refuse.
export const JoinRequestsCard = ({ label, card, roles }: JoinRequestsCardProps) => (
  <section className="card join-requests" aria-labelledby="join-requests-title">
    <h3 id="join-requests-title" tabIndex={-1} ref={card.titleNode}>{label('ui.rights.requests.title')}</h3>
    <p className="hint">{label('ui.rights.requests.intro')}</p>
    {card.empty ? <p className="empty">{card.empty}</p> : null}
    {card.rows.length > 0 ? (
      <div className="scroll">
        <table aria-labelledby="join-requests-title" aria-busy={card.deciding}>
          <thead>
            <tr>
              <th scope="col">{label('ui.rights.kind.person')}</th>
              <th scope="col">{label('ui.rights.space')}</th>
              <th scope="col">{label('ui.rights.requests.at')}</th>
              <th scope="col">{label('ui.rights.role')}</th>
              <th scope="col">{label('ui.rights.action')}</th>
            </tr>
          </thead>
          <tbody>
            {card.rows.map(row => (
              <tr key={row.id}>
                <th scope="row">{row.person}<span className="detail">{row.address}</span></th>
                <td>{row.space}{row.alone ? <span className="detail">{row.alone}</span> : null}</td>
                <td>{row.asked}</td>
                <td>
                  <select className="foundry-select" aria-label={row.roleLabel} value={row.role} disabled={card.deciding}
                    onChange={event => row.chooseRole(event.target.value as SpaceRole)}>
                    {roles.map(({ value, text }) => <option key={value} value={value}>{text}</option>)}
                  </select>
                </td>
                <td>
                  <div className="answers">
                    <button type="button" className="primary small" aria-label={row.acceptLabel} disabled={card.deciding} onClick={row.accept}>{label('ui.rights.requests.accept')}</button>
                    <button type="button" className="secondary small" aria-label={row.refuseLabel} disabled={card.deciding} onClick={row.refuse}>{label('ui.rights.requests.refuse')}</button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    ) : null}
    <output>{card.said}</output>
    {card.refusal ? <p className="refusal" role="alert">{card.refusal}</p> : null}
  </section>
);
