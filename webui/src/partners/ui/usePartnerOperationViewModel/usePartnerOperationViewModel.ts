// The ViewModel of the page of an operation at the « Portail partenaires » (FR-607, FR-104, principle 7): the operation,
// its API, the fields of its request and its verified examples, once Foundry answers; once asked, the same page in
// Markdown for an agent, read with the session of the page, to read and to download. « Page introuvable » for an
// operation unknown or of an API not open exactly as for one that exists nowhere, without its name. Any other refusal goes
// to the shell. An answer, or a Markdown, that arrives once another operation is asked is dropped.
import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import type { PartnerOperation } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { PartnerPortalGateway } from '../../application/PartnersGateway';
import {
  apiHash, pageNotFound, partnerContextFile, partnerOperationPage, readPartnerOperation, readPartnerOperationContext, toolsHash, type PartnerContextFile, type PartnerOperationPage
} from '../../application/partners';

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
  // The address of « Vos outils » for this operation.
  tools: string;
  notFound: boolean;
  // Back to the page of the API, « Retour à acme-payments »; to the portal for a page that does not exist.
  back: { href: string; text: string };
  // The page in Markdown for an agent, « Markdown pour un agent », and the file to download it; none until asked.
  context: { title: string; text: string; file: PartnerContextFile } | null;
  // Asks Foundry the Markdown of the operation.
  readContext: () => void;
};

type Read = { name: string; operation: string; found: PartnerOperation | null };
type Context = { name: string; operation: string; labels: Labels; text: string };

export function usePartnerOperationViewModel({ api, name, operation, labels, onRefusal }: PartnerOperationViewModelInput): PartnerOperationViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [read, setRead] = useState<Read | null>(null);
  const [context, setContext] = useState<Context | null>(null);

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
  const shown = found && context?.name === name && context.operation === operation && context.labels === labels ? context.text : null;
  return {
    label,
    page: found ? partnerOperationPage(labels, found) : null,
    tools: toolsHash(name, operation),
    notFound,
    back: found ? { href: apiHash(found.api), text: label('ui.partnerPortal.backToApi', found.api) } : { href: '#partners', text: label('ui.partnerPortal.back') },
    context: found && shown !== null ? { title: label('ui.partnerPortal.markdown'), text: shown, file: partnerContextFile(labels, found.operation, shown) } : null,
    // A Markdown kept for the operation and the language it was asked in: shown only while they are the ones of the page.
    readContext: () => {
      readPartnerOperationContext(api, name, operation).then(text => setContext({ name, operation, labels, text }), error => onRefusal(refusalOf(error)));
    }
  };
}
