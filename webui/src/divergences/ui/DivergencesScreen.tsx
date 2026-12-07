import { AuditCorrectionScreen, type AuditCorrectionScreenProps } from '../../correction/ui/AuditCorrectionScreen';
import { ContractCoverageScreen } from './ContractCoverageScreen';
import { DivergencesView } from './DivergencesView';
import { FollowUpScreen } from './FollowUpScreen';
import { useDivergencesViewModel, type DivergencesViewModelInput } from './useDivergencesViewModel';

// Joins the ViewModels to the Views, and to the preview of the update of a contract that replaces the zones while it is
// open; the only place that knows them all. The ViewModel lives on while the preview is shown: the operation under review
// is still open on Back.
export type DivergencesScreenProps = DivergencesViewModelInput & { saveFile: AuditCorrectionScreenProps['saveFile'] };

export const DivergencesScreen = ({ saveFile, ...input }: DivergencesScreenProps) => {
  const viewModel = useDivergencesViewModel(input);
  const { api, labels, onRefusal } = input;
  const correcting = viewModel.correcting;
  return (
    <DivergencesView
      viewModel={viewModel}
      correction={
        correcting ? (
          <AuditCorrectionScreen
            key={correcting.contract + correcting.digest}
            api={api}
            labels={labels}
            preview={correcting}
            crumb={viewModel.label('ui.followUp.crumb')}
            openPullRequest={shown => api.openDivergenceContractUpdate(shown)}
            onBack={viewModel.closeCorrection}
            saveFile={saveFile}
          />
        ) : null
      }
      coverage={<ContractCoverageScreen labels={labels} coverage={viewModel.coverage.data} />}
      followUp={viewModel.detail ? <FollowUpScreen key={viewModel.detail.key} api={api} labels={labels} onRefusal={onRefusal} {...viewModel.detail.followUp} /> : null}
    />
  );
};
