import { labelOf, type Labels } from '../../usecases/labels';
import { navigationEntries } from '../../usecases/navigation';

export type NavigationViewModelInput = {
  labels: Labels;
  screen: string;
  // Standalone, the screens are grouped as the mock-up groups them; inside a host page they are one row of tabs.
  grouped: boolean;
  onScreen: (screen: string) => void;
  // The Review cannot open without a proposal; its entry shows what waits for a decision.
  disabled?: Record<string, boolean>;
  counts?: Record<string, number>;
};

export type NavigationViewModel = ReturnType<typeof navigationEntries> & {
  label: (key: string, ...parameters: unknown[]) => string;
  grouped: boolean;
  onScreen: (screen: string) => void;
};

export function useNavigationViewModel({ labels, screen, grouped, onScreen, disabled, counts }: NavigationViewModelInput): NavigationViewModel {
  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  return { ...navigationEntries(label, screen, grouped, undefined, disabled, counts), label, grouped, onScreen };
}
