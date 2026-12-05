import { labelOf, type Labels } from '../../usecases/labels';
import { navigationEntries } from '../../usecases/navigation';

export type NavigationViewModelInput = {
  labels: Labels;
  screen: string;
  // Standalone, the screens are grouped as the mock-up groups them; inside a host page they are one row of tabs.
  grouped: boolean;
  onScreen: (screen: string) => void;
};

export type NavigationViewModel = ReturnType<typeof navigationEntries> & {
  label: (key: string, ...parameters: unknown[]) => string;
  grouped: boolean;
  onScreen: (screen: string) => void;
};

export function useNavigationViewModel({ labels, screen, grouped, onScreen }: NavigationViewModelInput): NavigationViewModel {
  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  return { ...navigationEntries(label, screen, grouped), label, grouped, onScreen };
}
