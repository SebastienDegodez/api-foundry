// Ported from foundry-app/src/main/webui/src/lib/generationNeeds.js by scripts/migration/svelte2react.mjs
import type { Label } from './labels';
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

// Protocol chip, the API the mock-up shows, contract, from contract, from
// traffic, workflows, phase. « yes » cells may carry a detail.
type Capacity = [string, string?];
type Protocol = {
  protocol: string; tone: string; api: string; contract: string; fromContract: Capacity; fromTraffic: Capacity;
  workflows: string; phase: string;
};

export const PROTOCOLS: Protocol[] = [
  { protocol: 'REST', tone: 'rest', api: 'Order API 1.3', contract: 'OpenAPI 3.x', fromContract: ['yes'],
    fromTraffic: ['yes', 'restBodies'], workflows: 'Arazzo', phase: 'T1' },
  { protocol: 'GRAPHQL', tone: 'graphql', api: 'Catalog 2.0', contract: 'graphqlSchema', fromContract: ['yes'],
    fromTraffic: ['yes', 'graphqlBodies'], workflows: '', phase: 'T2' },
  { protocol: 'EVENT', tone: 'event', api: 'Order Events 1.0', contract: 'AsyncAPI 2 / 3',
    fromContract: ['yes', 'eventMessage'], fromTraffic: ['setAside'], workflows: '', phase: 'T2' },
  { protocol: 'GRPC', tone: 'grpc', api: 'Pricing 1.0', contract: 'Protobuf', fromContract: ['yes'],
    fromTraffic: ['setAside'], workflows: '', phase: 'T2' },
  { protocol: 'A2A', tone: 'a2a', api: 'Claims Agent 1.0', contract: 'Agent Card', fromContract: ['toDesign'],
    fromTraffic: ['toDesign'], workflows: '', phase: 'later' }
];

const TRANSLATED = new Set(['graphqlSchema']);

function capacity(label: Label, [verdict, detail]: Capacity) {
  return {
    yes: verdict === 'yes',
    text: label(`ui.generate.protocols.${verdict}`),
    detail: detail ? label(`ui.generate.protocols.detail.${detail}`) : ''
  };
}

export function protocolRows(label: Label) {
  return PROTOCOLS.map(row => ({
    ...row,
    contract: TRANSLATED.has(row.contract) ? label(`ui.generate.protocols.${row.contract}`) : row.contract,
    fromContract: capacity(label, row.fromContract),
    fromTraffic: capacity(label, row.fromTraffic),
    workflows: row.workflows || '—',
    phase: row.phase === 'later' ? label('ui.generate.protocols.later') : row.phase,
    later: row.phase === 'later'
  }));
}
