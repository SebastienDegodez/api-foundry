import type { MaskableParts, PartnerApiPage, PartnerChanges, PartnerClientGenerator, PartnerMaskMove, PartnerMocks, PartnerOpenings, PartnerOperation, PartnerPortalAddress, PartnerSearch } from '../../shared/kernel/foundry';

// What the « Partenaires » tab of an API and the « Portail partenaires » ask of Foundry, and nothing more: app/ hands them
// the HTTP adapter.
export interface PartnerOpeningsGateway {
  // The companies the platform declares, whether the API is open to each, whether the person may change it, and its journal.
  partnerOpenings(name: string): Promise<PartnerOpenings>;
  // Opens or closes the API to the company, by a decision Foundry traces: answers the tab as it now is.
  openToPartner(name: string, company: string): Promise<PartnerOpenings>;
  closeToPartner(name: string, company: string): Promise<PartnerOpenings>;
  // Confirms the opening the import of the company proposed, the usual opening, or dismisses it.
  confirmPartnerOpening(name: string, company: string): Promise<PartnerOpenings>;
  dismissPartnerOpening(name: string, company: string): Promise<PartnerOpenings>;
  // Masks an operation, a field or an example from every partner, or lifts the mask, by a decision Foundry traces (FR-602).
  maskFromPartners(name: string, move: PartnerMaskMove): Promise<PartnerOpenings>;
  // The fields and the examples that may still be masked in one operation: only a member of the owner team may ask.
  maskableParts(name: string, operation: string): Promise<MaskableParts>;
  // How the mock of each partner company stands (FR-604), for any internal person.
  partnerMocks(name: string): Promise<PartnerMocks>;
}

export interface PartnerPortalAddressGateway {
  // The portal at the address of a company: its sign-in while no one is signed in; PageNotFound for any address but that of
  // one's own company, whether the company exists or not.
  partnerPortal(company: string): Promise<PartnerPortalAddress>;
}

export interface PartnerPortalGateway {
  // What a term finds among the APIs open to the company of the person; nothing for what is not open or is masked.
  searchPartnerCatalogue(text: string): Promise<PartnerSearch>;
  // One API open to the company of the person; PageNotFound for an API not open as for one that exists nowhere.
  partnerApi(name: string): Promise<PartnerApiPage>;
  // The breaking changes of such an API whose migration guide is published; PageNotFound in the same cases.
  partnerChanges(name: string): Promise<PartnerChanges>;
  // The generator of the typed clients and the languages a partner is offered (EP-006-S10).
  partnerClientGenerator(): Promise<PartnerClientGenerator>;
  // One operation of such an API, its fields and its verified examples; PageNotFound for an operation unknown or of an API
  // not open, exactly as for one that exists nowhere.
  partnerOperation(name: string, operation: string): Promise<PartnerOperation>;
  // The same page written in Markdown for an agent, read with the session of the page, as Foundry writes it.
  partnerOperationContext(name: string, operation: string): Promise<string>;
}
