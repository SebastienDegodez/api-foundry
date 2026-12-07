import { AuditScreen, type AuditScreenProps } from '../../audit/ui/AuditScreen';
import { AuditCorrectionScreen, type AuditCorrectionScreenProps } from '../../correction/ui/AuditCorrectionScreen';

export type AuditWithCorrectionProps = Omit<AuditScreenProps, 'renderCorrection' | 'api'> & {
  api: AuditScreenProps['api'] & AuditCorrectionScreenProps['api'];
  saveFile: AuditCorrectionScreenProps['saveFile'];
};

// The Audit, and the preview of a correction that replaces it while it is open.
export const AuditWithCorrection = ({ saveFile, ...input }: AuditWithCorrectionProps) => (
  <AuditScreen
    {...input}
    renderCorrection={(preview, onBack) => (
      <AuditCorrectionScreen
        key={preview.contract + preview.digest}
        api={input.api}
        labels={input.labels}
        preview={preview}
        onBack={onBack}
        saveFile={saveFile}
      />
    )}
  />
);
