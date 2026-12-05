import { saveText } from '../../adapters/download';
import { AuditCorrectionView } from './AuditCorrectionView';
import { CompatibilityDifferencesScreen } from './CompatibilityDifferencesScreen';
import { useAuditCorrectionViewModel, type AuditCorrectionViewModelInput } from './useAuditCorrectionViewModel';

export type AuditCorrectionScreenProps = Omit<AuditCorrectionViewModelInput, 'saveFile'> & Partial<Pick<AuditCorrectionViewModelInput, 'saveFile'>>;

// Joins the ViewModel to the View, and to the field-level differences that replace it while they are open; the only place
// that knows them all. Reused by every screen that previews a contract correction (the Audit; later the contract updated
// to its traffic).
export const AuditCorrectionScreen = ({ saveFile = saveText, ...input }: AuditCorrectionScreenProps) => {
  const viewModel = useAuditCorrectionViewModel({ ...input, saveFile });
  return viewModel.differences ? (
    <CompatibilityDifferencesScreen labels={input.labels} preview={input.preview} onBack={viewModel.closeDifferences} onAudit={viewModel.back} />
  ) : (
    <AuditCorrectionView viewModel={viewModel} />
  );
};
