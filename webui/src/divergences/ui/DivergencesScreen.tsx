import type { ReactNode } from 'react';
import type { CorrectionPreview } from '../../shared/application/FoundryApi';
import { ContractCoverageScreen } from './ContractCoverageScreen';
import { DivergencesView } from './DivergencesView';
import { FollowUpScreen } from './FollowUpScreen';
import { useDivergencesViewModel, type DivergencesViewModelInput } from './useDivergencesViewModel';

// Joins the ViewModels to the Views, and to the preview of the update of a contract that replaces the zones while it is
// open; the app renders that preview, named by the crumb given. The ViewModel lives on while the preview is shown: the
// operation under review is still open on Back.
export type DivergencesScreenProps = DivergencesViewModelInput & {
  renderCorrection: (preview: CorrectionPreview, crumb: string, onBack: () => void) => ReactNode;
};

export const DivergencesScreen = ({ renderCorrection, ...input }: DivergencesScreenProps) => {
  const viewModel = useDivergencesViewModel(input);
  const { api, labels, onRefusal } = input;
  const correcting = viewModel.correcting;
  return (
    <DivergencesView
      viewModel={viewModel}
      correction={correcting ? renderCorrection(correcting, viewModel.label('ui.followUp.crumb'), viewModel.closeCorrection) : null}
      coverage={<ContractCoverageScreen labels={labels} coverage={viewModel.coverage.data} />}
      followUp={viewModel.detail ? <FollowUpScreen key={viewModel.detail.key} api={api} labels={labels} onRefusal={onRefusal} {...viewModel.detail.followUp} /> : null}
    />
  );
};
