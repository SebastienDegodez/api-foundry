import type { SettingsViewModel } from '../useSettingsViewModel';

type DatabaseConnectionProps = Pick<SettingsViewModel, 'label' | 'database'>;

// Read only: the administrator of the instance chooses where Foundry keeps its state (storage.mode).
export const DatabaseConnection = ({ label, database }: DatabaseConnectionProps) => (
  <section id="database" className="card" aria-labelledby="database-title">
    <div className="title-line">
      <h3 id="database-title">{label('ui.settings.database')}</h3>
      <span id="database-status" className={`status ${database.status}`} role="status">{database.statusText}</span>
    </div>
    <label className="field" htmlFor="database-mode">{label('ui.settings.database.mode')}</label>
    {' '}<input id="database-mode" type="text" readOnly value={database.mode} />
    {database.unavailable ? <p className="warning">{label('ui.settings.database.unavailableHint')}</p> : null}
    <p className="hint small">{label('ui.settings.database.hint')}</p>
  </section>
);
