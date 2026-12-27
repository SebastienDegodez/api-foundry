import './StartList.css';
import type { StartLine } from '../useContractScoreViewModel/useContractScoreViewModel';

// Where to start to earn points, in the order to do it: what and the points it brings; each opens its criterion in the detail.
export const StartList = ({ labelledBy, lines, onShown }: { labelledBy: string; lines: StartLine[]; onShown: (criterion: string) => void }) => (
  <ol className="start" aria-labelledby={labelledBy}>
    {lines.map(line => (
      <li key={line.criterion}>
        <button
          type="button"
          onClick={() => {
            line.show();
            onShown(line.criterion);
          }}
        >
          <span className="what">{line.text}</span> <span className="gain">{line.gain}</span>
        </button>
      </li>
    ))}
  </ol>
);
