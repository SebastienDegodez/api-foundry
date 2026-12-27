// Whether a person of another team may validate a claim (A4.7), under the claims of the Administration: what holds, the button that changes
// it, then who decided what. Every expression is a field of the ViewModel.
import type { OtherTeamValidationViewModel } from '../useOtherTeamValidationViewModel/useOtherTeamValidationViewModel';
import './OtherTeamValidation.css';

export type OtherTeamValidationProps = { others: OtherTeamValidationViewModel };

export const OtherTeamValidation = ({ others: { label, option, deciding, journal, said, refusal } }: OtherTeamValidationProps) => (
  <div className="other-team-validation" role="group" aria-labelledby="other-team-validation-title">
    <h4 id="other-team-validation-title">{label('ui.admin.claims.others.title')}</h4>
    {option ? (
      <>
        <p id="other-team-validation-state">{option.state}</p>
        <button type="button" className="secondary small" aria-disabled={deciding} aria-describedby="other-team-validation-state" onClick={option.act}>{option.toggle}</button>
      </>
    ) : null}
    <output>{said}</output>
    {refusal ? <p className="refusal" role="alert">{refusal}</p> : null}
    {journal.length > 0 ? (
      <>
        <h5 id="other-team-validation-journal">{label('ui.admin.claims.others.journal')}</h5>
        <ul className="journal" aria-labelledby="other-team-validation-journal">
          {journal.map(({ key, what, trace }) => <li key={key}>{what} <span className="trace">{trace}</span></li>)}
        </ul>
      </>
    ) : null}
  </div>
);
