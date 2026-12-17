// The Settings screen (PRD §19), zones 1 to 7: markup only, every text and condition comes from the ViewModel.
import { ChangePreview } from './ChangePreview/ChangePreview';
import { DivergenceHandling } from './DivergenceHandling/DivergenceHandling';
import { DatabaseConnection } from './DatabaseConnection/DatabaseConnection';
import { MicrocksConnection } from './MicrocksConnection/MicrocksConnection';
import { OutputsCard } from './OutputsCard/OutputsCard';
import { Retention } from './Retention/Retention';
import { SettingsHeading } from './SettingsHeading/SettingsHeading';
import { SpaceLanguage } from './SpaceLanguage/SpaceLanguage';
import type { SettingsViewModel } from './useSettingsViewModel';

export type SettingsViewProps = { viewModel: SettingsViewModel };

export const SettingsView = ({ viewModel: vm }: SettingsViewProps) => {
  const { label, divergences, outputs, language, retention, microcks, database, change } = vm;
  return (
    <section id="settings" className="settings" aria-labelledby="settings-title">
      <SettingsHeading label={label} intro={vm.intro} save={vm.save} />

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
