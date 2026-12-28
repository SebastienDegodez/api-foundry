// The ViewModel of « Qualité », a page of the portal (FR-102, FR-104, NFR-03), standalone only: how far the whole catalogue is
// confronted with reality, as Foundry counted it, when it was last verified, then its APIs side by side, by name or by the
// points of their contract. Read only: the page reads what the last pass of the projection kept. The points are read beside the
// catalogue, never before it: the rows are shown without them until Foundry gives them, or fails to. A refusal is shown by the
// shell; an answer is dropped once the page is closed.
import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import type { ApiScore, Catalogue } from '../../../shared/kernel/foundry';
import type { CatalogueGateway } from '../../application/CatalogueGateway';
import { reliabilityLines, verificationText, verifiedOnText, type ReliabilityLine } from '../../application/catalogue';
import { qualityRows, type QualityOrder, type QualityRow } from '../../application/quality';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';

export type QualityViewModelInput = {
  api: CatalogueGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Opens the tab « Qualité » of the page of an API, by its name.
  onQuality: (api: string) => void;
};

export type QualityViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // « vérifié il y a 8 min », « ancienne · vérifié il y a 7 j 1 h »; none before the first verification.
  verification: string | null;
  verifiedAt: string | null;
  verifiedOn: string | null;
  stale: boolean;
  // Over the whole catalogue (EP-001-S20); none before the first pass.
  reliability: ReliabilityLine[] | null;
  // Once the catalogue is read; and what the page says when it has no API to compare.
  rows: QualityRow[] | null;
  empty: string | null;
  order: QualityOrder;
  // By the points only once an API has some to compare.
  orders: { value: QualityOrder; label: string }[];
  chooseOrder: (order: QualityOrder) => void;
  openQuality: (api: string) => void;
};

const BY_POINTS: QualityOrder[] = ['agents', 'humans'];

export function useQualityViewModel({ api, labels, onRefusal, onQuality }: QualityViewModelInput): QualityViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [catalogue, setCatalogue] = useState<Catalogue | null>(null);
  const [scores, setScores] = useState<ApiScore[]>([]);
  const [order, setOrder] = useState<QualityOrder>('name');

  useEffect(() => {
    let open = true;
    api.catalogue({ scope: 'all', protocol: null, state: null, sort: 'name' }).then(
      read => open && setCatalogue(read),
      error => open && reportRefusal(refusalOf(error))
    );
    api.contractScores().then(read => open && setScores(read), () => undefined);
    return () => {
      open = false;
    };
  }, [api]);

  const rows = catalogue && qualityRows(label, catalogue.apis, scores, order);
  const orders: QualityOrder[] = ['name', ...(scores.length > 0 ? BY_POINTS : [])];
  return {
    label,
    verification: catalogue && verificationText(label, catalogue),
    verifiedAt: catalogue?.verifiedAt ?? null,
    verifiedOn: verifiedOnText(catalogue?.verifiedAt ?? null),
    stale: catalogue?.stale ?? false,
    reliability: catalogue && reliabilityLines(label, catalogue.reliability),
    rows,
    empty: rows?.length === 0 ? label('ui.quality.empty') : null,
    order,
    orders: orders.map(value => ({ value, label: label(`ui.catalogue.sort.${value}`) })),
    chooseOrder: setOrder,
    openQuality: onQuality
  };
}
