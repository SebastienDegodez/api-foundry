import { AuditCorrectionScreen } from '../correction/AuditCorrectionScreen';
import { AuditView } from './AuditView';
import { useAuditViewModel, type AuditViewModelInput } from './useAuditViewModel';

// Joins the ViewModel to the View, and to the preview of a correction that replaces it while it is open; the only place
// that knows them all. The ViewModel lives on while the preview is shown: the contract selected is still selected on Back.
export const AuditScreen = (input: AuditViewModelInput) => {
  const viewModel = useAuditViewModel(input);
  return viewModel.correcting ? (
    <AuditCorrectionScreen api={input.api} labels={input.labels} preview={viewModel.correcting} onBack={viewModel.closeCorrection} />
  ) : (
    <AuditView viewModel={viewModel} />
  );
};
