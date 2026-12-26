import type { ReactNode } from 'react';
import { ConfirmationWindow } from '../ConfirmationWindow/ConfirmationWindow';
import type { Label } from '../kernel/labels';
import { TokenTable } from '../TokenTable/TokenTable';
import type { IssuedTokensViewModel } from '../useIssuedTokens/useIssuedTokens';
import './IssuedTokens.css';

export type IssuedTokensProps = {
  label: Label;
  tokens: IssuedTokensViewModel;
  // « space »: those of one team space, whose column says nothing more; « instance »: all of them.
  of: 'space' | 'instance';
  // What the administrator decides for all of them, before the list.
  children?: ReactNode;
};

// The personal tokens an administrator looks after (A6.4): whose each is, its last use, and its revocation, confirmed in a window.
export const IssuedTokens = ({ label, tokens: { rows, refusal, revocation }, of, children }: IssuedTokensProps) => (
  <section className="card issued-tokens" aria-labelledby={`${of}-tokens-title`}>
    <h3 id={`${of}-tokens-title`} tabIndex={-1} ref={revocation.titleNode}>{label(`ui.tokens.of.${of}.title`)}</h3>
    <p className="hint">{label(`ui.tokens.of.${of}.intro`)}</p>
    {children}
    {rows?.length === 0 ? <p className="empty">{label(`ui.tokens.of.${of}.none`)}</p> : null}
    {rows?.length ? (
      <>
        <TokenTable label={label} labelledBy={`${of}-tokens-title`} rows={rows} shows={{ person: true, space: of === 'instance' }} revocation={revocation} />
        <p className="hint">{label('ui.tokens.asleep.theirs')}</p>
        <p className="hint">{label('ui.tokens.lastUse.hint')}</p>
      </>
    ) : null}
    <output>{revocation.said}</output>
    {refusal ? <p className="refusal" role="alert">{refusal}</p> : null}
    {revocation.confirmation ? <ConfirmationWindow confirmation={revocation.confirmation} /> : null}
  </section>
);
