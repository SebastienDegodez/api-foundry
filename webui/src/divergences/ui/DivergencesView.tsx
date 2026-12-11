import type { ReactNode } from 'react';
import { DivergenceDetail } from './DivergenceDetail/DivergenceDetail';
import { DivergenceFilters } from './DivergenceFilters/DivergenceFilters';
import { DivergencesHeading } from './DivergencesHeading/DivergencesHeading';
import { FieldDivergences } from './FieldDivergences/FieldDivergences';
import { SecondarySources } from './SecondarySources/SecondarySources';
import { TrafficCounts } from './TrafficCounts/TrafficCounts';
import { UnmatchedTraffic } from './UnmatchedTraffic/UnmatchedTraffic';
import type { DivergencesViewModel } from './useDivergencesViewModel';

export type DivergencesViewProps = {
  viewModel: DivergencesViewModel;
  // The preview of the update of a contract, which replaces the zones under the header.
  correction: ReactNode;
  // The coverage of each contract by its traffic (zone 3), with its own ViewModel.
  coverage: ReactNode;
  // « Who is right? » (zone 5 of the detail), with its own ViewModel.
  followUp: ReactNode;
};

// The Contract vs traffic screen (PRD §19): markup only, everything it shows comes ready from the ViewModel. The detail of
// an operation has its own crumbs and title in place of the header.
export const DivergencesView = ({ viewModel: vm, correction, coverage, followUp }: DivergencesViewProps) => {
  const { label, detail } = vm;
  return (
    <section id="divergences" className="divergences" aria-label={label('ui.tab.divergences')}>
      {detail && !vm.correcting ? null : <DivergencesHeading label={label} compare={vm.compare} />}

      {vm.correcting ? (
        correction
      ) : detail ? (
        <DivergenceDetail label={label} detail={detail} followUp={followUp} />
      ) : (
        <>
          <DivergenceFilters label={label} filters={vm.divergences.filters} />
          <FieldDivergences label={label} divergences={vm.divergences} />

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
        </>
      )}
    </section>
  );
};
