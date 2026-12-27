import './AudienceTile.css';
import { AudienceMark } from '../AudienceMark/AudienceMark';
import type { AudienceStanding } from '../useContractScoreViewModel/useContractScoreViewModel';

// Where the contract stands for an audience: its status, then the share of its points over their bar.
export const AudienceTile = ({ standing: { audience, name, status, share, width } }: { standing: AudienceStanding }) => (
  <li className="tile" data-audience={audience}>
    <span className="who"><span aria-hidden="true"><AudienceMark audience={audience} name={name} /></span> {name}</span>{' '}
    <strong className="status">{status}</strong> <span className="share">{share}</span>
    <span className="track" aria-hidden="true"><span className="fill" style={{ width }} /></span>
  </li>
);
