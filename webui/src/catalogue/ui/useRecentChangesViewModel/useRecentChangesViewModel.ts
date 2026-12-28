// The ViewModel of « Changements », a page of the portal (EP-001-S17, FR-301, NFR-03), standalone only: the recent changes
// of the catalogue, each comparison Foundry kept, the most recent first, then the divergences no team accepted, and from each
// line the « Changements » page of its API. Read only: the page reads what the last pass of the projection kept. A refusal
// is shown by the shell; an answer is dropped once the page is closed.
import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import type { Catalogue } from '../../../shared/kernel/foundry';
import type { CatalogueGateway } from '../../application/CatalogueGateway';
import { recentChangeLines, recentDivergenceLines, type RecentChangeLine, type RecentDivergenceLine } from '../../application/catalogue';
import { changeText } from '../../../shared/kernel/changes';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';

export type RecentChangesViewModelInput = {
  api: CatalogueGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Opens the « Changements » page of an API, by its name.
  onChanges: (api: string) => void;
};

export type RecentChangesViewModel = {
  // The title of the page, the name of its entry in the top bar of the portal, and the title of its panel.
  title: string;
  panel: string;
  // Once the catalogue is read.
  lines: RecentChangeLine[] | null;
  // The divergences no team accepted, the most recently seen first (EP-001-S21); none before the catalogue is read.
  divergences: RecentDivergenceLine[] | null;
  // When Foundry kept neither comparison nor divergence.
  empty: string | null;
  openChanges: (api: string) => void;
};

export function useRecentChangesViewModel({ api, labels, onRefusal, onChanges }: RecentChangesViewModelInput): RecentChangesViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [catalogue, setCatalogue] = useState<Catalogue | null>(null);

  useEffect(() => {
    let open = true;
    api.catalogue({ scope: 'all', protocol: null, state: null }).then(
      read => open && setCatalogue(read),
      error => open && reportRefusal(refusalOf(error))
    );
    return () => {
      open = false;
    };
  }, [api]);

  return {
    title: label('ui.tab.changes'),
    panel: label('ui.catalogue.recent.title'),
    lines: catalogue && recentChangeLines(label, catalogue.recentChanges, change => changeText(labels, change)),
    divergences: catalogue && recentDivergenceLines(label, catalogue.recentDivergences),
    empty: catalogue && catalogue.recentChanges.length === 0 && (catalogue.recentDivergences ?? []).length === 0 ? label('ui.catalogue.recent.empty') : null,
    openChanges: onChanges
  };
}
