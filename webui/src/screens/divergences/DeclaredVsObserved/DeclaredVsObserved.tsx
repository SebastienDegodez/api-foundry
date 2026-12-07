import { Fragment } from 'react';
import type { DivergencesViewModel } from '../useDivergencesViewModel';

type Detail = NonNullable<DivergencesViewModel['detail']>;

export type DeclaredVsObservedProps = {
  label: DivergencesViewModel['label'];
  declared: Detail['declared'];
  observed: Detail['observed'];
};

// What the contract declares of each field, beside what the traffic shows and the traces that prove it.
export const DeclaredVsObserved = ({ label, declared, observed }: DeclaredVsObservedProps) => (
  <div className="columns">
    <section id="declared-contract" aria-labelledby="declared-contract-title">
      <h4 id="declared-contract-title">{label('ui.divergence.declaredContract')}</h4>
      <p className="intro">{label('ui.divergence.declaredContract.intro')}</p>
      <dl>
        {declared.map(each => (
          <Fragment key={each.key}>
            <dt><code>{each.place}</code></dt>
            <dd>{each.text}</dd>
          </Fragment>
        ))}
      </dl>
    </section>
    <section id="observed-traffic" aria-labelledby="observed-traffic-title">
      <h4 id="observed-traffic-title">{label('ui.divergence.observedTraffic')}</h4>
      <p className="intro">{label('ui.divergence.observedTraffic.intro')}</p>
      <ul>
        {observed.map(each => (
          <li key={each.key} data-field={each.field}>
            <code>{each.place}</code>
            {' '}<span className="observed">{each.text}</span>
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
