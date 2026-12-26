// The ViewModel of « Vos outils » of the « Portail partenaires » (EP-006-S10): the commands of the client of an API open to the
// company, or of one of its operations, copied as they are with one click; « Page introuvable » for what is not open exactly as
// for what does not exist. Any other refusal goes to the shell. An answer that arrives once the page is left is dropped.
import { useEffect, useEffectEvent, useState } from 'react';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { partnerToolsPage, readPartnerTools, type PartnerTools, type PartnerToolsPage } from '../../application/partnerTools';
import type { PartnerPortalGateway } from '../../application/PartnersGateway';

export type PartnerToolsViewModelInput = {
  api: PartnerPortalGateway;
  name: string;
  operation: string | null;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Writes the command where the person pastes it; the browser's clipboard by default.
  copyText?: (text: string) => Promise<void>;
};

export type PartnerToolsViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  page: PartnerToolsPage | null;
  notFound: boolean;
  copied: boolean;
  copy: (command: string) => void;
};

const clipboard = (text: string) => navigator.clipboard.writeText(text);

export function usePartnerToolsViewModel({ api, name, operation, labels, onRefusal, copyText = clipboard }: PartnerToolsViewModelInput): PartnerToolsViewModel {
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [read, setRead] = useState<{ found: PartnerTools | null } | null>(null);
  const [copied, setCopied] = useState(false);

  useEffect(() => {
    let current = true;
    readPartnerTools(api, name, operation).then(found => current && setRead({ found }), error => current && reportRefusal(refusalOf(error)));
    return () => {
      current = false;
    };
  }, [api, name, operation]);

  return {
    label: (key, ...parameters) => labelOf(labels, key, ...parameters),
    page: read?.found ? partnerToolsPage(labels, read.found, operation) : null,
    notFound: read?.found === null,
    copied,
    copy: command => {
      setCopied(false);
      copyText(command).then(() => setCopied(true), error => onRefusal(refusalOf(error)));
    }
  };
}
