import { QualityView } from '../QualityView/QualityView';
import { useQualityViewModel, type QualityViewModelInput } from '../useQualityViewModel/useQualityViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const QualityScreen = (input: QualityViewModelInput) => <QualityView viewModel={useQualityViewModel(input)} />;
