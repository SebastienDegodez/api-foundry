import type { ReactNode } from 'react';
import { OperationPageView, type OperationPageViewProps } from '../OperationPageView/OperationPageView';
import { ChannelScreen } from '../ChannelScreen/ChannelScreen';
import { GraphQlOperationScreen } from '../GraphQlOperationScreen/GraphQlOperationScreen';
import { GraphQlOperationsScreen } from '../GraphQlOperationsScreen/GraphQlOperationsScreen';
import { GrpcMethodScreen } from '../GrpcMethodScreen/GrpcMethodScreen';
import { GrpcMethodsScreen } from '../GrpcMethodsScreen/GrpcMethodsScreen';
import { TryOnMockScreen } from '../TryOnMockScreen/TryOnMockScreen';
import { useOperationPageViewModel, type OperationPageViewModelInput } from '../useOperationPageViewModel/useOperationPageViewModel';

// Joins the ViewModels to the Views; the only place that knows both. The panel « Essayer » is built for the operation
// chosen once its trial is open, its channel for that of an Events API, and what its schema says for a GraphQL one and its contract for a gRPC one, whose pages list the operations until one is chosen; the trial is keyed by the operation, so that another operation starts it again. The content of the tab
// « Changements » comes from app/, which joins the changes of the API to its page (EP-001-S24), and so does the content of
// the tab « SDK » (EP-004-S02), of the tab « Partenaires » (FR-601), the visibility of the API beside its name (A5.2)
// and its claim by the team space of the person (A4.4).
export type OperationPageScreenProps = Omit<OperationPageViewModelInput, 'changes' | 'sdk' | 'partners' | 'guides' | 'agent'> & {
  changesPanel?: ReactNode; sdkPanel?: ReactNode; partnersPanel?: ReactNode; visibilityPanel?: ReactNode; recettePanel?: ReactNode;
  // The points of the contract, first in the tab « Qualité ».
  scorePanel?: ReactNode;
  // None, and no tab « Guides », when the API has no guide.
  guidesPanel?: ReactNode;
  // None, and no tab « Agent », when no agent serves the API.
  agentPanel?: ReactNode;
  claimPanels?: NonNullable<OperationPageViewProps['claimPanels']> | null;
};

export const OperationPageScreen = ({ changesPanel = null, sdkPanel = null, partnersPanel = null, visibilityPanel = null, recettePanel = null, scorePanel = null, claimPanels = null, guidesPanel = null, agentPanel = null, ...input }: OperationPageScreenProps) => {
  const viewModel = useOperationPageViewModel({ ...input, changes: changesPanel !== null, sdk: sdkPanel !== null, partners: partnersPanel !== null, guides: guidesPanel !== null, agent: agentPanel !== null });
  const trialPanel = viewModel.trial && viewModel.operation && viewModel.contractOfTrial ? (
    <TryOnMockScreen key={viewModel.operation.name} api={input.api} name={input.name} operation={viewModel.operation.name} contract={viewModel.contractOfTrial}
      trial={viewModel.trial} labels={input.labels} onClose={viewModel.closeTrial} />
  ) : null;
  const channelPanel = viewModel.events && viewModel.operation ? (
    <ChannelScreen api={input.api} name={input.name} operation={viewModel.operation.name} labels={input.labels} onRefusal={input.onRefusal} />
  ) : null;
  const graphQlOperation = viewModel.operation ? (
    <GraphQlOperationScreen api={input.api} name={input.name} operation={viewModel.operation.name} labels={input.labels} onRefusal={input.onRefusal} />
  ) : null;
  const graphQlPanel = viewModel.chosen === null ? (
    <GraphQlOperationsScreen api={input.api} name={input.name} labels={input.labels} onRefusal={input.onRefusal} onChoose={viewModel.choose} />
  ) : graphQlOperation;
  const grpcMethod = viewModel.operation ? (
    <GrpcMethodScreen api={input.api} name={input.name} method={viewModel.operation.name} labels={input.labels} onRefusal={input.onRefusal} />
  ) : null;
  const grpcPanel = viewModel.chosen === null ? (
    <GrpcMethodsScreen api={input.api} name={input.name} labels={input.labels} onRefusal={input.onRefusal} onChoose={viewModel.choose} />
  ) : grpcMethod;
  const contractPanel = viewModel.grpc ? grpcPanel : channelPanel;
  const protocolPanel = viewModel.graphQl ? graphQlPanel : contractPanel;
  return <OperationPageView viewModel={viewModel} trialPanel={trialPanel} protocolPanel={protocolPanel} changesPanel={changesPanel} sdkPanel={sdkPanel} partnersPanel={partnersPanel}
    visibilityPanel={visibilityPanel} recettePanel={recettePanel} scorePanel={scorePanel} claimPanels={claimPanels} guidesPanel={guidesPanel} agentPanel={agentPanel} />;
};
