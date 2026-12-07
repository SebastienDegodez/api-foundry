import type { ReactNode } from 'react';
import { DeclaredVsObserved } from '../DeclaredVsObserved/DeclaredVsObserved';
import { FieldDifferences } from '../FieldDifferences/FieldDifferences';
import type { DivergencesViewModel } from '../useDivergencesViewModel';

export type DivergenceDetailProps = {
  label: DivergencesViewModel['label'];
  detail: NonNullable<DivergencesViewModel['detail']>;
  // « Who is right? » (zone 5 of the detail), with its own ViewModel.
  followUp: ReactNode;
};

// The operation under review: its field-level differences, what the contract declares, what the traffic shows, then
// « Who is right? ».
export const DivergenceDetail = ({ label, detail, followUp }: DivergenceDetailProps) => (
  <section id="divergence-detail" className="zone card" aria-labelledby="divergence-detail-title">
    <button type="button" className="link back" disabled={detail.back.disabled} onClick={detail.back.run}>{detail.back.text}</button>
    <div className="heading detail-heading">
      <h3 id="divergence-detail-title" tabIndex={-1} ref={detail.titleNode}>
        <span className="api">{detail.api}</span> <code className="operation">{detail.operation}</code>
      </h3>
      <span className={`impact ${detail.impact.kind}`}>{detail.impact.text}</span>
    </div>
    <p className="chips">
      {detail.chips.map(chip => <span key={chip.key} className="chip">{chip.text}</span>)}
    </p>

    <FieldDifferences label={label} differences={detail.differences} />
    <DeclaredVsObserved label={label} declared={detail.declared} observed={detail.observed} />

    {followUp}
  </section>
);
