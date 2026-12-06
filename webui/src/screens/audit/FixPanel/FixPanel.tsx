import type { AuditViewModel } from '../useAuditViewModel';

export type FixPanelProps = {
  label: AuditViewModel['label'];
  fix: NonNullable<AuditViewModel['fix']>;
};

// « Fix it »: the correction proposed for the contract selected, previewed before its pull request.
export const FixPanel = ({ label, fix }: FixPanelProps) => (
  <section id="fix" className="zone card fix" aria-labelledby="fix-title">
    <h3 id="fix-title">{label('ui.correction.title')}</h3>
    <p className="intro">{label('ui.correction.intro')}</p>
    <fieldset>
      <legend className="hidden">{label('ui.correction.title')}</legend>
      <label className="option">
        <input type="radio" name="fix" value="propose" defaultChecked />
        {' '}<span><span className="choice">{label('ui.correction.propose')}</span> <span className="detail">{fix.summary}</span></span>
      </label>
      {' '}<label className="option unavailable">
        <input type="radio" name="fix" value="recreate" disabled />
        {' '}<span><span className="choice">{label('ui.correction.recreate')}</span> <span className="detail">{label('ui.correction.recreate.detail')}</span></span>
      </label>
    </fieldset>
    <button type="button" className="primary" disabled={fix.preview.disabled} onClick={fix.preview.open}>{label('ui.correction.preview')}</button>
    {fix.nothing ? <p className="hint" role="status">{label('ui.correction.nothing')}</p> : null}
    {fix.uncorrectable ? <p className="hint" role="status">{fix.uncorrectable}</p> : null}
  </section>
);
