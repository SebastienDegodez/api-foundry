import type { WorkflowsViewModel } from '../useWorkflowsViewModel';

export type CorrelationProps = Pick<WorkflowsViewModel, 'label' | 'correlation'>;

// The correlation of the traffic as Foundry reads it, to decide (§14 H9): the header, then trace_id when it is missing.
export const Correlation = ({ label, correlation }: CorrelationProps) => (
  <section id="workflow-correlation" className="card" aria-labelledby="workflow-correlation-title">
    <h3 id="workflow-correlation-title">{label('ui.workflows.correlation')}</h3>
    <p className="chips"><span className="chip warning">{label('ui.workflows.correlation.proposed')}</span></p>
    <p className="intro">{label('ui.workflows.correlation.intro')}</p>
    <label htmlFor="correlation-header" className="caps">{label('ui.workflows.correlation.header')}</label>
    {' '}<input id="correlation-header" type="text" className="field" spellCheck="false" autoComplete="off"
      placeholder={correlation.placeholder} value={correlation.header.value} disabled={correlation.header.disabled}
      onChange={event => correlation.header.set(event.target.value)} />
    <div className="fallback">
      <input id="trace-fallback" type="checkbox" checked={correlation.traceFallback.checked} disabled={correlation.traceFallback.disabled}
        onChange={event => correlation.traceFallback.set(event.target.checked)} />
      <div>
        <label htmlFor="trace-fallback" className="plain">{label('ui.workflows.correlation.fallback')}</label>
        <p className="hint">{label('ui.workflows.correlation.fallbackHint')}</p>
      </div>
    </div>
  </section>
);
