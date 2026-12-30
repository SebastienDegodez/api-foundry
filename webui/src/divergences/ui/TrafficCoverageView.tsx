import type { ReactNode } from 'react';
import { ComparisonHeading } from './ComparisonHeading/ComparisonHeading';
import { SecondarySources } from './SecondarySources/SecondarySources';
import { TrafficCounts } from './TrafficCounts/TrafficCounts';
import { UnmatchedTraffic } from './UnmatchedTraffic/UnmatchedTraffic';
import type { TrafficCoverageViewModel } from './useTrafficCoverageViewModel';

export type TrafficCoverageViewProps = {
  viewModel: TrafficCoverageViewModel;
  // The coverage of each contract by its traffic, with its own ViewModel.
  coverage: ReactNode;
};

// « Traffic coverage » (PRD §19, Contract vs traffic): markup only, everything it shows comes ready from the ViewModel.
export const TrafficCoverageView = ({ viewModel: vm, coverage }: TrafficCoverageViewProps) => {
  const { label } = vm;
  return (
    <div id="divergences" className="divergences">
      <ComparisonHeading label={label} compare={vm.compare} />
      <section id="contract-coverage" className="zone card" aria-labelledby="contract-coverage-title">
        <h3 id="contract-coverage-title">{label('ui.coverage.traffic.title')}</h3>
        {vm.coverage.intro ? <p className="intro">{vm.coverage.intro}</p> : null}
        <div className="scroll">{coverage}</div>
      </section>
      <TrafficCounts label={label} counts={vm.counts} />
      <div className="columns">
        <SecondarySources label={label} secondaries={vm.secondaries} />
        <UnmatchedTraffic label={label} unmatched={vm.unmatched} />
      </div>
    </div>
  );
};
