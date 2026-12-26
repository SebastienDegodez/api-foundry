import type { ApiClaimViewModel } from '../useApiClaimViewModel/useApiClaimViewModel';
import './ApiClaimView.css';

export type ApiClaimViewProps = { viewModel: ApiClaimViewModel };

// The claim of an API by the team space of the person (A4.4, A4.9): how the last one stands, then the one thing they may do.
export const ApiClaimView = ({ viewModel: { label, card } }: ApiClaimViewProps) => card && (
  <section className="api-claim" aria-labelledby="api-claim-title">
    <h3 id="api-claim-title" tabIndex={-1} ref={card.titleNode}>{label('ui.claim.title')}</h3>
    {card.claim ? (
      <p id="api-claim-state" className="state">{card.claim.state}{card.claim.detail ? <span className="detail">{card.claim.detail}</span> : null}</p>
    ) : null}
    {card.hint ? <p className="hint">{card.hint}</p> : null}
    {card.action ? (
      <button type="button" className={`${card.action.primary ? 'primary' : 'secondary'} small`} disabled={card.busy} ref={card.action.node}
        aria-describedby={card.claim ? 'api-claim-state' : undefined} onClick={card.action.act}>{card.action.text}</button>
    ) : null}
    <output>{card.said}</output>
    {card.refusal ? <p className="refusal" role="alert">{card.refusal}</p> : null}
  </section>
);
