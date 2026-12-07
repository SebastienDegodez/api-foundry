import type { Bar } from '../../useOverviewViewModel';

export type CoverageBarProps = {
  bar: Bar;
  id?: string;
  missing?: string[];
};

// One technique of zone 7: its name, its figure, the bar of its share and what it leaves uncovered.
export const CoverageBar = ({ bar, id, missing = [] }: CoverageBarProps) => (
  <li id={id}>
    <span className="technique-name">{bar.name}</span>
    {' '}<span className="figure">{bar.figure}</span>
    {' '}<span className="bar" aria-hidden="true"><span className="fill" style={{ width: bar.width }} /></span>
    {missing.map(line => (
      <span key={line} className="missing">{line}</span>
    ))}
  </li>
);
