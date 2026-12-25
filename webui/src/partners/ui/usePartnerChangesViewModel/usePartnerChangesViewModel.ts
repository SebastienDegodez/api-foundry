// The ViewModel of the « Changements » page of an API of the « Portail partenaires » (FR-609, FR-607, principle 7): the breaking
// changes whose migration guide is published, version by version, once Foundry answers; « Page introuvable » for an API not
// open to the company exactly as for one that exists nowhere. Any other refusal goes to the shell. An answer that arrives
// once another API is asked is dropped.
import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import type { PartnerChanges } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { PartnerPortalGateway } from '../../application/PartnersGateway';
import { partnerVersionBlocks, readPartnerChanges, type PartnerVersionBlock } from '../../application/partnerChanges';
import { apiHash, pageNotFound } from '../../application/partners';

export type PartnerChangesViewModelInput = {
  api: PartnerPortalGateway;
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type PartnerChangesViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // The API, once Foundry answers for it.
  name: string | null;
  versions: PartnerVersionBlock[];
  // « Aucun changement cassant publié pour acme-payments. », none while there is one.
  empty: string | null;
  notFound: boolean;
  // The page of the API, or the portal for a page not found.
  back: { href: string; text: string };
};

type Read = { name: string; found: PartnerChanges | null };

export function usePartnerChangesViewModel({ api, name, labels, onRefusal }: PartnerChangesViewModelInput): PartnerChangesViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [read, setRead] = useState<Read | null>(null);

  useEffect(() => {
    let current = true;
    readPartnerChanges(api, name).then(answer => {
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
  const versions = found ? partnerVersionBlocks(labels, found) : [];
  return {
    label,
    name: found?.api ?? null,
    versions,
    empty: found && versions.length === 0 ? label('ui.partnerPortal.changes.none', found.api) : null,
    notFound: shown !== null && found === null,
    back: found ? { href: apiHash(found.api), text: label('ui.partnerPortal.backToApi', found.api) } : { href: '#partners', text: label('ui.partnerPortal.back') }
  };
}
