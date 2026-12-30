import type { ReactNode } from 'react';
import type { CorrectionPreview } from '../../shared/kernel/foundry';
import { DivergenceDetail } from './DivergenceDetail/DivergenceDetail';
import { FollowUpScreen } from './FollowUpScreen';
import { useDivergenceReviewViewModel, type DivergenceReviewViewModelInput } from './useDivergenceReviewViewModel';
import type { FollowUpViewModelInput } from './useFollowUpViewModel';

// Joins the ViewModels to the Views, and to the preview of the update of a contract that replaces them while it is open; the
// app renders that preview. The ViewModel lives on meanwhile: the operation is still under review on Back.
export type DivergenceReviewScreenProps = DivergenceReviewViewModelInput & Pick<FollowUpViewModelInput, 'api' | 'onRefusal'> & {
  renderCorrection: (preview: CorrectionPreview, onBack: () => void) => ReactNode;
};

export const DivergenceReviewScreen = ({ api, onRefusal, renderCorrection, ...input }: DivergenceReviewScreenProps) => {
  const viewModel = useDivergenceReviewViewModel(input);
  if (viewModel.correcting) {
    return renderCorrection(viewModel.correcting, viewModel.closeCorrection);
  }
  return (
    <div id="divergences" className="divergences">
      <DivergenceDetail label={viewModel.label} detail={viewModel}
        followUp={<FollowUpScreen api={api} labels={input.labels} onRefusal={onRefusal} {...viewModel.followUp} />} />
    </div>
  );
};
