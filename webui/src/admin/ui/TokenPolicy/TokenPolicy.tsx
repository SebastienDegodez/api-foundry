// What the instance allows its personal tokens (A6.2), in the zone « Jetons personnels » of the Administration: whether they are
// open, their longest duration and the permissions allowed, then who decided what. Every expression is a field of the ViewModel.
import { ConfirmationWindow } from '../../../shared/ConfirmationWindow/ConfirmationWindow';
import type { TokenPermission } from '../../../shared/kernel/foundry';
import type { TokenPolicyViewModel } from '../useTokenPolicyViewModel/useTokenPolicyViewModel';
import './TokenPolicy.css';

export type TokenPolicyProps = { policy: TokenPolicyViewModel };

export const TokenPolicy = ({ policy: { label, nodeOf, form, journal, ...vm } }: TokenPolicyProps) => (
  <div className="token-policy" role="group" aria-labelledby="token-policy-title">
    <h4 id="token-policy-title" tabIndex={-1} ref={nodeOf('title')}>{label('ui.tokens.policy.title')}</h4>
    {vm.refusal ? <p className="refusal" role="alert">{vm.refusal}</p> : null}
    <output className="said">{vm.said}</output>
    {form ? (
      <>
        <p className="state">
          <span>{form.state}</span>
          <button type="button" className="secondary small" ref={nodeOf('toggle')} aria-disabled={form.deciding} onClick={form.toggle.act}>{form.toggle.text}</button>
        </p>
        <form aria-labelledby="token-policy-title" noValidate onSubmit={form.save}>
          <div className="field">
            <label htmlFor="token-policy-days">{label('ui.tokens.policy.days')}</label>
            <input id="token-policy-days" type="number" min={1} max={90} value={form.days} onChange={event => form.typeDays(event.target.value)}
              aria-describedby={form.daysRefused ? 'token-policy-days-hint token-policy-refusal' : 'token-policy-days-hint'} aria-invalid={form.daysRefused || undefined} />
            <p id="token-policy-days-hint" className="hint">{label('ui.tokens.policy.days.hint')}</p>
          </div>
          <div className="field">
            <label htmlFor="token-policy-strongest">{label('ui.tokens.policy.strongest')}</label>
            <select id="token-policy-strongest" className="foundry-select" value={form.strongest} aria-describedby="token-policy-strongest-hint"
              onChange={event => form.chooseStrongest(event.target.value as TokenPermission)}>
              {form.permissions.map(({ value, text }) => <option key={value} value={value}>{text}</option>)}
            </select>
            <p id="token-policy-strongest-hint" className="hint">{label('ui.tokens.policy.strongest.hint')}</p>
          </div>
          {form.refusal ? <p id="token-policy-refusal" className="refusal" role="alert">{form.refusal}</p> : null}
          <button type="submit" className="primary small" disabled={!form.ready} aria-disabled={form.deciding}>{label('ui.tokens.policy.save')}</button>
        </form>
      </>
    ) : null}
    {journal.length > 0 ? (
      <>
        <h5 id="token-policy-journal">{label('ui.tokens.policy.journal')}</h5>
        <ul className="journal" aria-labelledby="token-policy-journal">
          {journal.map(({ key, what, trace }) => <li key={key}>{what} <span className="trace">{trace}</span></li>)}
        </ul>
      </>
    ) : null}
    {vm.confirmation ? <ConfirmationWindow confirmation={vm.confirmation} /> : null}
  </div>
);
