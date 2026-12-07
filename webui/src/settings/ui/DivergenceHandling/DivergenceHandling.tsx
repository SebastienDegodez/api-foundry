import { ApiChip } from '../../../shared/ApiChip/ApiChip';
import type { SettingsViewModel } from '../useSettingsViewModel';

type DivergenceHandlingProps = Pick<SettingsViewModel, 'label' | 'divergences'>;

// Zone 2: shown read-only, the team folder is changed by a pull request.
export const DivergenceHandling = ({ label, divergences }: DivergenceHandlingProps) => (
  <section id="divergence-handling" className="card" aria-labelledby="divergence-handling-title">
    <h3 id="divergence-handling-title">{label('ui.settings.divergences')}</h3>
    <p className="intro">{label('ui.settings.divergences.intro')}</p>
    {divergences ? (
      <>
        <fieldset>
          <legend className="hidden">{label('ui.settings.divergences')}</legend>
          {divergences.modes.map(mode => (
            <label key={mode.mode} className="mode">
              <input type="radio" name="divergence-mode" value={mode.mode} checked={mode.checked} disabled readOnly aria-describedby={mode.hintId} />
              {' '}<span>
                <span className="name">{mode.name}</span> <span id={mode.hintId} className="hint">{mode.hint}</span>
              </span>
            </label>
          ))}
        </fieldset>

        <div className="scroll">
          <table id="divergence-overrides">
            <thead>
              <tr><th scope="col">{label('ui.settings.api')}</th><th scope="col">{label('ui.settings.override')}</th></tr>
            </thead>
            <tbody>
              {divergences.overrides.map(override => (
                <tr key={override.key}>
                  <td><ApiChip name={override.api} /></td>
                  <td>{override.mode}</td>
                </tr>
              ))}
              {divergences.noOverride ? <tr><td colSpan={2} className="muted">{divergences.noOverride}</td></tr> : null}
            </tbody>
          </table>
        </div>

        <p id="divergence-update"><span className="key">{label('ui.settings.update')}</span> {divergences.update}</p>

        <div className="scroll">
          <table id="divergence-rules">
            <thead>
              <tr><th scope="col">{label('ui.settings.rule')}</th><th scope="col">{label('ui.settings.treatment')}</th></tr>
            </thead>
            <tbody>
              {divergences.rules.map(rule => (
                <tr key={rule.key} className={rule.treatment}>
                  <td><code>{rule.rule}</code></td>
                  <td>{rule.treatmentText}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </>
    ) : null}
    <p className="hint read-only">{label('ui.settings.readOnly')}</p>
  </section>
);
