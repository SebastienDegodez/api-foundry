import type { ClosedApiClaimsViewModel } from '../useClosedApiClaimsViewModel/useClosedApiClaimsViewModel';
import '../ApiClaimView/ApiClaimView.css';

export type ClosedApiClaimsViewProps = { viewModel: ClosedApiClaimsViewModel };

// « Demande close : espace archivé » (A2.2), then the space, who claimed the API and when. Its look is that of the claim.
export const ClosedApiClaimsView = ({ viewModel: { state, rows } }: ClosedApiClaimsViewProps) => rows.length > 0 && (
  <section className="api-claim" aria-labelledby="closed-api-claims-title">
    <h3 id="closed-api-claims-title">{state}</h3>
    {rows.map(({ space, text }) => <p key={space}>{text}</p>)}
  </section>
);
