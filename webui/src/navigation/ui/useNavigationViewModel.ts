import { useCallback } from 'react';
import { labelOf, type Labels } from '../../shared/application/labels';
import { navigationEntries, type connections } from '../../shared/application/navigation';

export type NavigationViewModelInput = {
  labels: Labels;
  screen: string;
  // Standalone, the screens are grouped as the mock-up groups them; inside a host page they are one row of tabs.
  grouped: boolean;
  onScreen: (screen: string) => void;
  // The Review cannot open without a proposal; its entry shows what waits for a decision.
  disabled?: Record<string, boolean>;
  counts?: Record<string, number>;
  // Standalone, the Connections panel under the entries: what the page read of Microcks, the repository and the traffic.
  links?: ReturnType<typeof connections> | undefined;
  onConnect?: () => void;
};

export type NavigationViewModel = ReturnType<typeof navigationEntries> & {
  label: (key: string, ...parameters: unknown[]) => string;
  grouped: boolean;
  onScreen: (screen: string) => void;
  links: ReturnType<typeof connections> | null;
  onConnect: () => void;
};

export const useNavigationViewModel = ({ labels, screen, grouped, onScreen, disabled, counts, links, onConnect }: NavigationViewModelInput): NavigationViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  return {
    ...navigationEntries(label, screen, grouped, undefined, disabled, counts), label, grouped, onScreen,
    links: grouped ? links ?? null : null,
    onConnect: onConnect ?? (() => undefined)
  };
};
