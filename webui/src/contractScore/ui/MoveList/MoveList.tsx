import './MoveList.css';
import type { MoveLine } from '../../application/scoreMoves';

// Why the points moved, the most recent first: when and why, the totals, then the criteria for the owner team.
export const MoveList = ({ labelledBy, lines }: { labelledBy: string; lines: MoveLine[] }) => (
  <ul className="moves" aria-labelledby={labelledBy}>
    {lines.map(line => (
      <li key={line.key}>
        <strong>{line.title}</strong>
        {line.totals.map(total => <span key={total}>{total}</span>)}
        {line.criteria.map(criterion => <span key={criterion} className="criterion">{criterion}</span>)}
      </li>
    ))}
  </ul>
);
