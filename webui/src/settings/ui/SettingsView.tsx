// The Settings screen (PRD §19), zones 1 to 7: markup only, every text and condition comes from the ViewModel. Who may not change
// the settings (« Team context: Manage », A2.2) sees them all, with the reason.
import { useContext } from 'react';
import { ReadOnlyReason } from '../../shared/ChangeButton/ChangeButton';
import { ChangePreview } from './ChangePreview/ChangePreview';
import { DivergenceHandling } from './DivergenceHandling/DivergenceHandling';
import { DatabaseConnection } from './DatabaseConnection/DatabaseConnection';
import { MicrocksConnection } from './MicrocksConnection/MicrocksConnection';
import { OutputsCard } from './OutputsCard/OutputsCard';
import { Retention } from './Retention/Retention';
import { SettingsHeading } from './SettingsHeading/SettingsHeading';
import { SpaceLanguage } from './SpaceLanguage/SpaceLanguage';
import type { SettingsViewModel } from './useSettingsViewModel';

const MISSING_RIGHT = 'settings-missing-right';

export type SettingsViewProps = { viewModel: SettingsViewModel };

export const SettingsView = ({ viewModel: vm }: SettingsViewProps) => {
  const { label, divergences, outputs, language, retention, microcks, database, change } = vm;
  // A reader of the space is already told that they only read it.
  const inherited = useContext(ReadOnlyReason);
  const missingRight = inherited ? null : vm.missingRight;
  return (
    <section id="settings" className="settings" aria-labelledby="settings-title">
      <ReadOnlyReason value={inherited ?? (missingRight ? MISSING_RIGHT : null)}>
        <SettingsHeading label={label} intro={vm.intro} save={vm.save} />
      </ReadOnlyReason>
      {missingRight ? <p id={MISSING_RIGHT} className="missing-right">{missingRight}</p> : null}

      <div className="zones">
        <DivergenceHandling label={label} divergences={divergences} />
        <OutputsCard label={label} outputs={outputs} />
        <SpaceLanguage label={label} language={language} />
        <Retention label={label} retention={retention} />
        <MicrocksConnection label={label} microcks={microcks} />
        <DatabaseConnection label={label} database={database} />
      </div>

      {change ? <ChangePreview label={label} change={change} /> : null}
    </section>
  );
};
