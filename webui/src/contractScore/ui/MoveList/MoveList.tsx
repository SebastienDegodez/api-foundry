import './MoveList.css';
import type { MoveLine } from '../../application/scoreMoves';

// Why the points moved, the most recent first, one line each: when, why and by how much; opened, the totals, then the
// criteria for the owner team.
export const MoveList = ({ labelledBy, lines }: { labelledBy: string; lines: MoveLine[] }) => (
  <ul className="moves" aria-labelledby={labelledBy}>
    {lines.map(line => (
      <li key={line.key}>
        <details>
          <summary><strong>{line.title}</strong> <span className="short">{line.short}</span></summary>
          {line.totals.map(total => <span key={total} className="total">{total}</span>)}
          {line.criteria.map(criterion => <span key={criterion} className="moved">{criterion}</span>)}
        </details>
      </li>
    ))}
  </ul>
);
