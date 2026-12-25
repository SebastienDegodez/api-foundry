import { ConfirmationWindow } from '../../../shared/ConfirmationWindow/ConfirmationWindow';
import type { Label } from '../../../shared/kernel/labels';
import { TokenTable } from '../../../shared/TokenTable/TokenTable';
import type { TokensViewModel } from '../useTokensViewModel/useTokensViewModel';
import './TokenList.css';

export type TokenListProps = { label: Label; list: NonNullable<TokensViewModel['list']> };

// The tokens of the person: what each is for, its last day, its last use and its revocation, never the token; then when their groups
// were last read.
export const TokenList = ({ label, list: { rows, groupsRead, revocation } }: TokenListProps) => (
  <section className="card token-list" aria-labelledby="tokens-list-title">
    <h3 id="tokens-list-title" tabIndex={-1} ref={revocation.titleNode}>{label('ui.tokens.list')}</h3>
    {rows.length === 0 ? <p>{label('ui.tokens.none')}</p> : (
      <>
        <TokenTable label={label} labelledBy="tokens-list-title" rows={rows} shows={{ person: false, space: true }} revocation={revocation} />
        <p className="hint">{label('ui.tokens.asleep.mine')}</p>
        <p className="hint">{label('ui.tokens.lastUse.hint')}</p>
      </>
    )}
    <output>{revocation.said}</output>
    {groupsRead ? <p className="hint">{groupsRead}</p> : null}
    {revocation.confirmation ? <ConfirmationWindow confirmation={revocation.confirmation} /> : null}
  </section>
);
