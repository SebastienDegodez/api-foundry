// The ViewModel of the « Portail partenaires » (FR-601, principle 7), for a person of a partner company alone: the APIs
// open to their company, by name, each with its version and the day it was verified, and the link to its page, and
// the notices of their breaking changes. Nothing
// else of the portal: no owner team, no traffic, no internal name.
import { useCallback } from 'react';
import type { PartnerCatalogue } from '../../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../../shared/kernel/labels';
import { partnerNotices, type PartnerNoticeLine } from '../../application/partnerChanges';
import { apiHash, partnerApiLines, type PartnerApiLine } from '../../application/partners';

export type PartnerPortalViewModelInput = {
  // The view of the person's company, as the last pass of the projection kept it.
  catalogue: PartnerCatalogue;
  labels: Labels;
};

export type PartnerPortalViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // « Vous voyez seulement les API ouvertes à Lumen Bank. »
  intro: string;
  // « API ouvertes à Lumen Bank ».
  heading: string;
  apis: (PartnerApiLine & { href: string })[];
  // « Changement cassant sur acme-payments · refunds.create · 2026-12-15 », each leading to the changes of its API.
  notices: PartnerNoticeLine[];
  // « Aucune API n'est encore ouverte à Lumen Bank. », none while one is.
  empty: string | null;
};

export function usePartnerPortalViewModel({ catalogue, labels }: PartnerPortalViewModelInput): PartnerPortalViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const apis = partnerApiLines(labels, catalogue).map(line => ({ ...line, href: apiHash(line.name) }));
  return {
    label,
    intro: label('ui.partnerPortal.intro', catalogue.name),
    heading: label('ui.partnerPortal.apis', catalogue.name),
    apis,
    notices: partnerNotices(labels, catalogue),
    empty: apis.length === 0 ? label('ui.partnerPortal.empty', catalogue.name) : null
  };
}
