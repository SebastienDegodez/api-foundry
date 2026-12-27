import './AudienceChips.css';
import { AudienceMark } from '../AudienceMark/AudienceMark';
import type { AudiencePoints } from '../useContractScoreViewModel/useContractScoreViewModel';

// The points a correction brings, one chip for each audience it brings some to; and what else it brings, in words.
export const AudienceChips = ({ gains, unlocks }: { gains: AudiencePoints[]; unlocks: string | null }) => (
  <span className="chips">
    {gains.map(({ audience, name, points }) => (
      <span key={audience} className="chip" data-audience={audience}><AudienceMark audience={audience} name={name} /> {points} </span>
    ))}
    {unlocks ? <span className="unlocks">{unlocks}</span> : null}
  </span>
);
