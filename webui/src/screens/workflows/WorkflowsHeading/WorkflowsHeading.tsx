import type { WorkflowsViewModel } from '../useWorkflowsViewModel';

export type WorkflowsHeadingProps = Pick<WorkflowsViewModel, 'label' | 'ways'>;

// The heading of the Workflows screen: its title and the three ways to build, each opening its sources.
export const WorkflowsHeading = ({ label, ways }: WorkflowsHeadingProps) => (
  <header className="zone heading">
    <div>
      <h2>{label('ui.workflows.title')}</h2>
      <p>{label('ui.workflows.intro')}</p>
    </div>
    <div className="ways">
      {ways.map(way => (
        <button key={way.key} type="button" id={way.id} className={way.recommended ? 'primary' : 'secondary'} aria-expanded={way.expanded}
          disabled={way.disabled} onClick={way.toggle}>{way.text}</button>
      ))}
    </div>
  </header>
);
