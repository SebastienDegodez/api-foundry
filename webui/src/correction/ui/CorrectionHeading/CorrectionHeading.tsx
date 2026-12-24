import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import type { AuditCorrectionViewModel } from '../useAuditCorrectionViewModel';

export type CorrectionHeadingProps = {
  label: AuditCorrectionViewModel['label'];
  back: () => void;
  leaving: AuditCorrectionViewModel['leaving'];
  download: () => void;
  pullRequest: AuditCorrectionViewModel['pullRequest'];
};

// Zone 1: the title of the screen and its actions, back, download the fixed contract, open the pull request.
export const CorrectionHeading = ({ label, back, leaving, download, pullRequest }: CorrectionHeadingProps) => (
  <div className="zone-header">
    <div>
      <h2 id="correction-heading">{label('ui.correction.heading')}</h2>
      <p>{label('ui.correction.headingIntro')}</p>
    </div>
    <div className="actions">
      <button type="button" className="secondary" disabled={leaving.disabled} onClick={back}>{label('ui.back')}</button>
      {' '}<button type="button" className="secondary" onClick={download}>{label('ui.correction.download')}</button>
      {pullRequest ? (
        <ChangeButton className="primary" disabled={pullRequest.disabled} onClick={pullRequest.open}>{pullRequest.text}</ChangeButton>
      ) : null}
    </div>
  </div>
);
