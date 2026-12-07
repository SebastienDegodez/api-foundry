import { WorkflowOutcome } from '../WorkflowOutcome/WorkflowOutcome';
import { WorkflowSteps } from '../WorkflowSteps/WorkflowSteps';
import type { WorkflowDetail as Detail, WorkflowsViewModel } from '../useWorkflowsViewModel';

export type WorkflowDetailProps = Pick<WorkflowsViewModel, 'label'> & { detail: Detail };

// The workflow chosen: whether its structure is validated, its steps, its variants, then what can be done with it.
export const WorkflowDetail = ({ label, detail }: WorkflowDetailProps) => (
  <section id="workflow-detail" className="card" aria-labelledby="workflow-detail-title">
    <h3 id="workflow-detail-title">{detail.title}</h3>
    <p className="chips">
      {detail.validated ? <span className="chip" id="structure-validated">{label('ui.workflows.validated')}</span> : null}
      <span className="chip warning">{label('ui.workflows.notInMicrocks')}</span>
      {' '}{detail.needsReview ? <span className="chip warning" id="needs-review">{label('ui.workflows.needsReview')}</span> : null}
    </p>
    <WorkflowSteps steps={detail.steps} />
    {detail.variants.length ? (
      <section id="workflow-variants" aria-labelledby="workflow-variants-title">
        <h4 id="workflow-variants-title">{label('ui.workflows.variants')}</h4>
        <ul>{detail.variants.map((variant, index) => <li key={index}>{variant}</li>)}</ul>
      </section>
    ) : null}
    <WorkflowOutcome label={label} outcome={detail.outcome} />
  </section>
);
