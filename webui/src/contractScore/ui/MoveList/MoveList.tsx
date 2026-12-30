import './MoveList.css';
import { AudienceMark } from '../AudienceMark/AudienceMark';
import { Chevron } from '../../../shared/Chevron/Chevron';
import type { NamedMove } from '../useContractScoreViewModel/useContractScoreViewModel';

// Why the points moved, the most recent first: when, why and by how much for each audience; opened, its total, then the
// criteria for the owner team.
export const MoveList = ({ labelledBy, lines }: { labelledBy: string; lines: NamedMove[] }) => (
  <ul className="moves" aria-labelledby={labelledBy}>
    {lines.map(({ key, title, sides }) => (
      <li key={key}>
        <details>
          <summary>
            <span className="title">{title}</span>
            <Chevron />
            {sides.map(({ audience, name, short }) => (
              <span key={audience} className="short" data-audience={audience}> <AudienceMark audience={audience} name={name} /> {short}</span>
            ))}
          </summary>
          {sides.map(({ audience, name, total, criteria }) => (
            <div key={audience} className="side">
              <span className="total"><AudienceMark audience={audience} name={name} /> {total}</span>
              {criteria.map(criterion => <span key={criterion} className="moved">{criterion}</span>)}
            </div>
          ))}
        </details>
      </li>
    ))}
  </ul>
);
