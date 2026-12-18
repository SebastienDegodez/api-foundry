import { ConsumerNotices } from './ConsumerNotices/ConsumerNotices';
import { ContractTrafficZone } from './ContractTrafficZone/ContractTrafficZone';
import { DecisionLog } from './DecisionLog/DecisionLog';
import { DeliveredExamples } from './DeliveredExamples/DeliveredExamples';
import { Deliveries } from './Deliveries/Deliveries';
import { FigureCard } from './FigureCard/FigureCard';
import { OverviewHeading } from './OverviewHeading/OverviewHeading';
import { OperationCoverage } from './OperationCoverage/OperationCoverage';
import { ProposedContracts } from './ProposedContracts/ProposedContracts';
import { TechniqueCoverage } from './TechniqueCoverage/TechniqueCoverage';
import type { OverviewViewModel } from './useOverviewViewModel';
import { WaitingZone } from './WaitingZone/WaitingZone';

export type OverviewViewProps = { viewModel: OverviewViewModel };

// The overview (PRD §19, Vue d'ensemble): its zones and ids. Zone 6 is the coverage of the contracts (compact), zone 7
// the coverage of the operations and of the proposal; the proposed contracts of the team space (FR-107) follow zone 6;
// the notices to the consumers of the team space (FR-303), before a merge breaks what its services call, follow the
// proposed contracts; the delivered examples journal of the team space (FR-104) closes the main column.
export const OverviewView = ({ viewModel }: OverviewViewProps) => {
  const { label } = viewModel;
  return (
    <section className="overview" aria-label={label('ui.tab.overview')}>
      <OverviewHeading tagline={viewModel.tagline} actions={viewModel.actions} />

      <WaitingZone pending={viewModel.pending} toJudge={viewModel.toJudge} label={label} />

      <div className="cards">
        <FigureCard titleId="traffic-title" title={label('ui.overview.traffic')} hint={label('ui.overview.traffic.hint')}>
          <p className="status"><span className="dot" aria-hidden="true" />{label('ui.overview.traffic.off')}</p>
        </FigureCard>
        <FigureCard titleId="contracts-title" title={label('ui.overview.contracts')} hint={viewModel.contractsHint}>
          <p id="contracts-count" className="figure">{viewModel.contractsFigure}</p>
        </FigureCard>
        <FigureCard titleId="divergences-title" title={label('ui.overview.divergences')} hint={label('ui.overview.divergences.none')}>
          <p className="figure">—</p>
        </FigureCard>
        <FigureCard titleId="built-title" title={label('ui.overview.builtBy')} hint={viewModel.builtByHint}>
          <p id="built-by-figure" className="figure">{viewModel.builtByFigure}</p>
        </FigureCard>
      </div>

      <div className="columns">
        <div className="main">
          <ContractTrafficZone traffic={viewModel.contractTraffic} mode={viewModel.mode} label={label} />
          <ProposedContracts zone={viewModel.proposedContracts} label={label} />
          <ConsumerNotices zone={viewModel.consumerNotices} label={label} />
          <OperationCoverage coverage={viewModel.operationCoverage} noCoverage={viewModel.noCoverage} label={label} />
          <DeliveredExamples journal={viewModel.deliveredExamples} label={label} />
        </div>

        <div className="side">
          <TechniqueCoverage coverage={viewModel.techniqueCoverage} noCoverage={viewModel.noCoverage} label={label} />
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
