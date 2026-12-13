import { TutorialView } from '../TutorialView/TutorialView';
import { useTutorialViewModel, type TutorialViewModelInput } from '../useTutorialViewModel/useTutorialViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const TutorialScreen = (input: TutorialViewModelInput) => (
  <TutorialView viewModel={useTutorialViewModel(input)} />
);
