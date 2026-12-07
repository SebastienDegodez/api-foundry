import { ContractLinks } from '../ContractLinks/ContractLinks';
import type { WorkflowDetail, WorkflowsViewModel } from '../useWorkflowsViewModel';

export type WorkflowOutcomeProps = Pick<WorkflowsViewModel, 'label'> & Pick<WorkflowDetail, 'outcome'>;

// What can be done with the workflow chosen: review the new examples of an Arazzo, preview a file built with its checks
// (E1.10) and download it, or nothing when it is not built.
export const WorkflowOutcome = ({ label, outcome }: WorkflowOutcomeProps) =>
  outcome.kind === 'completion' ? (
    outcome.review ? (
      <p className="actions">
        <button type="button" id="review-arazzo-examples" className="primary"
          onClick={outcome.review.run}>{label('ui.workflows.arazzo.review')}</button>
      </p>
    ) : (
      <p className="intro" id="nothing-new">{label('ui.workflows.arazzo.nothingNew')}</p>
    )
  ) : outcome.kind === 'built' ? (
    <>
      <p className="actions">
        <button type="button" id="preview-workflow" className="primary" aria-expanded={outcome.preview.expanded}
          onClick={outcome.preview.toggle}>{label('ui.workflows.preview')}</button>
        {' '}<button type="button" id="download-workflow" className="secondary" disabled={outcome.preview.download.disabled}
          onClick={outcome.preview.download.run}>{label('ui.workflows.download')}</button>
      </p>
      {outcome.preview.shown ? (
        <section id="workflow-preview" aria-labelledby="workflow-preview-title">
          <h4 id="workflow-preview-title">{outcome.preview.shown.title}</h4>
          <table id="workflow-checks">
            <tbody>
              {outcome.preview.shown.checks.map(check => (
                <tr key={check.check} data-check={check.check}>
                  <td>{check.name}</td>
                  <td className={`outcome ${check.outcome}`}>{check.result}</td>
                </tr>
              ))}
            </tbody>
          </table>
          <pre id="workflow-document">{outcome.preview.shown.document}</pre>
          {outcome.preview.shown.links ? <ContractLinks links={outcome.preview.shown.links} label={label} /> : null}
        </section>
      ) : null}
    </>
  ) : (
    <p className="status not-built">{label('ui.workflows.notBuilt')}</p>
  );
