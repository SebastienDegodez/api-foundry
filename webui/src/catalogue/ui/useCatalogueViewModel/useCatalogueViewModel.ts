// The ViewModel of the catalogue page of the portal (FR-101, FR-102, NFR-01), standalone only: each REST API Foundry
// listed, with its owner (its team, « API commune » or « propriétaire inconnu »), its version and when Microcks imported
// it. Read only: the page reads what the last pass of the projection kept, never Microcks. A refusal is shown by the
// shell; an answer is dropped when it is no longer the one asked for (a new API, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { Catalogue } from '../../../shared/kernel/foundry';
import type { CatalogueGateway } from '../../application/CatalogueGateway';
import { catalogueRows, type CatalogueRow } from '../../application/catalogue';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';

export type CatalogueViewModelInput = {
  api: CatalogueGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type CatalogueViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Once the catalogue is read.
  rows: CatalogueRow[] | null;
  // When the catalogue is read and lists no API.
  empty: string | null;
};

export function useCatalogueViewModel({ api, labels, onRefusal }: CatalogueViewModelInput): CatalogueViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [catalogue, setCatalogue] = useState<Catalogue | null>(null);
  // The screen of one API: a new API, or the end of the screen, closes it.
  const scope = useRef(0);

  useEffect(() => {
    const mine = ++scope.current;
    setCatalogue(null);
    api.catalogue().then(read => mine === scope.current && setCatalogue(read), error => mine === scope.current && reportRefusal(refusalOf(error)));
    return () => {
      scope.current++;
    };
  }, [api]);

  return {
    label,
    rows: catalogue && catalogueRows(label, catalogue.apis),
    empty: catalogue && catalogue.apis.length === 0 ? label('ui.catalogue.empty') : null
  };
}
