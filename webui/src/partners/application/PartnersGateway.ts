import type { PartnerApi, PartnerOpenings } from '../../shared/kernel/foundry';

// What the « Partenaires » tab of an API and the « Portail partenaires » ask of Foundry, and nothing more: app/ hands them
// the HTTP adapter.
export interface PartnerOpeningsGateway {
  // The companies the platform declares, whether the API is open to each, whether the person may change it, and its journal.
  partnerOpenings(name: string): Promise<PartnerOpenings>;
  // Opens or closes the API to the company, by a decision Foundry traces: answers the tab as it now is.
  openToPartner(name: string, company: string): Promise<PartnerOpenings>;
  closeToPartner(name: string, company: string): Promise<PartnerOpenings>;
}

export interface PartnerPortalGateway {
  // One API open to the company of the person; PageNotFound for an API not open as for one that exists nowhere.
  partnerApi(name: string): Promise<PartnerApi>;
}
