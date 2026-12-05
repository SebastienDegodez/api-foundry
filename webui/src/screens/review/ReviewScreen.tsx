import { ReviewView } from './ReviewView';
import { useReviewViewModel, type ReviewViewModelInput } from './useReviewViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const ReviewScreen = (input: ReviewViewModelInput) => <ReviewView viewModel={useReviewViewModel(input)} />;
