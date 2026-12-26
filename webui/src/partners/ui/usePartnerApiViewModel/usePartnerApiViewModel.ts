// The ViewModel of the page of one API of the « Portail partenaires » (FR-601, FR-607, principle 7): its name, its version
// and the day it was verified, what its contract says of it and its operations, each a link to its page, once Foundry
// answers; « Page introuvable » for an API not open to the company exactly as for one that
// exists nowhere (Q5). Any other refusal goes to the shell. An answer that arrives once another API is asked is dropped.
import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import type { PartnerApiPage } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { PartnerPortalGateway } from '../../application/PartnersGateway';
import { changesHash, pageNotFound, partnerApiLine, partnerOperationLinks, readPartnerApi, toolsHash, type PartnerApiLine, type PartnerOperationLink } from '../../application/partners';

export type PartnerApiViewModelInput = {
  api: PartnerPortalGateway;
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type PartnerApiViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  line: PartnerApiLine | null;
  // What the contract says of the API, as written; none when it says nothing.
  description: string | null;
  // Its operations, in the order Foundry gives them; none before Foundry answers.
  operations: PartnerOperationLink[];
  // The address of its breaking changes, for an API open to the company.
  changes: string;
  // The address of « Vos outils » for this API.
  tools: string;
  notFound: boolean;
  // The address of the portal, to go back to it.
  back: string;
};

type Read = { name: string; found: PartnerApiPage | null };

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
  const found = shown?.found ?? null;
  return {
    label,
    line: found ? partnerApiLine(labels, found) : null,
    description: found?.description ?? null,
    operations: found ? partnerOperationLinks(found) : [],
    changes: changesHash(name),
    tools: toolsHash(name, null),
    notFound: shown !== null && found === null,
    back: '#partners'
  };
}
