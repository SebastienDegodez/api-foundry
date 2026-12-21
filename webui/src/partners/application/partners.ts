// The openings of an API to named partner companies (FR-601, principle 7) and the « Portail partenaires » of a person of
// such a company, as use cases and pure functions. Foundry decides who may open an API and what a partner sees; the page
// only writes what it answers.
import type { PartnerApi, PartnerCatalogue, PartnerOpenings } from '../../shared/kernel/foundry';
import { labelOf, type Labels, type Refusal } from '../../shared/kernel/labels';
import { dayAndTime } from '../../shared/kernel/written';
import type { PartnerOpeningsGateway, PartnerPortalGateway } from './PartnersGateway';

export type PartnerRow = {
  company: string;
  // « Lumen Bank ».
  name: string;
  open: boolean;
  // « ouverte » or « non ouverte ».
  state: string;
  // « Ouvrir à Lumen Bank » or « Refermer à Lumen Bank ».
  action: string;
};

export type PartnerApiLine = {
  name: string;
  // « version 2.3.0 ».
  version: string;
  // « vérifiée le 2026-12-10 ».
  verified: string;
};

// The tab of an API as Foundry keeps it.
export function readPartnerOpenings(gateway: PartnerOpeningsGateway, name: string): Promise<PartnerOpenings> {
  return gateway.partnerOpenings(name);
}

// Opens the API to the company, or closes it again: only a member of its owner team may, Foundry refuses anyone else.
export function decidePartnerOpening(gateway: PartnerOpeningsGateway, name: string, company: string, open: boolean): Promise<PartnerOpenings> {
  return open ? gateway.openToPartner(name, company) : gateway.closeToPartner(name, company);
}

// One API of the portal of the person's company.
export function readPartnerApi(gateway: PartnerPortalGateway, name: string): Promise<PartnerApi> {
  return gateway.partnerApi(name);
}

// Each company the platform declares, whether the API is open to it, and what the owner team may do.
export function partnerRows(labels: Labels, openings: PartnerOpenings): PartnerRow[] {
  return openings.companies.map(company => ({
    company: company.company,
    name: company.name,
    open: company.open,
    state: labelOf(labels, company.open ? 'ui.partners.state.open' : 'ui.partners.state.internal'),
    action: labelOf(labels, company.open ? 'ui.partners.close' : 'ui.partners.open', company.name)
  }));
}

export type DecisionLine = {
  // The instant, the company and the move: what tells one decision from another.
  key: string;
  // « Inès · 2026-12-10 · Lumen Bank · ouverture », the day in the person's time zone.
  text: string;
};

// The journal of the API, the most recent first.
export function decisionLines(labels: Labels, openings: PartnerOpenings): DecisionLine[] {
  return openings.decisions.map(decision => ({
    key: `${decision.at} ${decision.company} ${decision.kind} ${decision.by}`,
    text: labelOf(labels, 'ui.partners.decision', decision.by, dayAndTime(decision.at)?.[0] ?? decision.at,
      decision.companyName, labelOf(labels, `ui.partners.decision.${decision.kind}`))
  }));
}

// An API as the portal shows it: its name, its version and the day it was verified, nothing else.
export function partnerApiLine(labels: Labels, api: PartnerApi): PartnerApiLine {
  return {
    name: api.name,
    version: labelOf(labels, 'ui.partnerPortal.version', api.version),
    verified: labelOf(labels, 'ui.partnerPortal.verified', dayAndTime(api.verifiedAt)?.[0] ?? api.verifiedAt)
  };
}

// The APIs open to the company, by name as Foundry orders them.
export function partnerApiLines(labels: Labels, catalogue: PartnerCatalogue): PartnerApiLine[] {
  return catalogue.apis.map(api => partnerApiLine(labels, api));
}

// Whether a refusal says that the page does not exist for the person: an API not open, or one that exists nowhere.
export function pageNotFound(refusal: Refusal): boolean {
  return refusal.reason === 'PageNotFound';
}

// The API a hash of the portal opens, « #partners/acme-payments », none on the portal itself.
export function openedApi(hash: string): string | null {
  const name = /^#partners\/(.+)$/.exec(hash)?.[1];
  if (!name) {
    return null;
  }
  try {
    return decodeURIComponent(name);
  } catch {
    return name;
  }
}

// The hash of the page of an API of the portal.
export function apiHash(name: string): string {
  return `#partners/${encodeURIComponent(name)}`;
}
