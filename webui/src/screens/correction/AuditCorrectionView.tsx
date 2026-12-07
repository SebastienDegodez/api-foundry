import { ChecksTable } from './ChecksTable/ChecksTable';
import { CompatibilityVerdict } from './CompatibilityVerdict/CompatibilityVerdict';
import { CorrectedFile } from './CorrectedFile/CorrectedFile';
import { CorrectionChips } from './CorrectionChips/CorrectionChips';
import { CorrectionDiff } from './CorrectionDiff/CorrectionDiff';
import { CorrectionHeading } from './CorrectionHeading/CorrectionHeading';
import { Crumbs } from './Crumbs/Crumbs';
import { PullRequestText } from './PullRequestText/PullRequestText';
import type { AuditCorrectionViewModel } from './useAuditCorrectionViewModel';

export type AuditCorrectionViewProps = { viewModel: AuditCorrectionViewModel };

// The preview of a contract correction before its pull request (PRD §19, Prévisualisation avant PR): markup only,
// everything it shows comes ready from the ViewModel.
export const AuditCorrectionView = ({ viewModel: vm }: AuditCorrectionViewProps) => {
  const { label, alert, file, leaving } = vm;
  return (
    <section id="correction" className="correction" aria-labelledby="correction-heading">
      <Crumbs label={label('ui.preview.crumbs')} back={vm.crumb} current={label('ui.preview.proposed')} disabled={leaving.disabled} onBack={vm.back} />
      <CorrectionHeading label={label} back={vm.back} leaving={leaving} download={vm.download} pullRequest={vm.pullRequest} />
      {vm.opened ? (
        <p className="opened" role="status">{label('ui.correction.opened')} <a href={vm.opened.address}>{vm.opened.address}</a></p>
      ) : null}
      {vm.refused ? <p className="refused" role="alert">{vm.refused}</p> : null}

      <CorrectionChips label={label} chips={vm.chips} />
      {alert ? (
        <p id="compatibility-alert" className={`alert ${alert.tone}`} role={alert.role}><strong>{alert.strong}</strong> {alert.text}</p>
      ) : null}
      {vm.notDeliverable ? <p id="correction-not-deliverable" className="banner" role="status">{vm.notDeliverable}</p> : null}

      <div className="top">
        <CorrectedFile label={label} file={file} leaving={leaving} showDifferences={vm.showDifferences} />
        <CorrectionDiff label={label} diff={vm.diff} reasons={vm.reasons}>
          <CompatibilityVerdict
            label={label}
            compatibility={vm.compatibility}
            differencesLink={file.differencesLink}
            leaving={leaving}
            showDifferences={vm.showDifferences}
          />
        </CorrectionDiff>
      </div>

      <div className={`bottom${vm.deliverable ? '' : ' alone'}`}>
        <PullRequestText label={label} text={vm.text} />
        {vm.deliverable ? <ChecksTable label={label} checks={vm.checks} /> : null}
      </div>
    </section>
  );
};
