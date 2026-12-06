import type { SettingsViewModel } from '../useSettingsViewModel';

type MicrocksConnectionProps = Pick<SettingsViewModel, 'label' | 'microcks'>;

export const MicrocksConnection = ({ label, microcks }: MicrocksConnectionProps) => (
  <section id="microcks" className="card" aria-labelledby="microcks-title">
    <div className="title-line">
      <h3 id="microcks-title">{label('ui.settings.microcks')}</h3>
      <span id="microcks-status" className={`status ${microcks.status}`} role="status">{microcks.statusText}</span>
    </div>
    <label className="field" htmlFor="microcks-url">{label('ui.settings.microcks.url')}</label>
    {' '}<input id="microcks-url" className="mono" type="text" readOnly value={microcks.url} placeholder={label('ui.settings.microcks.none')} />
    {' '}<label className="field" htmlFor="microcks-account">{label('ui.settings.microcks.account')}</label>
    {' '}<input id="microcks-account" className="mono" type="text" readOnly value={microcks.account} />
    {microcks.unreachable ? <p className="warning">{label('ui.settings.microcks.unreachableHint')}</p> : null}
    <p className="hint small">{label('ui.settings.microcks.hint')}</p>
  </section>
);
