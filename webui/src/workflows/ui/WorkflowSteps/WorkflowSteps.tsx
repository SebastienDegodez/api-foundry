import type { WorkflowDetail } from '../useWorkflowsViewModel';

export type WorkflowStepsProps = Pick<WorkflowDetail, 'steps'>;

// The steps of the workflow chosen: each with its operation, example, the identifiers it gives and takes and its success
// criteria, or why it is flagged (E3.1 to E3.4).
export const WorkflowSteps = ({ steps }: WorkflowStepsProps) => (
  <ol className="steps">
    {steps.map(step => (
      <li key={step.position} className={`step${step.flag ? ' flagged' : ''}`}>
        <span className="position">{step.position}</span>
        <div>
          {step.flag ? (
            <>
              <p className="text">{step.text}</p>
              <p className="flag" data-flag={step.flag}>! {step.flagText}</p>
            </>
          ) : (
            <>
              <code className="operation">{step.method} {step.path}</code>
              <p className="example">
                {step.example}
                {step.reuse ? <>{' '}<span className={`chip reuse ${step.reuse}`}>{step.reuseText}</span></> : null}
              </p>
              {(step.values ?? []).map((value, index) => <p key={index} className="value">{value}</p>)}
              {(step.inputs ?? []).map((input, index) => <p key={index} className="input">{input}</p>)}
              {(step.outputs ?? []).map((output, index) => <code key={index} className="output">{output}</code>)}
              {step.criteria ? <p className="criteria">{step.criteria}</p> : null}
            </>
          )}
        </div>
      </li>
    ))}
  </ol>
);
