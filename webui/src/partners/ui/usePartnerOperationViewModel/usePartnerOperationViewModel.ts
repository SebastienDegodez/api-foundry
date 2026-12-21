// The ViewModel of the page of an operation at the « Portail partenaires » (FR-607, FR-104, principle 7): the operation,
// its API, the fields of its request and its verified examples, once Foundry answers, with the address of the same page in
// Markdown for an agent; « Page introuvable » for an operation unknown or of an API not open exactly as for one that
// exists nowhere, without its name. Any other refusal goes to the shell. An answer that arrives once another operation is
// asked is dropped.
import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import type { PartnerOperation } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { PartnerPortalGateway } from '../../application/PartnersGateway';
import { apiHash, pageNotFound, partnerContextUrl, partnerOperationPage, readPartnerOperation, type PartnerOperationPage } from '../../application/partners';

export type PartnerOperationViewModelInput = {
  api: PartnerPortalGateway;
  name: string;
  operation: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type PartnerOperationViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  page: PartnerOperationPage | null;
  notFound: boolean;
  // Back to the page of the API, « Retour à acme-payments »; to the portal for a page that does not exist.
  back: { href: string; text: string };
  // The address of the page in Markdown for an agent; none until Foundry answered the page.
  markdown: string | null;
};

type Read = { name: string; operation: string; found: PartnerOperation | null };

export function usePartnerOperationViewModel({ api, name, operation, labels, onRefusal }: PartnerOperationViewModelInput): PartnerOperationViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [read, setRead] = useState<Read | null>(null);

  useEffect(() => {
    let current = true;
    readPartnerOperation(api, name, operation).then(answer => {
      if (current) {
        setRead({ name, operation, found: answer });
      }
    }, error => {
      if (!current) {
        return;
      }
      const refusal = refusalOf(error);
      if (pageNotFound(refusal)) {
        setRead({ name, operation, found: null });
        return;
      }
      reportRefusal(refusal);
    });
    return () => {
      current = false;
    };
  }, [api, name, operation]);

  const found = read?.name === name && read.operation === operation ? read.found : null;
  const notFound = read?.name === name && read.operation === operation && read.found === null;
  return {
    label,
    page: found ? partnerOperationPage(labels, found) : null,
    notFound,
    back: found ? { href: apiHash(found.api), text: label('ui.partnerPortal.backToApi', found.api) } : { href: '#partners', text: label('ui.partnerPortal.back') },
    markdown: found ? partnerContextUrl(api, found.api, found.operation) : null
  };
}
