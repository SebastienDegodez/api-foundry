import { TutorialLauncher } from '../TutorialLauncher/TutorialLauncher';
import { useTutorialLauncherViewModel, type TutorialLauncherViewModelInput } from '../useTutorialLauncherViewModel/useTutorialLauncherViewModel';

// Joins the ViewModel to the View; the only place that knows both.
export const TutorialLauncherScreen = (input: TutorialLauncherViewModelInput) => (
  <TutorialLauncher viewModel={useTutorialLauncherViewModel(input)} />
);
