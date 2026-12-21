// The ViewModel of the page of one API of the « Portail partenaires » (FR-601, principle 7): its name, its version and the
// day it was verified, once Foundry answers; « Page introuvable » for an API not open to the company exactly as for one that
// exists nowhere (Q5). Any other refusal goes to the shell. An answer that arrives once another API is asked is dropped.
import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import type { PartnerApi } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { PartnerPortalGateway } from '../../application/PartnersGateway';
import { pageNotFound, partnerApiLine, readPartnerApi, type PartnerApiLine } from '../../application/partners';

export type PartnerApiViewModelInput = {
  api: PartnerPortalGateway;
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type PartnerApiViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  line: PartnerApiLine | null;
  notFound: boolean;
  // The address of the portal, to go back to it.
  back: string;
};

type Read = { name: string; found: PartnerApi | null };

export function usePartnerApiViewModel({ api, name, labels, onRefusal }: PartnerApiViewModelInput): PartnerApiViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [read, setRead] = useState<Read | null>(null);

  useEffect(() => {
    let current = true;
    readPartnerApi(api, name).then(answer => {
      if (current) {
        setRead({ name, found: answer });
      }
    }, error => {
      if (!current) {
        return;
      }
      const refusal = refusalOf(error);
      if (pageNotFound(refusal)) {
        setRead({ name, found: null });
        return;
      }
      reportRefusal(refusal);
    });
    return () => {
      current = false;
    };
  }, [api, name]);

  const shown = read?.name === name ? read : null;
  return { label, line: shown?.found ? partnerApiLine(labels, shown.found) : null, notFound: shown !== null && shown.found === null, back: '#partners' };
}
