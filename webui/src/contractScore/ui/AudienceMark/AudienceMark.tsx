import type { Audience } from '../../application/contractScore';
import type { NamedAudience } from '../useContractScoreViewModel/useContractScoreViewModel';

const MARKS: Record<Audience, string> = { agents: '🤖', humans: '👤' };

// The mark of an audience, which tells it as much as its colour does.
export const AudienceMark = ({ audience, name }: NamedAudience) => <span className="mark" role="img" aria-label={name}>{MARKS[audience]}</span>;
