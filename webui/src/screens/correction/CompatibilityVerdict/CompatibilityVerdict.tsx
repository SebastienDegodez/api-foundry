import type { AuditCorrectionViewModel } from '../useAuditCorrectionViewModel';

export type CompatibilityVerdictProps = {
  label: AuditCorrectionViewModel['label'];
  compatibility: AuditCorrectionViewModel['compatibility'];
  differencesLink: boolean;
  leaving: AuditCorrectionViewModel['leaving'];
  showDifferences: () => void;
};

// The compatibility of the corrected contract by its classifier: the verdict with the suggested version, then each change
// classified, or that none was.
export const CompatibilityVerdict = ({ label, compatibility, differencesLink, leaving, showDifferences }: CompatibilityVerdictProps) => (
  <>
    <h4 id="compatibility-heading">{label('ui.compatibility.title')} · <code>{compatibility.algorithm}</code></h4>
    <p id="compatibility-verdict" className={`verdict ${compatibility.verdict}`}>
      {compatibility.text}
      {differencesLink ? (
        <button id="differences-link" type="button" className="link" disabled={leaving.disabled} onClick={showDifferences}>{label('ui.correction.differencesLink')}</button>
      ) : null}
    </p>
    {compatibility.changes.length ? (
      <ul id="compatibility-changes">
        {compatibility.changes.map(change => (
          <li key={change.key} className={change.verdict}>
            <span className="message">{change.message}</span> <span className="where">{change.where}</span>{' '}
            <span className="change-verdict">{change.outcome}</span>
          </li>
        ))}
      </ul>
    ) : null}
    {compatibility.none ? <p id="compatibility-none" className="where">{label('ui.compatibility.none')}</p> : null}
  </>
);
