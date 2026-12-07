import type { SettingsViewModel } from '../useSettingsViewModel';

type RetentionProps = Pick<SettingsViewModel, 'label' | 'retention'>;

export const Retention = ({ label, retention }: RetentionProps) => (
  <section id="retention" className="card" aria-labelledby="retention-title">
    <h3 id="retention-title">{label('ui.settings.retention')}</h3>
    <span className="chip">{label('ui.settings.retention.default')}</span>
    {' '}<label className="field" htmlFor="retention-days">{label('ui.settings.retention.field')}</label>
    {' '}<span className="days narrow">
      <input id="retention-days" type="text" inputMode="numeric" value={retention.value} disabled={retention.disabled}
        onChange={event => retention.setValue(event.target.value)} aria-describedby="retention-unit retention-hint" />
      <span id="retention-unit">{label('ui.settings.retention.days')}</span>
    </span>
    {retention.invalid ? <p className="refused" role="alert">{retention.invalid}</p> : null}
    {retention.refused ? <p className="refused" role="alert">{retention.refused}</p> : null}
    <p id="retention-hint" className="hint small">{retention.hint}</p>
  </section>
);
