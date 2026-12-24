import { ChangeButton } from '../../../../shared/ChangeButton/ChangeButton';
import type { ContextViewModel } from '../../useContextViewModel';

export type ThresholdSliderProps = {
  label: ContextViewModel['label'];
  threshold: NonNullable<ContextViewModel['zones']>['ai']['threshold'];
};

// The confidence threshold of the space, previewed as the pull request on its configuration.
export const ThresholdSlider = ({ label, threshold }: ThresholdSliderProps) => (
  <section className="threshold" aria-labelledby="threshold-heading">
    <h4 id="threshold-heading">{label('ui.context.threshold')}</h4>
    <div className="slider">
      <label className="hidden" htmlFor="threshold">{label('ui.context.threshold')}</label>
      {' '}<input id="threshold" type="range" min="0" max="1" step="0.01" value={threshold.value} disabled={threshold.disabled}
        onChange={event => threshold.setValue(event.target.value)} />
      <output htmlFor="threshold">{threshold.output}</output>
    </div>
    {threshold.invalid ? <p className="refused" role="alert">{threshold.invalid}</p> : null}
    <p className="hint">{label('ui.context.thresholdHint')}</p>
    <ChangeButton className="primary" disabled={threshold.disabled} onClick={threshold.preview}>{label('ui.context.previewPullRequest')}</ChangeButton>
    {threshold.refused ? <p className="refused" role="alert">{threshold.refused}</p> : null}
  </section>
);
