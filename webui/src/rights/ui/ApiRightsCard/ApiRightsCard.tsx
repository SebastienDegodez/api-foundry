import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import type { ApiRight } from '../../../shared/kernel/foundry';
import type { Label } from '../../../shared/kernel/labels';
import type { ApiRightsCard as Card } from '../useApiRightsViewModel/useApiRightsViewModel';
import './ApiRightsCard.css';

export type ApiRightsCardProps = { label: Label; card: Card };

// The rights on one API of the space: who has which and why, then the form that adds an exception for this API alone.
export const ApiRightsCard = ({ label, card }: ApiRightsCardProps) => (
  <section className="card api-rights" aria-labelledby="rights-on-api-title">
    <div className="heading">
      <h3 id="rights-on-api-title">{card.title}</h3>
      {card.apis ? (
        <label>
          {label('ui.rights.api')}
          <select className="foundry-select" value={card.apis.chosen} onChange={event => card.apis?.choose(event.target.value)}>
            {card.apis.all.map(api => <option key={api}>{api}</option>)}
          </select>
        </label>
      ) : null}
    </div>
    <p className="hint">{label('ui.rights.onApi.intro')}</p>
    {card.empty ? <p className="empty">{card.empty}</p> : null}
    {card.rows ? (
      <div className="scroll">
        <table aria-labelledby="rights-on-api-title" aria-busy={card.deciding}>
          <thead>
            <tr>
              <th scope="col">{label('ui.rights.holder')}</th>
              <th scope="col">{label('ui.rights.roleInSpace')}</th>
              <th scope="col">{label('ui.rights.rightOnApi')}</th>
              <th scope="col">{label('ui.rights.why')}</th>
              <th scope="col">{label('ui.rights.action')}</th>
            </tr>
          </thead>
          <tbody>
            {card.rows.map(row => (
              <tr key={row.key}>
                <th scope="row">{row.holder.name}</th>
                <td>
                  {row.role}
                  {row.withoutRole ? <span className="detail">{label('ui.rights.withoutRole')}</span> : null}
                </td>
                <td><span className={row.exceptional ? 'right exceptional' : 'right'}>{row.right}</span></td>
                <td>{row.why}</td>
                <td>
                  {row.given ? (
                    <ChangeButton className="secondary small" aria-label={row.withdrawLabel} disabled={card.deciding}
                      onClick={row.withdraw}>{label('ui.rights.withdraw')}</ChangeButton>
                  ) : null}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    ) : null}
    {card.form ? (
      <form onSubmit={card.form.give} noValidate aria-label={label('ui.rights.addException')}>
        <label className="who">
          {label('ui.rights.who')}
          <input type="text" value={card.form.who} onChange={event => card.form?.writeWho(event.target.value)}
            placeholder={label('ui.rights.whoExample')} spellCheck={false} autoComplete="off" />
        </label>
        <label>
          {label('ui.rights.rightOnApi')}
          <select className="foundry-select" value={card.form.right} onChange={event => card.form?.chooseRight(event.target.value as ApiRight)}>
            {card.rights.map(right => <option key={right.value} value={right.value}>{right.text}</option>)}
          </select>
        </label>
        <button type="submit" className="primary" disabled={!card.form.ready}>{label('ui.rights.addException')}</button>
      </form>
    ) : null}
    {card.refusal ? <p className="refusal" role="alert">{card.refusal}</p> : null}
    {card.lost.length > 0 ? (
      <>
        <h4 id="rights-lost-title">{label('ui.rights.lost.title')}</h4>
        <ul aria-labelledby="rights-lost-title">
          {card.lost.map(row => (
            <li key={row.key}>
              {row.what}
              <ChangeButton className="secondary small" aria-label={row.withdrawLabel} disabled={card.deciding}
                onClick={row.withdraw}>{label('ui.rights.withdraw')}</ChangeButton>
            </li>
          ))}
        </ul>
      </>
    ) : null}
  </section>
);
