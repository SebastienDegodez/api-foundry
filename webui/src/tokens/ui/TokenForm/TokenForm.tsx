import type { TokenPermission } from '../../../shared/kernel/foundry';
import type { Label } from '../../../shared/kernel/labels';
import type { TokenForm as Form } from '../useTokensViewModel/useTokensViewModel';
import './TokenForm.css';

export type TokenFormProps = { label: Label; form: Form };

// Creates a token: its name, its one team space, the most it allows and how long it lasts.
export const TokenForm = ({ label, form }: TokenFormProps) => (
  <form className="card token-form" aria-labelledby="tokens-create-title" noValidate onSubmit={form.create}>
    <h3 id="tokens-create-title" tabIndex={-1} ref={form.titleNode}>{label('ui.tokens.create')}</h3>
    <div className="fields">
      <label className="name">
        {label('ui.tokens.name')}
        <input type="text" value={form.name} onChange={event => form.writeName(event.target.value)}
          placeholder={label('ui.tokens.name.example')} autoComplete="off" />
      </label>
      <label>
        {label('ui.tokens.space')}
        <select className="foundry-select" value={form.space} onChange={event => form.chooseSpace(event.target.value)}>
          {form.spaces.map(({ id, text }) => <option key={id} value={id}>{text}</option>)}
        </select>
      </label>
      <label>
        {label('ui.tokens.permission')}
        <select className="foundry-select" value={form.permission}
          aria-describedby={form.warning ? 'token-permission-hint token-permission-warning' : 'token-permission-hint'}
          onChange={event => form.choosePermission(event.target.value as TokenPermission)}>
          {form.permissions.map(({ value, text }) => <option key={value} value={value}>{text}</option>)}
        </select>
      </label>
      <label>
        {label('ui.tokens.duration')}
        <select className="foundry-select" value={form.days} aria-describedby="token-duration-hint" onChange={event => form.chooseDays(Number(event.target.value))}>
          {form.durations.map(({ value, text }) => <option key={value} value={value}>{text}</option>)}
        </select>
      </label>
      <button type="submit" className="primary" disabled={!form.ready}>{label('ui.tokens.submit')}</button>
    </div>
    <p id="token-permission-hint" className="hint">{form.permissionHint}</p>
    {form.warning ? <p id="token-permission-warning" className="warning"><strong>{form.warning.title}</strong> {form.warning.text}</p> : null}
    <p id="token-duration-hint" className="hint">{form.durationHint}</p>
    {form.refusal ? <p className="refusal" role="alert">{form.refusal}</p> : null}
  </form>
);
