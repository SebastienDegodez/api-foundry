import type { Label } from '../../../shared/kernel/labels';
import type { CreatedToken as Created } from '../useTokensViewModel/useTokensViewModel';
import './CreatedToken.css';

export type CreatedTokenProps = { label: Label; created: Created };

// The token itself, the only time it is shown: a text to select or to copy, never a field the browser could remember.
export const CreatedToken = ({ label, created }: CreatedTokenProps) => (
  <section className="card created-token" aria-labelledby="tokens-created-title">
    <h3 id="tokens-created-title" tabIndex={-1} ref={created.titleNode}>{created.title}</h3>
    <p>{label('ui.tokens.created.once')}</p>
    <p className="token"><code>{created.token}</code></p>
    <div className="actions">
      <button type="button" className="primary" onClick={created.copy}>{label('ui.tokens.copy')}</button>
      <button type="button" className="secondary" onClick={created.close}>{label('ui.tokens.close')}</button>
      <p role="status">{created.said}</p>
    </div>
    <p className="hint">{label('ui.tokens.created.use')}</p>
  </section>
);
