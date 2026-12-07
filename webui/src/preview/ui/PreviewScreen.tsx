import { PreviewView } from './PreviewView';
import { usePreviewViewModel, type PreviewViewModelInput } from './usePreviewViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const PreviewScreen = (input: PreviewViewModelInput) => <PreviewView viewModel={usePreviewViewModel(input)} />;
