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
            disabled={technique.disabled} onChange={() => techniques.toggle(technique.code)} />
          <span>{technique.label}</span>
          {technique.note ? <span className="switched-off">{technique.note}</span> : null}
        </label>
      ))}
    </fieldset>
    <p className="caption">{label('ui.generate.valueSources')}</p>
    <p className="sources">{label('ui.generate.valueSources.order')}</p>
    <p className="caption">{label('ui.generate.seed')}</p>
    <p className="seed">{techniques.seed}</p>
  </section>
);
