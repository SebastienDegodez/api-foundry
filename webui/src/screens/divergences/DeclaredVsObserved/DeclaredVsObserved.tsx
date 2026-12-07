import type { DivergencesViewModel } from '../useDivergencesViewModel';

type Detail = NonNullable<DivergencesViewModel['detail']>;

export type DeclaredVsObservedProps = {
  label: DivergencesViewModel['label'];
  declared: Detail['declared'];
  observed: Detail['observed'];
};

// What the contract declares of each field, beside what the traffic shows and the traces that prove it: two cards, each
// field on its own line of a code block.
export const DeclaredVsObserved = ({ label, declared, observed }: DeclaredVsObservedProps) => (
  <div className="columns">
    <section id="declared-contract" className="card" aria-labelledby="declared-contract-title">
      <h3 id="declared-contract-title">{label('ui.divergence.declaredContract')}</h3>
      <p className="intro">{label('ui.divergence.declaredContract.intro')}</p>
      <pre className="code"><code>
        {declared.map((each, index) => (
          <span key={each.key} className="line">{index > 0 ? '\n' : null}<span className="place">{each.place}</span>: {each.text}</span>
        ))}
      </code></pre>
    </section>
    <section id="observed-traffic" className="card" aria-labelledby="observed-traffic-title">
      <h3 id="observed-traffic-title">{label('ui.divergence.observedTraffic')}</h3>
      <p className="intro">{label('ui.divergence.observedTraffic.intro')}</p>
      <pre className="code"><code>
        {observed.map((each, index) => (
          <span key={each.key} className="line">{index > 0 ? '\n' : null}<span className="place">{each.place}</span>: <span className="observed">{each.text}</span></span>
        ))}
      </code></pre>
      <h4 id="observed-evidence-title">{label('ui.divergence.evidence')}</h4>
      <ul aria-labelledby="observed-evidence-title">
        {observed.map(each => (
          <li key={each.key} data-field={each.field}>
            <code className="place">{each.place}</code>
            {' '}<span className="traces">
              {each.traces.map(trace => <code key={trace.key} className="trace" title={trace.trace}>{trace.text}</code>)}
              {' '}{each.none ? <span className="muted">{each.none}</span> : null}
              {' '}{each.more ? <span className="muted">{each.more}</span> : null}
            </span>
          </li>
        ))}
      </ul>
    </section>
  </div>
);
