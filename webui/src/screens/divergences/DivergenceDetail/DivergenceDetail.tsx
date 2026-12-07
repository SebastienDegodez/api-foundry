import type { ReactNode } from 'react';
import { ApiChip } from '../../../shared/ApiChip/ApiChip';
import { DeclaredVsObserved } from '../DeclaredVsObserved/DeclaredVsObserved';
import { FieldDifferences } from '../FieldDifferences/FieldDifferences';
import type { DivergencesViewModel } from '../useDivergencesViewModel';

export type DivergenceDetailProps = {
  label: DivergencesViewModel['label'];
  detail: NonNullable<DivergencesViewModel['detail']>;
  // « Who is right? » (zone 5 of the detail), with its own ViewModel.
  followUp: ReactNode;
};

// The operation under review: the crumbs back to the list, its title, then one card per zone: its field-level
// differences, what the contract declares, what the traffic shows, then « Who is right? ».
export const DivergenceDetail = ({ label, detail, followUp }: DivergenceDetailProps) => (
  <section id="divergence-detail" aria-labelledby="divergence-detail-title">
    <nav className="crumbs" aria-label={label('ui.preview.crumbs')}>
      <button type="button" className="link back" disabled={detail.back.disabled} onClick={detail.back.run}>{detail.back.text}</button>
      {' / '}{detail.api}
    </nav>
    <div className="detail-heading">
      <h2 id="divergence-detail-title" className="title" tabIndex={-1} ref={detail.titleNode}>
        <ApiChip name={detail.api} />
        {' '}<code className="operation">{detail.operation}</code>
        {' '}<span className={`impact ${detail.impact.kind}`}>{detail.impact.text}</span>
      </h2>
    </div>
    <p className="chips">
      {detail.chips.map(chip => <span key={chip.key} className="chip">{chip.text}</span>)}
    </p>

    <FieldDifferences label={label} differences={detail.differences} />
    <DeclaredVsObserved label={label} declared={detail.declared} observed={detail.observed} />

    {followUp}
  </section>
);
