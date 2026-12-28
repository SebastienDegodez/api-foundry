// The openings of an API to named partner companies (FR-601, principle 7) and the « Portail partenaires » of a person of
// such a company, as use cases and pure functions. Foundry decides who may open an API and what a partner sees; the page
// only writes what it answers.
import type { PartnerApi, PartnerApiPage, PartnerCatalogue, PartnerCompanyOpening, PartnerExample, PartnerOpenings, PartnerOperation, PartnerSearch } from '../../shared/kernel/foundry';
import { accessText } from '../../shared/kernel/accesses';
import { answersView, type AnswersView } from '../../shared/kernel/answers';
import { fieldTypeText, ruleText } from '../../shared/kernel/fields';
import { meaningView, type MeaningView } from '../../shared/kernel/meanings';
import { labelOf, type Label, type Labels, type Refusal } from '../../shared/kernel/labels';
import { dayAndTime, dayInUtc } from '../../shared/kernel/written';
import type { PartnerOpeningsGateway, PartnerPortalGateway } from './PartnersGateway';

export type PartnerRow = {
  company: string;
  // « Lumen Bank ».
  name: string;
  open: boolean;
  // Whether the import of the company proposed to open it, and nobody answered yet: confirmed or dismissed, not simply opened.
  awaiting: boolean;
  // « ouverte », « non ouverte » or « à confirmer ».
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

// Opens the API to the company, or closes it again: only who manages the partners of its owner team may, Foundry refuses anyone else.
export function decidePartnerOpening(gateway: PartnerOpeningsGateway, name: string, company: string, open: boolean): Promise<PartnerOpenings> {
  return open ? gateway.openToPartner(name, company) : gateway.closeToPartner(name, company);
}

// Confirms the opening an import proposed, or dismisses it: the same right as to open it.
export function answerPartnerProposal(gateway: PartnerOpeningsGateway, name: string, company: string, confirmed: boolean): Promise<PartnerOpenings> {
  return confirmed ? gateway.confirmPartnerOpening(name, company) : gateway.dismissPartnerOpening(name, company);
}

// One API of the portal of the person's company.
export function readPartnerApi(gateway: PartnerPortalGateway, name: string): Promise<PartnerApiPage> {
  return gateway.partnerApi(name);
}

// One operation of an API of that portal.
export function readPartnerOperation(gateway: PartnerPortalGateway, name: string, operation: string): Promise<PartnerOperation> {
  return gateway.partnerOperation(name, operation);
}

// The same page written in Markdown for an agent (FR-607, FR-201): the operation, its fields and its verified examples,
// read with the session of the page, as a plain link could not (the session cookie asks for X-CSRF).
export function readPartnerOperationContext(gateway: PartnerPortalGateway, name: string, operation: string): Promise<string> {
  return gateway.partnerOperationContext(name, operation);
}

// What a term finds among the APIs open to the company of the person: nothing else exists for them (NFR-07).
export function searchPartnerCatalogue(gateway: PartnerPortalGateway, text: string): Promise<PartnerSearch> {
  return gateway.searchPartnerCatalogue(text);
}

// A name found, a link to the page that shows it, with what it is, « Champ », and what holds it, « refunds.create · acme-payments »;
// nothing holds an API.
export type PartnerFinding = { key: string; text: string; href: string; kind: string; within: string };

export function partnerFindings(labels: Labels, search: PartnerSearch): PartnerFinding[] {
  return search.results.map(({ kind, name, operation, field }) => {
    // What holds it, the closest first: the operation of a field, then the API.
    const path = [field, operation, name].filter(part => part !== null);
    return {
      key: [kind, ...path].join(' '),
      text: path[0] ?? name,
      href: operation === null ? apiHash(name) : operationHash(name, operation),
      kind: labelOf(labels, `ui.search.kind.${kind}`),
      within: path.slice(1).join(' · ')
    };
  });
}

const stateOf = ({ open, awaiting }: PartnerCompanyOpening) => {
  if (awaiting) {
    return 'awaiting';
  }
  return open ? 'open' : 'internal';
};

// Each company the platform declares, whether the API is open to it, and what the owner team may do.
export function partnerRows(labels: Labels, openings: PartnerOpenings): PartnerRow[] {
  return openings.companies.map(company => ({
    company: company.company,
    name: company.name,
    open: company.open,
    awaiting: company.awaiting === true,
    state: labelOf(labels, `ui.partners.state.${stateOf(company)}`),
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

// An API as the portal shows it: its name, its version and the day it was verified, nothing else. The days of the portal
// are in UTC, so that the page says the same as its Markdown.
export function partnerApiLine(labels: Labels, api: PartnerApi): PartnerApiLine {
  return {
    name: api.name,
    version: labelOf(labels, 'ui.partnerPortal.version', api.version),
    verified: labelOf(labels, 'ui.partnerPortal.verified', dayInUtc(api.verifiedAt) ?? api.verifiedAt)
  };
}

// The APIs open to the company, by name as Foundry orders them.
export function partnerApiLines(labels: Labels, catalogue: PartnerCatalogue): PartnerApiLine[] {
  return catalogue.apis.map(api => partnerApiLine(labels, api));
}

// An operation of the page of an API: the name the page gives it, a link to its page, then its key and its group.
export type PartnerOperationLink = {
  name: string;
  href: string;
  // « POST /refunds ».
  key: string;
  group: string | null;
};

export function partnerOperationLinks(api: PartnerApiPage): PartnerOperationLink[] {
  return api.operations.map(operation => ({ name: operation.operation, href: operationHash(api.name, operation.operation), key: operation.key, group: operation.group }));
}

// A field of the request as the partner reads it: its name, where a parameter is sent, its type and its rules; never
// what the traffic says of it.
export type PartnerFieldRow = { key: string; name: string; place: string | null; type: string; rule: string; meaning: MeaningView };

export function partnerFieldRows(label: Label, operation: PartnerOperation): PartnerFieldRow[] {
  return operation.fields.map(field => ({
    key: `${field.place} ${field.name}`,
    name: field.name,
    place: field.place === 'body' ? null : label(`ui.operations.place.${field.place}`),
    type: fieldTypeText(label, field.type),
    rule: ruleText(label, field),
    meaning: meaningView(label, field)
  }));
}

// A verified example as the partner reads it: « remboursement-partiel-25-eur », then « nominal · technique : valeurs
// limites · relu par l'équipe propriétaire le 2027-01-05 », the review attributed to the owner team, never to a person.
export type PartnerExampleLine = { name: string; trace: string };

function exampleKindText(label: Label, example: PartnerExample): string {
  if (example.kind === 'nominal') {
    return label('ui.operations.examples.nominal');
  }
  return example.status ? label('ui.operations.examples.error', example.status) : label('ui.operations.examples.errorUnknown');
}

export function partnerExampleLines(labels: Labels, operation: PartnerOperation): PartnerExampleLine[] {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  return operation.examples.map(example => {
    const day = dayInUtc(example.reviewedAt);
    return {
      name: example.example,
      trace: [
        exampleKindText(label, example),
        label('ui.operations.examples.technique', labels[`ui.partnerPortal.technique.${example.technique}`] ?? example.technique),
        day ? label('ui.partnerPortal.example.reviewed', day) : label('ui.partnerPortal.example.reviewedUndated')
      ].join(label('ui.operations.separator'))
    };
  });
}

// The page of an operation as the partner reads it: the operation, its API with « version 2.3.0 » and « vérifiée le
// 2026-12-10 », its key, its group and what the contract says of it, the fields of its request and its verified examples.
export type PartnerOperationPage = {
  name: string;
  api: PartnerApiLine;
  key: string;
  group: string | null;
  description: string | null;
  // The authentication it asks for, in words; none before the pass that reads it, or when it would name what is masked.
  access: string | null;
  fields: PartnerFieldRow[];
  // Its responses with their fields; none before the pass that reads them.
  answers: AnswersView | null;
  examples: PartnerExampleLine[];
};

export function partnerOperationPage(labels: Labels, operation: PartnerOperation): PartnerOperationPage {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  return {
    name: operation.operation,
    api: partnerApiLine(labels, { name: operation.api, version: operation.version, verifiedAt: operation.verifiedAt }),
    key: operation.key,
    group: operation.group,
    description: operation.description,
    access: accessText(label, operation),
    fields: partnerFieldRows(label, operation),
    answers: answersView(label, operation),
    examples: partnerExampleLines(labels, operation)
  };
}

// The Markdown of an operation as a file to download: « refunds.create.md », a name without the spaces and slashes of an
// operation without operationId (« GET-refunds.md »), its text in the address itself.
export type PartnerContextFile = { name: string; text: string; href: string };

export function partnerContextFile(labels: Labels, operation: string, markdown: string): PartnerContextFile {
  const name = `${operation.replace(/[^A-Za-z0-9._-]+/g, '-').replace(/^-+|-+$/g, '')}.md`;
  return { name, text: labelOf(labels, 'ui.partnerPortal.markdown.download', name), href: `data:text/markdown;charset=utf-8,${encodeURIComponent(markdown)}` };
}

// Whether a refusal says that the page does not exist for the person: an API not open, or one that exists nowhere.
export function pageNotFound(refusal: Refusal): boolean {
  return refusal.reason === 'PageNotFound';
}

// The page a hash of the portal opens: an API, « #partners/acme-payments », or one of its operations,
// « #partners/acme-payments/refunds.create », or its breaking changes, « #partner-changes/acme-payments », an address no
// operation of an API can take, or « Vos outils » of an API or of one of its operations, « #partner-tools/acme-payments/refunds.create »;
// none on the portal itself.
export type PartnerPage = { api: string; operation: string | null; changes?: true; tools?: true };

function decoded(part: string): string {
  try {
    return decodeURIComponent(part);
  } catch {
    return part;
  }
}

export function openedPage(hash: string): PartnerPage | null {
  const changes = /^#partner-changes\/(.+)$/.exec(hash)?.[1];
  if (changes) {
    return { api: decoded(changes), operation: null, changes: true };
  }
  const parts = /^#(partners|partner-tools)\/([^/]+)(?:\/(.+))?$/.exec(hash);
  if (!parts?.[2]) {
    return null;
  }
  const page = { api: decoded(parts[2]), operation: parts[3] ? decoded(parts[3]) : null };
  return parts[1] === 'partner-tools' ? { ...page, tools: true } : page;
}

// The company whose portal an address names, « #portal/lumen-bank » (FR-603), as the address writes it; none for any other hash.
export function portalCompany(hash: string): string | null {
  const company = /^#portal\/(.+)$/.exec(hash)?.[1];
  return company ? decoded(company) : null;
}

// The hash of the page of an API of the portal.
export function apiHash(name: string): string {
  return `#partners/${encodeURIComponent(name)}`;
}

// The hash of the page of its breaking changes.
export function changesHash(name: string): string {
  return `#partner-changes/${encodeURIComponent(name)}`;
}

// The hash of « Vos outils » of an API, or of one of its operations.
export function toolsHash(name: string, operation: string | null): string {
  return `#partner-tools/${encodeURIComponent(name)}${operation === null ? '' : `/${encodeURIComponent(operation)}`}`;
}

// The hash of the page of one of its operations.
export function operationHash(name: string, operation: string): string {
  return `${apiHash(name)}/${encodeURIComponent(operation)}`;
}
