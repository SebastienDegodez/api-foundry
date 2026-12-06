import type { SettingsViewModel } from '../useSettingsViewModel';

type SpaceLanguageProps = Pick<SettingsViewModel, 'label' | 'language'>;

export const SpaceLanguage = ({ label, language }: SpaceLanguageProps) => (
  <section id="space-language" className="card wide" aria-labelledby="space-language-title">
    <h3 id="space-language-title">{label('ui.settings.language')}</h3>
    <p className="intro">{label('ui.settings.language.intro')}</p>
    <label className="field" htmlFor="space-language-choice">{label('ui.settings.language.field')}</label>
    {' '}<select id="space-language-choice" className="foundry-select narrow" value={language.value} disabled={language.disabled}
      onChange={event => language.setValue(event.target.value)}>
      {language.blankOption ? <option value="">—</option> : null}
      {language.options.map(option => <option key={option.value} value={option.value}>{option.text}</option>)}
    </select>
    {language.invalid ? <p className="refused" role="alert">{language.invalid}</p> : null}
    {language.refused ? <p className="refused" role="alert">{language.refused}</p> : null}
    <p className="hint small">{label('ui.settings.language.interface')}</p>
  </section>
);
