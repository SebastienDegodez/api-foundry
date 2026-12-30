import type { TrafficCoverageViewModel } from '../useTrafficCoverageViewModel';

export type ComparisonHeadingProps = Pick<TrafficCoverageViewModel, 'label' | 'compare'>;

// Above the zones of the traffic: what they compare, and « Run comparison now ».
export const ComparisonHeading = ({ label, compare }: ComparisonHeadingProps) => (
  <header className="zone heading">
    <p>{label('ui.divergences.intro')}</p>
    <button type="button" className="secondary compare" disabled={compare.disabled} onClick={compare.run}>{compare.text}</button>
  </header>
);
