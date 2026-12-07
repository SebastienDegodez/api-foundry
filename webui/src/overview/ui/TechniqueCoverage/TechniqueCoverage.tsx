import type { OverviewViewModel, TechniqueCoverage as TechniqueCoverageModel } from '../useOverviewViewModel';
import { CoverageBar } from './CoverageBar/CoverageBar';

export type TechniqueCoverageProps = {
  coverage: TechniqueCoverageModel | null;
  noCoverage: string;
  label: OverviewViewModel['label'];
};

// Zone 7, by technique: one bar per technique, then the state transitions and the Gherkin scenarios.
export const TechniqueCoverage = ({ coverage, noCoverage, label }: TechniqueCoverageProps) => (
  <section className="zone coverage" aria-labelledby="coverage-title">
    <h3 id="coverage-title">{label('ui.coverage.byTechnique')}</h3>
    {coverage ? (
      <>
        <ul className="bars">
          {coverage.bars.map(bar => (
            <CoverageBar key={bar.code} bar={bar} />
          ))}
          <CoverageBar id="state-transitions" bar={coverage.transitions} missing={coverage.transitions.missing} />
          <CoverageBar bar={coverage.gherkin} />
        </ul>
        <p className="hint">{label('ui.coverage.artefacts')}</p>
      </>
    ) : (
      <p className="hint">{noCoverage}</p>
    )}
  </section>
);
