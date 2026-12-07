import type { WorkflowsViewModel } from '../useWorkflowsViewModel';

export type WorkflowDocumentsProps = Pick<WorkflowsViewModel, 'label' | 'documents' | 'unread'>;

// The documents built, each with what it is built from, its steps and its status, then what Foundry did not read.
export const WorkflowDocuments = ({ label, documents, unread }: WorkflowDocumentsProps) => (
  <section id="workflow-documents" className="card" aria-labelledby="workflow-documents-title">
    <h3 id="workflow-documents-title">{label('ui.workflows.documents')}</h3>
    {documents.length === 0 ? (
      <p className="intro">{label('ui.workflows.none')}</p>
    ) : (
      <div className="scroll">
        <table>
          <thead>
            <tr>
              <th scope="col">{label('ui.workflows.workflow')}</th>
              <th scope="col">{label('ui.workflows.builtFromHeader')}</th>
              <th scope="col" className="number">{label('ui.workflows.steps')}</th>
              <th scope="col">{label('ui.workflows.status')}</th>
            </tr>
          </thead>
          <tbody>
            {documents.map(row => (
              <tr key={row.key ?? row.workflowId} data-scenario={row.scenario} data-workflow={row.workflowId} aria-current={row.selected ? 'true' : undefined}>
                <td>
                  <button type="button" className="document" onClick={row.choose}>
                    <span className="badge">ARAZZO</span> <span className="name">{row.name}</span>
                  </button>
                  {' '}{row.selected ? <span className="selected">{label('ui.workflows.selected')}</span> : null}
                </td>
                <td className="built-from">{row.builtFrom}</td>
                <td className="number">{row.steps}</td>
                <td className={`status ${row.status}`}>{row.statusText}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    )}
    {unread.map((line, index) => <p key={index} className="unread">{line}</p>)}
  </section>
);
