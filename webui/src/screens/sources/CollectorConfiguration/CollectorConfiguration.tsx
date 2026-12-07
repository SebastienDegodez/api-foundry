import type { SourcesViewModel } from '../useSourcesViewModel';

export type CollectorConfigurationProps = { label: SourcesViewModel['label']; collector: string };

// The configuration of a standard Collector (zone 4) and the guardrail it keeps.
export const CollectorConfiguration = ({ label, collector }: CollectorConfigurationProps) => (
  <section id="collector-configuration" className="zone card" aria-labelledby="collector-title">
    <h3 id="collector-title">{label('ui.sources.collector')}</h3>
    <p>{label('ui.sources.collector.intro')}</p>
    <pre className="configuration"><code>{collector}</code></pre>
    <h4>{label('ui.sources.guardrails')}</h4>
    <label className="guardrail">
      <input type="checkbox" checked disabled readOnly />
      {' '}{label('ui.sources.guardrail.serverSpans')}
    </label>
  </section>
);
