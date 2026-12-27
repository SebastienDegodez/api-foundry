import './CriterionItem.css';
import type { CriterionDetail } from '../useContractScoreViewModel/useContractScoreViewModel';
import { AudienceChips } from '../AudienceChips/AudienceChips';
import { AudienceMark } from '../AudienceMark/AudienceMark';
import { Check } from '../Check/Check';
import { Chevron } from '../Chevron/Chevron';

// A criterion: its name, how it stands and its points for each audience; opened, why it counts, then what to do and what that
// brings, where in the contract and the screen that helps.
export const CriterionItem = ({ criterion: { criterion, name, earned, stateText, points, why, correction, madeUp, open, toggle } }: { criterion: CriterionDetail }) => (
  <li className="criterion">
    <details open={open} onToggle={event => toggle(event.currentTarget.open)}>
      <summary data-criterion={criterion}>
        <span className="name">{name}</span> <span className={earned ? 'state earned' : 'state'}>{earned ? <Check /> : null}{stateText}</span>
        <Chevron />
        {points.length > 0 ? (
          <span className="points">
            {points.map(own => (
              <span key={own.audience} data-audience={own.audience}> <AudienceMark audience={own.audience} name={own.name} /> {own.points}</span>
            ))}
          </span>
        ) : null}
      </summary>
      <div className="more">
        <p>{why}</p>
        {madeUp ? <p>{madeUp}</p> : null}
        {correction ? (
          <>
            <p><strong>{correction.text}</strong></p>
            <AudienceChips gains={correction.gains} unlocks={correction.unlocks} />
            {correction.places.length > 0 ? (
              <ul>
                {correction.places.map(place => <li key={place}><code>{place}</code></li>)}
                {correction.more ? <li className="rest">{correction.more}</li> : null}
              </ul>
            ) : null}
            {correction.help ? (
              <p className="help">
                <button type="button" className="secondary small" onClick={correction.help.open}>{correction.help.text}</button>
                {correction.help.note ? <span className="note">{correction.help.note}</span> : null}
              </p>
            ) : null}
          </>
        ) : null}
      </div>
    </details>
  </li>
);
