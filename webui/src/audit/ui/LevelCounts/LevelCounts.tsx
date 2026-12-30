import { Fragment } from 'react';
import type { LevelCount } from '../../application/audit';
import './LevelCounts.css';

export type LevelCountsProps = { levels: LevelCount[]; none: string };

// « 1 error · 2 warnings », or that there is none: always in words, the colour only repeats them.
export const LevelCounts = ({ levels, none }: LevelCountsProps) => (
  <span className="level-counts">
    {levels.map((level, index) => (
      <Fragment key={level.kind}>{index > 0 ? ' · ' : null}<strong className={level.kind}>{level.text}</strong></Fragment>
    ))}
    {levels.length === 0 ? none : null}
  </span>
);
