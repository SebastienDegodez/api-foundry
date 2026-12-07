import type { ReactNode } from 'react';
import type { CorrectionPreview } from '../../shared/application/FoundryApi';
import { AuditView } from './AuditView';
import { useAuditViewModel, type AuditViewModelInput } from './useAuditViewModel';

// Joins the ViewModel to the View, and to the preview of a correction that replaces it while it is open; the app renders
// that preview. The ViewModel lives on while the preview is shown: the contract selected is still selected on Back.
export type AuditScreenProps = AuditViewModelInput & {
  renderCorrection: (preview: CorrectionPreview, onBack: () => void) => ReactNode;
};

export const AuditScreen = ({ renderCorrection, ...input }: AuditScreenProps) => {
  const viewModel = useAuditViewModel(input);
  return viewModel.correcting ? renderCorrection(viewModel.correcting, viewModel.closeCorrection) : <AuditView viewModel={viewModel} />;
};
