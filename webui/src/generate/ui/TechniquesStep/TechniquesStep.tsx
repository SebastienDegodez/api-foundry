import type { GenerateViewModel } from '../useGenerateViewModel';

export type TechniquesStepProps = Pick<GenerateViewModel, 'label' | 'techniques'>;

// Zone 6: the techniques, where the values come from and the seed of the team space.
export const TechniquesStep = ({ label, techniques }: TechniquesStepProps) => (
  <section className="card">
    <h4 id="step-techniques">{label('ui.generate.step.techniques')}</h4>
    <fieldset id="techniques">
      <legend>{label('ui.techniques')}</legend>
      {techniques.items.map(technique => (
        <label key={technique.code} className="check">
          <input type="checkbox" name="technique" value={technique.code} checked={technique.checked}
            disabled={technique.off !== null} onChange={() => techniques.toggle(technique.code)} />
          <span>{technique.label}{technique.off ? <>{' '}<span className="off">· {technique.off}</span></> : null}</span>
        </label>
      ))}
    </fieldset>
    {techniques.leftOut.length > 0 ? (
      <ul id="techniques-left-out" className="left-out" aria-label={label('ui.generate.events.leftOut')}>
        {techniques.leftOut.map(reason => <li key={reason}>{reason}</li>)}
      </ul>
    ) : null}
    <p className="caption">{label('ui.generate.valueSources')}</p>
    <p className="sources">{techniques.valueSources}</p>
    <p className="caption">{label('ui.generate.seed')}</p>
    <p className="seed">{techniques.seed}</p>
  </section>
);
