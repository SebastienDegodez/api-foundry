import { AuditCorrectionScreen, type AuditCorrectionScreenProps } from '../../correction/ui/AuditCorrectionScreen';
import { DivergencesScreen, type DivergencesScreenProps } from '../../divergences/ui/DivergencesScreen';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';

export type DivergencesWithCorrectionProps = Omit<DivergencesScreenProps, 'renderCorrection' | 'api'> & {
  api: DivergencesScreenProps['api'] & AuditCorrectionScreenProps['api'] & Pick<FoundryApi, 'openDivergenceContractUpdate'>;
  saveFile: AuditCorrectionScreenProps['saveFile'];
};

// Contract vs traffic, and the preview of the update of a contract that replaces its zones while it is open.
export const DivergencesWithCorrection = ({ saveFile, ...input }: DivergencesWithCorrectionProps) => (
  <DivergencesScreen
    {...input}
    renderCorrection={(preview, crumb, onBack) => (
      <AuditCorrectionScreen
        key={preview.contract + preview.digest}
        api={input.api}
        labels={input.labels}
        preview={preview}
        crumb={crumb}
        openPullRequest={shown => input.api.openDivergenceContractUpdate(shown)}
        onBack={onBack}
        saveFile={saveFile}
      />
    )}
  />
);
