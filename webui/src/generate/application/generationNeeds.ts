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

// What Foundry builds for each protocol the catalogue lists (E1.11, FR-101), named as Microcks types its services: chip
// colour, contract, from contract, from traffic, whether it chains the operations into a workflow. Foundry reads
// OpenAPI 3.x contracts, and, for their examples alone, AsyncAPI ones and the .proto file of a gRPC service, whose messages
// the traces never hold, and GraphQL schemas, whose calls the traces hold as they do for REST.
type Capacity = [string, string?];
type Protocol = { tone: string; contract: string; fromContract: Capacity; fromTraffic: Capacity; workflow: boolean };

const PROTOCOLS: Record<string, Protocol> = {
  REST: { tone: 'rest', contract: 'OpenAPI 3.x', fromContract: ['yes'], fromTraffic: ['yes', 'restBodies'], workflow: true },
  GRAPHQL: { tone: 'graphql', contract: 'graphqlSchema', fromContract: ['yes', 'graphql'], fromTraffic: ['yes', 'restBodies'], workflow: false },
  EVENT: { tone: 'event', contract: 'AsyncAPI 2 / 3', fromContract: ['yes', 'messages'], fromTraffic: ['no', 'notInTraces'], workflow: false },
  GRPC: { tone: 'grpc', contract: 'grpcProto', fromContract: ['yes', 'grpc'], fromTraffic: ['no', 'notInTraces'], workflow: false }
};

const ORDER = Object.keys(PROTOCOLS);

// The table holds one row per API the catalogue of the portal lists (FR-101), which reads every page of Microcks's
// services; it shows them five at a time, so a Microcks of hundreds of APIs keeps the table readable.
export const PROTOCOL_PAGE_SIZE = 5;

// The catalogue as the Generate screen asked it: still asked, refused, or answered.
export type CatalogueReading = { state: 'reading' } | { state: 'unread' } | { state: 'read'; catalogue: Catalogue };

const TRANSLATED = new Set(['graphqlSchema', 'grpcProto']);

function capacity(label: Label, [verdict, detail]: Capacity) {
  return {
    yes: verdict === 'yes',
    text: label(`ui.generate.protocols.${verdict}`),
    detail: detail ? label(`ui.generate.protocols.detail.${detail}`) : ''
  };
}

const EMPTY = { rows: [], paged: false, page: 0, pages: 1, previous: false, next: false, range: '' };

// Each API of Microcks on its own row with its protocol and what Foundry builds for it, REST first, then by name; a
// protocol no API uses shows no row. An API seen only in the traffic has no contract in Microcks: it is left out.
export function protocolTable(label: Label, reading: CatalogueReading, requested: number) {
  const status = (key: string) => ({ ...EMPTY, status: label(`ui.generate.protocols.apis.${key}`) });
  if (reading.state !== 'read') {
    return status(reading.state);
  }
  if (!reading.catalogue.verifiedAt) {
    return status('notYet');
  }
  const apis = reading.catalogue.apis
    .filter(api => api.protocol in PROTOCOLS && !api.proposedContract)
    .sort((one, other) => ORDER.indexOf(one.protocol) - ORDER.indexOf(other.protocol)
      || `${one.name} ${one.version}`.localeCompare(`${other.name} ${other.version}`));
  if (apis.length === 0) {
    return status('none');
  }
  const pages = Math.ceil(apis.length / PROTOCOL_PAGE_SIZE);
  const page = Math.min(Math.max(requested, 0), pages - 1);
  const first = page * PROTOCOL_PAGE_SIZE;
  const shown = apis.slice(first, first + PROTOCOL_PAGE_SIZE);
  return {
    rows: shown.map(api => {
      const protocol = PROTOCOLS[api.protocol] as Protocol;
      const name = `${api.name} ${api.version}`;
      return {
        key: name,
        api: name,
        protocol: api.protocol,
        tone: protocol.tone,
        contract: TRANSLATED.has(protocol.contract) ? label(`ui.generate.protocols.${protocol.contract}`) : protocol.contract,
        fromContract: capacity(label, protocol.fromContract),
        fromTraffic: capacity(label, protocol.fromTraffic),
        workflow: { yes: protocol.workflow, text: label(`ui.generate.protocols.${protocol.workflow ? 'yes' : 'no'}`) }
      };
    }),
    status: '',
    paged: pages > 1,
    page,
    pages,
    previous: page > 0,
    next: page < pages - 1,
    range: label('ui.generate.protocols.apis.range', first + 1, first + shown.length, apis.length)
  };
}
