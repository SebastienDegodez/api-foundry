import { ConsumerNotices } from './ConsumerNotices/ConsumerNotices';
import { ContractEvolutions } from './ContractEvolutions/ContractEvolutions';
import { DecisionLog } from './DecisionLog/DecisionLog';
import { DeliveredExamples } from './DeliveredExamples/DeliveredExamples';
import { Deliveries } from './Deliveries/Deliveries';
import { OverviewHeading } from './OverviewHeading/OverviewHeading';
import { OperationCoverage } from './OperationCoverage/OperationCoverage';
import { ProposedContracts } from './ProposedContracts/ProposedContracts';
import { SentEvolutions } from './SentEvolutions/SentEvolutions';
import { TechniqueCoverage } from './TechniqueCoverage/TechniqueCoverage';
import type { OverviewViewModel } from './useOverviewViewModel';
import { WaitingZone } from './WaitingZone/WaitingZone';

export type OverviewViewProps = { viewModel: OverviewViewModel };

// The overview (PRD §19, Vue d'ensemble): what waits for the team first, with its one main action, and beside it what the team
// delivered and decided. Below, what else may ask for a decision (the changes of contracts agents propose, FR-204; the proposed contracts, FR-107; what became of the changes its own agents proposed; the notices to the consumers,
// FR-303) and the coverage of the proposal open in the page, each only when it has something to say; then the examples delivered.
export const OverviewView = ({ viewModel }: OverviewViewProps) => {
  const { label, contractEvolutions, proposedContracts, sentEvolutions, consumerNotices, operationCoverage, techniqueCoverage } = viewModel;
  return (
    <section className="overview" aria-label={label('ui.tab.overview')}>
      <OverviewHeading title={label('ui.tab.overview')} subtitle={viewModel.subtitle} />
      <div className="columns">
        <div className="main">
          <WaitingZone label={label} waiting={viewModel.waiting} />
          {contractEvolutions ? <ContractEvolutions zone={contractEvolutions} label={label} /> : null}
          {proposedContracts ? <ProposedContracts zone={proposedContracts} label={label} /> : null}
          {sentEvolutions ? <SentEvolutions zone={sentEvolutions} label={label} /> : null}
          {consumerNotices ? <ConsumerNotices zone={consumerNotices} label={label} /> : null}
          {operationCoverage ? <OperationCoverage coverage={operationCoverage} label={label} /> : null}
          <DeliveredExamples journal={viewModel.deliveredExamples} label={label} />
        </div>
        <div className="side">
          {techniqueCoverage ? <TechniqueCoverage coverage={techniqueCoverage} label={label} /> : null}
          <Deliveries
            pullRequests={viewModel.pullRequests}
            archives={viewModel.archives}
            noDelivery={viewModel.noDelivery}
            label={label}
          />
          <DecisionLog log={viewModel.log} teamRule={viewModel.teamRule} mergeRule={viewModel.mergeRule} label={label} />
        </div>
      </div>
    </section>
  );
};
