import './ImprovementList.css';
import type { ImprovementLine } from '../useContractScoreViewModel/useContractScoreViewModel';

// What to do to earn points, in the order to do it: what, the points it brings, where in the contract, and the screen that helps.
export const ImprovementList = ({ labelledBy, lines }: { labelledBy: string; lines: ImprovementLine[] }) => (
  <ul className="improvements" aria-labelledby={labelledBy}>
    {lines.map(line => (
      <li key={line.criterion}>
        <span className="what"><strong>{line.text}</strong> <span className="gain">{line.gain}</span></span>
        {line.where ? <span className="where">{line.where}</span> : null}
        {line.help ? (
          <span className="help">
            <button type="button" className="secondary small" onClick={line.help.open}>{line.help.text}</button>
            {line.help.note ? <span className="note">{line.help.note}</span> : null}
          </span>
        ) : null}
      </li>
    ))}
  </ul>
);
