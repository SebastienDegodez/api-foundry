import type { ContextViewModel } from '../useContextViewModel';
import { ThresholdSlider } from './ThresholdSlider/ThresholdSlider';

export type AiCardProps = {
  label: ContextViewModel['label'];
  ai: NonNullable<ContextViewModel['zones']>['ai'];
};

// The AI engines the space may use, the one it uses, and its confidence threshold.
export const AiCard = ({ label, ai }: AiCardProps) => (
  <section id="ai-optional" className="card" aria-labelledby="ai-heading">
    <h3 id="ai-heading">{label('ui.context.ai')}</h3>
    <p className="hint">
      {label('ui.context.ai.intro')} {label('ui.context.ai.administered')}{' '}
      {' '}<a href={ai.administration.href} onClick={ai.administration.open}>{label('ui.context.ai.administration')}</a>
      {label('ui.context.ai.administeredAfter')}
    </p>
    {ai.engines ? (
      <>
        <table id="ai-engines" aria-labelledby="ai-heading">
          <thead>
            <tr>
              <th scope="col">{label('ui.context.ai.engine')}</th>
              <th scope="col">{label('ui.context.ai.forThisSpace')}</th>
            </tr>
          </thead>
          <tbody>
            {ai.engines.rows.map(row => (
              <tr key={row.key} className={row.used ? 'used' : undefined}>
                <td>
                  {row.name}
                  {row.model ? <><br /><code className="model">{row.model}</code></> : null}
                </td>
                <td>
                  <label className="use"><input type="radio" name="ai-engine" checked={row.used} disabled /> {row.useText}</label>
                  {row.noneHint ? <> <span className="hint">{label('ui.context.ai.noneHint')}</span></> : null}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        <p className="hint">{label('ui.context.ai.choose')}</p>
      </>
    ) : null}
    <ThresholdSlider label={label} threshold={ai.threshold} />
  </section>
);
