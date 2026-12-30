import type { ReactNode } from 'react';
import type { CorrectionPreview } from '../../shared/kernel/foundry';
import { AuditView } from './AuditView';
import { useAuditViewModel, type AuditViewModelInput } from './useAuditViewModel';

// Joins the ViewModel to the View, and to what replaces it while it is open: the preview of a correction, or the screen that
// decides about a finding of another part of Foundry. The app renders both, and frames the findings with the title of the
// screen and its tabs. The ViewModel lives on meanwhile: the contract selected is still selected on Back.
export type AuditScreenProps = AuditViewModelInput & {
  renderCorrection: (preview: CorrectionPreview, onBack: () => void) => ReactNode;
  renderExamination: (finding: string, onBack: () => void) => ReactNode;
  renderFrame: (findings: ReactNode) => ReactNode;
};

export const AuditScreen = ({ renderCorrection, renderExamination, renderFrame, ...input }: AuditScreenProps) => {
  const viewModel = useAuditViewModel(input);
  if (viewModel.correcting) {
    return renderCorrection(viewModel.correcting, viewModel.closeCorrection);
  }
  return viewModel.examining === null ? renderFrame(<AuditView viewModel={viewModel} />) : renderExamination(viewModel.examining, viewModel.closeExamination);
};
