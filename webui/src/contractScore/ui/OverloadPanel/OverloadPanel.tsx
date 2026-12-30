import './OverloadPanel.css';
import type { OverloadLine } from '../../application/overloads';
import { Chevron } from '../../../shared/Chevron/Chevron';

// What is too heavy for an agent, apart from the points: a line for each correction, with how many operations need it; opened,
// why it helps, then the heaviest operations, each with what it weighs and what to write.
export const OverloadPanel = ({ label, lines }: { label: (key: string) => string; lines: OverloadLine[] }) => (
  <div className="overloads">
    <h4 id="quality-overloads"><span aria-hidden="true">⚠️</span> {label('ui.score.load')}</h4>
    <p className="note">{label('ui.score.load.note')}</p>
    <ul className="lines" aria-labelledby="quality-overloads">
      {lines.map(({ correction, sent, text, count, why, operations, more }) => (
        <li key={correction}>
          <details>
            <summary>
              <span aria-hidden="true">{sent ? '📤' : '📥'}</span> <span id={`quality-overload-${correction}`} className="name">{text}</span> <span className="count">{count}</span>
              <Chevron />
            </summary>
            <div className="more">
              <p>{why}</p>
              <ul aria-labelledby={`quality-overload-${correction}`}>
                {operations.map(({ operation, weight, fix }) => (
                  <li key={operation}>
                    <code>{operation}</code>
                    <p>{weight}</p>
                    {fix ? <p className="fix">{fix}</p> : null}
                  </li>
                ))}
                {more ? <li className="rest">{more}</li> : null}
              </ul>
            </div>
          </details>
        </li>
      ))}
    </ul>
  </div>
);
