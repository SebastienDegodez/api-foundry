import { AuditCorrectionScreen, type AuditCorrectionScreenProps } from '../../correction/ui/AuditCorrectionScreen';
import { AuditView } from './AuditView';
import { useAuditViewModel, type AuditViewModelInput } from './useAuditViewModel';

// Joins the ViewModel to the View, and to the preview of a correction that replaces it while it is open; the only place
// that knows them all. The ViewModel lives on while the preview is shown: the contract selected is still selected on Back.
export type AuditScreenProps = AuditViewModelInput & { saveFile: AuditCorrectionScreenProps['saveFile'] };

export const AuditScreen = ({ saveFile, ...input }: AuditScreenProps) => {
  const viewModel = useAuditViewModel(input);
  return viewModel.correcting ? (
    <AuditCorrectionScreen
      key={viewModel.correcting.contract + viewModel.correcting.digest}
      api={input.api}
      labels={input.labels}
      preview={viewModel.correcting}
      onBack={viewModel.closeCorrection}
      saveFile={saveFile}
    />
  ) : (
    <AuditView viewModel={viewModel} />
  );
};
