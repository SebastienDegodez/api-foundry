import type { AuditCorrectionViewModel } from '../useAuditCorrectionViewModel';

export type CorrectedFileProps = {
  label: AuditCorrectionViewModel['label'];
  file: AuditCorrectionViewModel['file'];
  leaving: AuditCorrectionViewModel['leaving'];
  showDifferences: () => void;
};

// Zone 2: the one file the correction changes, its lines added and removed, and its compatibility.
export const CorrectedFile = ({ label, file, leaving, showDifferences }: CorrectedFileProps) => (
  <section className="card files" aria-labelledby="correction-files-heading">
    <h3 id="correction-files-heading">{label('ui.preview.files', 1)}</h3>
    <div className="file">
      <code>{file.path}</code>
      {' '}<span className="file-line">
        <span className="status">{label('ui.preview.file.modified')}</span>
        {' '}<span className="lines"><span className="added-count">{file.added}</span> <span className="removed-count">{file.removed}</span></span>
      </span>
      {' '}<span id="file-compatibility" className={`verdict ${file.verdict}`}>{file.verdictText}</span>
      {file.differencesLink ? (
        <button type="button" className="link small" disabled={leaving.disabled} onClick={showDifferences}>{label('ui.correction.differencesLink')}</button>
      ) : null}
    </div>
  </section>
);
