import { AuditCorrectionScreen, type AuditCorrectionScreenProps } from '../../correction/ui/AuditCorrectionScreen';
import { reviewOf } from '../../divergences/application/divergences';
import { DivergenceReviewScreen, type DivergenceReviewScreenProps } from '../../divergences/ui/DivergenceReviewScreen';
import type { Divergences } from '../../divergences/ui/useDivergences';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';

export type DivergenceExaminationProps = Pick<DivergenceReviewScreenProps, 'labels' | 'onBack' | 'onRefusal'> & {
  api: DivergenceReviewScreenProps['api'] & AuditCorrectionScreenProps['api'] & Pick<FoundryApi, 'openDivergenceContractUpdate'>;
  saveFile: AuditCorrectionScreenProps['saveFile'];
  divergences: Divergences;
  // The key of the divergence examined.
  divergence: string;
};

// A divergence of the traffic where the person decides about it, and the preview of the update of the contract that takes
// its place while it is open.
export const DivergenceExamination = ({ api, labels, saveFile, divergences, divergence, onBack, onRefusal }: DivergenceExaminationProps) => {
  const review = reviewOf(divergences.list, divergence);
  return review && (
    <DivergenceReviewScreen api={api} labels={labels} operation={review.operation} first={review.index} followUps={divergences.followUps}
      onAnswered={divergences.answered} onBack={onBack} onRefusal={onRefusal}
      renderCorrection={(preview, back) => (
        <AuditCorrectionScreen key={preview.contract + preview.digest} api={api} labels={labels} preview={preview} saveFile={saveFile} onBack={back}
          openPullRequest={shown => api.openDivergenceContractUpdate(shown)} />
      )} />
  );
};
