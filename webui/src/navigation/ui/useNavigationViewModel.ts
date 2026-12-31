import { useCallback } from 'react';
import { labelOf, type Labels } from '../../shared/kernel/labels';
import type { connections, NavigationEntry } from '../../shared/application/navigation';

export type NavigationViewModelInput = {
  labels: Labels;
  // What the menu holds, decided by the page frame; inside a host page the same screens are one row of tabs.
  entries: NavigationEntry[];
  inOneRow: boolean;
  onScreen: (screen: string) => void;
  // Standalone, the Connections panel under the entries: what the page read of Microcks, the repository and the traffic.
  links?: ReturnType<typeof connections> | undefined;
  onConnect?: () => void;
};

export type NavigationViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  entries: NavigationEntry[];
  inOneRow: boolean;
  onScreen: (screen: string) => void;
  links: ReturnType<typeof connections> | null;
  onConnect: () => void;
};

export const useNavigationViewModel = ({ labels, entries, inOneRow, onScreen, links, onConnect }: NavigationViewModelInput): NavigationViewModel => ({
  label: useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]),
  entries,
  inOneRow,
  onScreen,
  links: inOneRow ? null : links ?? null,
  onConnect: onConnect ?? (() => undefined)
});
