import './FamilyItem.css';
import type { Label } from '../../../shared/kernel/labels';
import { CriterionItem } from '../CriterionItem/CriterionItem';
import type { FamilyDetail } from '../useContractScoreViewModel/useContractScoreViewModel';

// A family of criteria: its points for each audience over their bar, then its criteria.
export const FamilyItem = ({ label, family: { family, name, points, criteria, open, toggle } }: { label: Label; family: FamilyDetail }) => (
  <details className="family" open={open} onToggle={event => toggle(event.currentTarget.open)}>
    <summary>
      <span className="name" id={`quality-family-${family}`}>{name}</span>
      {points.map(line => (
        <span key={line.key} className={`audience ${line.key}`}>
          <span className="count"><span>{line.audience}</span> <strong>{line.points}</strong></span>
          {line.bar ? <span className="bar" aria-hidden="true"><span className={line.bar.full ? 'fill full' : 'fill'} style={{ width: line.bar.width }} /></span> : null}
        </span>
      ))}
    </summary>
    <ul aria-labelledby={`quality-family-${family}`}>
      {criteria.map(criterion => <CriterionItem key={criterion.criterion} label={label} criterion={criterion} />)}
    </ul>
  </details>
);
