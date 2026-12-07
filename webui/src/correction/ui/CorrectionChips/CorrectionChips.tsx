import type { AuditCorrectionViewModel } from '../useAuditCorrectionViewModel';

export type CorrectionChipsProps = { label: AuditCorrectionViewModel['label']; chips: AuditCorrectionViewModel['chips'] };

// Who proposes the correction and that the decision is yours, then where the pull request goes, or that the contract was
// read in Microcks.
export const CorrectionChips = ({ label, chips }: CorrectionChipsProps) => (
  <>
    <div className="chips">
      <span className="chip">{label('ui.preview.proposedBy')} <code>{chips.proposedBy}</code></span>
      {' '}<span className="chip">{label('ui.preview.noAi')}</span>
      {' '}<span className="chip decision">{label('ui.preview.decision')}</span>
    </div>
    <div className="chips">
      {chips.target ? (
        <>
          <span className="chip">{label('ui.correction.target')} <code>{chips.target.repository}</code></span>
          {' '}<span className="chip">{label('ui.correction.base')} <code>{chips.target.base}</code></span>
          {' '}{chips.target.branch ? <span className="chip">{label('ui.correction.branch')} <code>{chips.target.branch}</code></span> : null}
        </>
      ) : (
        <span className="chip">{label('ui.correction.source')} <code>Microcks</code></span>
      )}
    </div>
  </>
);
