import type { Catalogue } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
// Zones 2 and 3 of Generate (PRD §19 Générer, E1.11): what each kind of
// result needs, and the protocols with what Foundry builds for each. Rows hold
// label keys, never text, so every cell follows the language of the page.

const NEED = { required: 'required', optional: 'optional', none: 'none', no: 'no' };

type Need = string;

// Result, contract, Gherkin, traffic, AI, where it goes.
export const GENERATION_NEEDS = [
  ['contractExamples', NEED.required, NEED.none, NEED.none, NEED.no, 'examples'],
  ['testDesign', NEED.required, NEED.optional, NEED.none, NEED.no, 'examplesByTechnique'],
  ['gherkinExamples', NEED.required, NEED.required, NEED.none, NEED.no, 'examplesByScenario'],
  ['trafficExamples', NEED.required, NEED.none, NEED.required, NEED.no, 'examples'],
  ['trafficContract', NEED.none, NEED.none, NEED.required, NEED.no, 'openApi'],
  ['fixedContract', NEED.required, NEED.none, 'forRecreation', NEED.no, 'openApiPullRequest'],
  ['arazzo', NEED.required, 'orTraffic', 'orGherkin', NEED.no, 'arazzo'],
  ['llmExamples', NEED.required, NEED.optional, NEED.optional, NEED.optional, 'examplesAiApart']
].map(([result, contract, gherkin, traffic, ai, goes]) => ({ result, cells: [contract, gherkin, traffic, ai] as Need[], goes }));

export function needRows(label: Label) {
  return GENERATION_NEEDS.map(row => ({
    key: row.result,
    result: label(`ui.generate.result.${row.result}`),
    cells: row.cells.map(cell => label(`ui.generate.needs.${cell}`)),
    goes: label(`ui.generate.needs.goes.${row.goes}`)
  }));
}

// Protocol chip (named as Microcks types its services), contract, from
// contract, from traffic, workflows, phase. « yes » cells may carry a detail.
type Capacity = [string, string?];
type Protocol = {
  protocol: string; tone: string; contract: string; fromContract: Capacity; fromTraffic: Capacity;
  workflows: string; phase: string;
};

export const PROTOCOLS: Protocol[] = [
  { protocol: 'REST', tone: 'rest', contract: 'OpenAPI 3.x', fromContract: ['yes'],
    fromTraffic: ['yes', 'restBodies'], workflows: 'Arazzo', phase: 'T1' },
  { protocol: 'GRAPHQL', tone: 'graphql', contract: 'graphqlSchema', fromContract: ['yes'],
    fromTraffic: ['yes', 'graphqlBodies'], workflows: '', phase: 'T2' },
  { protocol: 'EVENT', tone: 'event', contract: 'AsyncAPI 2 / 3',
    fromContract: ['yes', 'eventMessage'], fromTraffic: ['setAside'], workflows: '', phase: 'T2' },
  { protocol: 'GRPC', tone: 'grpc', contract: 'Protobuf', fromContract: ['yes'],
    fromTraffic: ['setAside'], workflows: '', phase: 'T2' },
  { protocol: 'A2A', tone: 'a2a', contract: 'Agent Card', fromContract: ['toDesign'],
    fromTraffic: ['toDesign'], workflows: '', phase: 'later' }
];

// The APIs of each protocol come from the catalogue of the portal (FR-101), which reads every page of Microcks's
// services; the table shows them a page at a time, so a Microcks of hundreds of APIs keeps the row readable.
export const PROTOCOL_PAGE_SIZE = 5;

// The protocols the catalogue lists (FR-101): Foundry does not read the gRPC nor the A2A APIs of Microcks yet.
const LISTED = new Set(['REST', 'GRAPHQL', 'EVENT']);

// The catalogue as the Generate screen asked it: still asked, refused, or answered.
export type CatalogueReading = { state: 'reading' } | { state: 'unread' } | { state: 'read'; catalogue: Catalogue };

// The page of each protocol the person turned to, by protocol; the first page when none.
export type ProtocolPages = Record<string, number>;

const NO_PAGE = { paged: false, page: 0, pages: 1, previous: false, next: false, range: '' };

function apisOf(label: Label, protocol: string, reading: CatalogueReading, pages: ProtocolPages) {
  const status = (key: string) => ({ names: [] as string[], status: label(`ui.generate.protocols.apis.${key}`), ...NO_PAGE });
  if (!LISTED.has(protocol)) {
    return status('notListed');
  }
  if (reading.state !== 'read') {
    return status(reading.state);
  }
  if (!reading.catalogue.verifiedAt) {
    return status('notYet');
  }
  // An API seen only in the traffic has no contract in Microcks: it is not one of its APIs.
  const names = reading.catalogue.apis
    .filter(api => api.protocol === protocol && !api.proposedContract)
    .map(api => `${api.name} ${api.version}`)
    .sort((one, other) => one.localeCompare(other));
  if (names.length === 0) {
    return status('none');
  }
  const count = Math.ceil(names.length / PROTOCOL_PAGE_SIZE);
  const page = Math.min(Math.max(pages[protocol] ?? 0, 0), count - 1);
  const first = page * PROTOCOL_PAGE_SIZE;
  const shown = names.slice(first, first + PROTOCOL_PAGE_SIZE);
  return {
    names: shown,
    status: '',
    paged: count > 1,
    page,
    pages: count,
    previous: page > 0,
    next: page < count - 1,
    range: label('ui.generate.protocols.apis.range', first + 1, first + shown.length, names.length)
  };
}

const TRANSLATED = new Set(['graphqlSchema']);

function capacity(label: Label, [verdict, detail]: Capacity) {
  return {
    yes: verdict === 'yes',
    text: label(`ui.generate.protocols.${verdict}`),
    detail: detail ? label(`ui.generate.protocols.detail.${detail}`) : ''
  };
}

export function protocolRows(label: Label, reading: CatalogueReading, pages: ProtocolPages) {
  return PROTOCOLS.map(row => ({
    ...row,
    apis: apisOf(label, row.protocol, reading, pages),
    contract: TRANSLATED.has(row.contract) ? label(`ui.generate.protocols.${row.contract}`) : row.contract,
    fromContract: capacity(label, row.fromContract),
    fromTraffic: capacity(label, row.fromTraffic),
    workflows: row.workflows || '—',
    phase: row.phase === 'later' ? label('ui.generate.protocols.later') : row.phase,
    later: row.phase === 'later'
  }));
}
