import './AudienceBars.css';
import { AudienceMark } from '../AudienceMark/AudienceMark';
import type { AudienceBar } from '../useContractScoreViewModel/useContractScoreViewModel';

// The points of a family, one line for each audience it counts for: its mark, its bar and its points.
export const AudienceBars = ({ bars }: { bars: AudienceBar[] }) => (
  <span className="bars">
    {bars.map(({ audience, name, points, width }) => (
      <span key={audience} className="own" data-audience={audience}>
        <AudienceMark audience={audience} name={name} />{' '}
        <span className={width ? 'track' : undefined} aria-hidden="true">{width ? <span className="fill" style={{ width }} /> : null}</span>
        <span className="points">{points}</span>
      </span>
    ))}
  </span>
);
