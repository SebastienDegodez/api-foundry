import './FamilyItem.css';
import { AudienceBars } from '../AudienceBars/AudienceBars';
import { CriterionItem } from '../CriterionItem/CriterionItem';
import type { FamilyLine } from '../useContractScoreViewModel/useContractScoreViewModel';
import { Check } from '../Check/Check';
import { Chevron } from '../Chevron/Chevron';

// A family of criteria: its points for each audience, and, for the owner team, what is left to correct in it; opened, each of
// its criteria.
export const FamilyItem = ({ family: { family, name, points, detail } }: { family: FamilyLine }) => {
  const title = <span className="name" id={`quality-family-${family}`}>{name}</span>;
  if (!detail) {
    return <li className="family"><div className="line">{title} <AudienceBars bars={points} /></div></li>;
  }
  return (
    <li className="family">
      <details open={detail.open} onToggle={event => detail.toggle(event.currentTarget.open)}>
        <summary className="line">
          {title} <span className="left">{detail.earned ? <Check /> : null}{detail.summary}</span>
          <Chevron />
          <AudienceBars bars={points} />
        </summary>
        <div className="more">
          <ul aria-labelledby={`quality-family-${family}`}>
            {detail.criteria.map(criterion => <CriterionItem key={criterion.criterion} criterion={criterion} />)}
          </ul>
          {detail.note ? <p className="note">{detail.note}</p> : null}
        </div>
      </details>
    </li>
  );
};
