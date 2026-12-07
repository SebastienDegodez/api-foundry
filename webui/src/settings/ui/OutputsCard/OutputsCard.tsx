import { OutputOption } from '../OutputOption/OutputOption';
import type { SettingsViewModel } from '../useSettingsViewModel';

type OutputsCardProps = Pick<SettingsViewModel, 'label' | 'outputs'>;

export const OutputsCard = ({ label, outputs }: OutputsCardProps) => (
  <section id="outputs" className="card" aria-labelledby="outputs-title">
    <h3 id="outputs-title">{label('ui.settings.outputs')}</h3>
    <OutputOption className="option" checked={outputs.github} name={label('ui.settings.outputs.github')}
      hintId="output-github-hint" hint={outputs.githubHint} hintClassName="hint mono" />
    {' '}<OutputOption className="option" checked={outputs.zip} name={label('ui.settings.outputs.zip')}
      hintId="output-zip-hint" hint={label('ui.settings.outputs.zipHint')} hintClassName="hint" />
    {' '}<OutputOption className={outputs.azure.offered ? 'option' : 'option off'} checked={outputs.azure.offered} name={label('ui.settings.outputs.azure')}
      hintId="output-azure-hint" hint={outputs.azure.hint} hintClassName="hint" />
    {' '}<label className="field" htmlFor="output-target">{label('ui.settings.outputs.target')}</label>
    {' '}<input id="output-target" className="mono" type="text" readOnly value={outputs.target} placeholder={label('ui.settings.outputs.noRepository')} />
    <p className="hint small">{label('ui.settings.outputs.hint')}</p>
  </section>
);
