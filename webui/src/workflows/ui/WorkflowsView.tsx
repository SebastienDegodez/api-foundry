import { Correlation } from './Correlation/Correlation';
import { SourceCard } from './SourceCard/SourceCard';
import { SourceFile } from './SourceFile/SourceFile';
import { WorkflowDetail } from './WorkflowDetail/WorkflowDetail';
import { WorkflowDocuments } from './WorkflowDocuments/WorkflowDocuments';
import { WorkflowsHeading } from './WorkflowsHeading/WorkflowsHeading';
import type { WorkflowsViewModel } from './useWorkflowsViewModel';

export type WorkflowsViewProps = { viewModel: WorkflowsViewModel };

const CONTRACT = '.yaml,.yml,.json';

// The Workflows screen (PRD §19, Workflows): markup only, everything it shows comes ready from the ViewModel.
export const WorkflowsView = ({ viewModel: vm }: WorkflowsViewProps) => {
  const { label, gherkin, arazzo, traffic, detail } = vm;
  return (
    <section id="workflows" className="workflows" aria-label={label('ui.tab.workflows')}>
      <WorkflowsHeading label={label} ways={vm.ways} />

      {gherkin ? (
        <SourceCard id="gherkin-sources" title={label('ui.workflows.fromGherkin')} intro={label('ui.workflows.sources.intro')}
          action={{ id: 'build-workflows', text: label('ui.workflows.build'), ...gherkin.build }}>
          <SourceFile id="workflow-contract" text={label('ui.workflows.contract')} accept={CONTRACT} disabled={gherkin.contract.disabled}
            label={label} onChoose={files => gherkin.contract.choose(files[0] ?? null)} />
          <SourceFile id="workflow-features" text={label('ui.workflows.features')} accept=".feature" multiple disabled={gherkin.features.disabled}
            label={label} onChoose={files => gherkin.features.choose(files)} />
        </SourceCard>
      ) : null}

      {arazzo ? (
        <SourceCard id="arazzo-sources" title={label('ui.workflows.fromArazzo')} intro={label('ui.workflows.arazzo.intro')}
          action={{ id: 'complete-examples', text: label('ui.workflows.arazzo.complete'), changes: true, ...arazzo.complete }}>
          <SourceFile id="arazzo-contract" text={label('ui.workflows.contract')} accept={CONTRACT} disabled={arazzo.contract.disabled}
            label={label} onChoose={files => arazzo.contract.choose(files[0] ?? null)} />
          <SourceFile id="arazzo-document" text={label('ui.workflows.arazzo.file')} accept={CONTRACT} disabled={arazzo.document.disabled}
            label={label} onChoose={files => arazzo.document.choose(files[0] ?? null)} />
        </SourceCard>
      ) : null}

      {traffic ? (
        <SourceCard id="traffic-sources" title={label('ui.workflows.fromTraffic')} intro={label('ui.workflows.traffic.intro')}
          action={{ id: 'build-traffic-workflows', text: label('ui.workflows.traffic.build'), ...traffic.build }}>
          <SourceFile id="traffic-contract" text={label('ui.workflows.contract')} accept={CONTRACT} disabled={traffic.contract.disabled}
            label={label} onChoose={files => traffic.contract.choose(files[0] ?? null)} />
        </SourceCard>
      ) : null}

      <div className="zones">
        <WorkflowDocuments label={label} documents={vm.documents} unread={vm.unread} />
        {detail ? <WorkflowDetail label={label} detail={detail} /> : null}
      </div>

      <Correlation label={label} correlation={vm.correlation} />
    </section>
  );
};
