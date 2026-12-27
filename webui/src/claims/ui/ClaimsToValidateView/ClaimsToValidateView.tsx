import type { ClaimsToValidateViewModel } from '../useClaimsToValidateViewModel/useClaimsToValidateViewModel';
import './ClaimsToValidateView.css';

export type ClaimsToValidateViewProps = { viewModel: ClaimsToValidateViewModel };

// « À valider » (A4.6), a card like those beside the APIs of the catalogue: the API, the team space and the date of each claim, then the
// button that validates it, or why the person does not.
export const ClaimsToValidateView = ({ viewModel: { label, card } }: ClaimsToValidateViewProps) => card && (
  <section className="claims-to-validate" aria-labelledby="claims-to-validate-title">
    <h3 id="claims-to-validate-title" tabIndex={-1} ref={card.titleNode}>{label('ui.toValidate.title')}</h3>
    {card.rows.length > 0 ? (
      <>
        <p className="hint">{label('ui.toValidate.intro')}</p>
        <ul aria-labelledby="claims-to-validate-title" aria-busy={card.busy}>
          {card.rows.map(row => (
            <li key={row.id}>
              <span className="named">{row.api} <span className="asked">{row.asked}</span></span>
              {row.obstacle ? <span className="obstacle">{row.obstacle}</span> : (
                <button type="button" className="primary small" aria-label={row.validateLabel} disabled={card.busy} onClick={row.validate}>{label('ui.admin.claims.validate')}</button>
              )}
            </li>
          ))}
        </ul>
      </>
    ) : null}
    <output>{card.said}</output>
    {card.refusal ? <p className="refusal" role="alert">{card.refusal}</p> : null}
  </section>
);
