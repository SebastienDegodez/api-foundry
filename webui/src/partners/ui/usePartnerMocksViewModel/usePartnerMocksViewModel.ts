// The ViewModel of the mocks of the partners on the « Partenaires » tab (FR-604): one line per company, read on its own, again
// after each decision of the tab, and every half minute while one of them moves, so that « importé » shows without a reload. A
// reading that fails leaves the others zones and the last lines shown; an answer is dropped when another reading was asked for.
import { useCallback, useEffect, useState } from 'react';
import type { PartnerMocks } from '../../../shared/kernel/foundry';
import { labelOf, type Label, type Labels } from '../../../shared/kernel/labels';
import type { PartnerOpeningsGateway } from '../../application/PartnersGateway';
import { isMoving, mockLines, readPartnerMocks, type PartnerMockLine } from '../../application/mocks';

export type PartnerMocksViewModelInput = {
  api: PartnerOpeningsGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
  // The last decision of the tab, by its key: another one reads the mocks again.
  decided: string;
};

export type PartnerMocksViewModel = {
  label: Label;
  // Shown once read.
  shown: boolean;
  lines: PartnerMockLine[];
  // « Microcks ne répond pas… »; none when it does.
  unread: string | null;
};

const AGAIN = 30_000;

export function usePartnerMocksViewModel({ api, name, labels, decided }: PartnerMocksViewModelInput): PartnerMocksViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [read, setRead] = useState<PartnerMocks | null>(null);

  useEffect(() => {
    let current = true;
    let timer: ReturnType<typeof setTimeout> | undefined;
    const later = () => {
      timer = setTimeout(ask, AGAIN);
    };
    const ask = () => {
      readPartnerMocks(api, name).then(answer => {
        if (current) {
          setRead(answer);
          if (isMoving(answer)) {
            later();
          }
        }
      }, () => current && later());
    };
    ask();
    return () => {
      current = false;
      clearTimeout(timer);
    };
  }, [api, name, decided]);

  const here = read?.api === name ? read : null;
  return {
    label,
    shown: here !== null,
    lines: here ? mockLines(labels, here) : [],
    unread: here && !here.microcksRead ? label('ui.partners.mocks.unread') : null
  };
}
