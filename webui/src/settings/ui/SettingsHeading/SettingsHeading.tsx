import { ChangeButton } from '../../../shared/ChangeButton/ChangeButton';
import type { SettingsViewModel } from '../useSettingsViewModel';

type SettingsHeadingProps = Pick<SettingsViewModel, 'label' | 'intro' | 'save'>;

export const SettingsHeading = ({ label, intro, save }: SettingsHeadingProps) => (
  <header className="heading">
    <div>
      <h2 id="settings-title">{label('ui.settings.heading')}</h2>
      <p>{intro}</p>
    </div>
    <div className="save">
      <ChangeButton className="primary" onClick={save.run} disabled={save.disabled}>
        {label('ui.settings.save')}
      </ChangeButton>
      {save.unchanged ? <p className="hint" role="status">{save.unchanged}</p> : null}
    </div>
  </header>
);
