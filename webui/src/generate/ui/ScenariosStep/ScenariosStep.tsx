import type { GenerateViewModel } from '../useGenerateViewModel';

export type ScenariosStepProps = Pick<GenerateViewModel, 'label' | 'scenarios'>;

// Zone 5 (E1.3): the Gherkin scenarios, each read against the contract before it is sent.
export const ScenariosStep = ({ label, scenarios }: ScenariosStepProps) => (
  <section className="card" aria-labelledby="step-scenarios">
    <h4 id="step-scenarios">{label('ui.generate.step.scenarios')}</h4>
    <ul id="scenario-files" className="scenario-files">
      {scenarios.rows.map(entry => (
        <li key={entry.path} className={`feature ${entry.state}`} data-feature={entry.path}>
          {entry.state === 'accepted' ? (
            <>
              <label className="check">
                <input type="checkbox" checked={entry.chosen} onChange={() => scenarios.toggle(entry.path)} />
                <code>{entry.path}</code>
              </label>
              <p className="feature-summary">{entry.summary}</p>
            </>
          ) : (
            <>
              <code className="feature-path">{entry.path}</code>
              <p className={entry.state === 'refused' ? 'feature-refusal' : 'feature-summary'}
                role={entry.state === 'refused' ? 'alert' : undefined}>{entry.summary}</p>
            </>
          )}
        </li>
      ))}
    </ul>
    <label className={`drop${scenarios.ready ? '' : ' disabled'}`}>
      <span>{label('ui.generate.scenarios.drop')}</span>
      {' '}<input id="features" key={scenarios.inputKey} type="file" accept=".feature" multiple disabled={!scenarios.ready}
        aria-label={label('ui.generate.scenarios.files')}
        onChange={event => scenarios.attach([...(event.target.files ?? [])])} />
    </label>
    {scenarios.unavailable ? <p id="scenarios-unavailable" className="zone-hint">{scenarios.unavailable}</p> : null}
    {scenarios.hint === 'chooseContract' ? (
      <p className="zone-hint">{label('ui.generate.scenarios.chooseContract')}</p>
    ) : null}
    {scenarios.hint === 'techniques' ? (
      <p id="scenarios-techniques" className="zone-hint">{label('ui.generate.scenarios.techniques')}</p>
    ) : null}
  </section>
);
