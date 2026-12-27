import './CriterionItem.css';
import type { Label } from '../../../shared/kernel/labels';
import type { CriterionDetail } from '../useContractScoreViewModel/useContractScoreViewModel';

// A criterion of the grid: whether it is earned and its points at a glance; opened, why it counts and, when some points are
// missing, what to do, where in the contract and the screen that helps, or that the bonuses make up for them.
export const CriterionItem = ({ label, criterion: { criterion, name, state, stateText, points, why, toDo, madeUp, open, toggle } }: { label: Label; criterion: CriterionDetail }) => (
  <li className="criterion">
    <details open={open} onToggle={event => toggle(event.currentTarget.open)}>
      <summary data-criterion={criterion}>
        <span className={`state ${state}`}>{stateText}</span>
        <span className="name">{name}</span>
        <span className="points">{points.map(one => <span key={one}>{one}</span>)}</span>
      </summary>
      <dl>
        <dt>{label('ui.score.detail.why')}</dt>
        <dd>{why}</dd>
        {toDo ? (
          <>
            <dt>{label('ui.score.detail.fix')}</dt>
            <dd>
              <strong>{toDo.text}</strong> <span className="gain">{toDo.gain}</span>
              {toDo.help ? (
                <span className="help">
                  <button type="button" className="secondary small" onClick={toDo.help.open}>{toDo.help.text}</button>
                  {toDo.help.note ? <span className="note">{toDo.help.note}</span> : null}
                </span>
              ) : null}
            </dd>
          </>
        ) : null}
        {madeUp ? (
          <>
            <dt>{label('ui.score.detail.fix')}</dt>
            <dd>{madeUp}</dd>
          </>
        ) : null}
        {toDo && toDo.places.length > 0 ? (
          <>
            <dt>{label('ui.score.detail.where')}</dt>
            <dd>
              <ul className="places">
                {toDo.places.map(place => <li key={place}><code>{place}</code></li>)}
                {toDo.more ? <li className="more">{toDo.more}</li> : null}
              </ul>
            </dd>
          </>
        ) : null}
      </dl>
    </details>
  </li>
);
