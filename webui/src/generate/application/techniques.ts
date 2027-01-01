import type { AlgorithmRow } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
// Zone 6 of Generate (E1.2, E1.11): the techniques a contract may be asked for. The messages of an events API get
// those that work on the content of a message alone, the operations of a GraphQL one those that work on its
// arguments, the methods of a gRPC service those that need no bound, no error answer and no state; the others are left out, and the screen says why.
export type Technique = { code: string; checked: boolean };

export const REST_TECHNIQUES: Technique[] = [
  { code: 'nominal', checked: true },
  { code: 'declared-error', checked: true },
  { code: 'boundary-values', checked: false },
  { code: 'equivalence-partitions', checked: false },
  { code: 'state-transitions', checked: false }
];

export const EVENT_TECHNIQUES: Technique[] = [
  { code: 'nominal', checked: true },
  { code: 'boundary-values', checked: true },
  { code: 'equivalence-partitions', checked: false }
];

// A GraphQL schema seldom writes a bound: the values of its enumerations are asked for first.
export const GRAPHQL_TECHNIQUES: Technique[] = [
  { code: 'nominal', checked: true },
  { code: 'boundary-values', checked: false },
  { code: 'equivalence-partitions', checked: true }
];

// A .proto file writes no bound: the values of its enumerations are asked for with the nominal example.
export const GRPC_TECHNIQUES: Technique[] = [
  { code: 'nominal', checked: true },
  { code: 'equivalence-partitions', checked: true }
];

// What a contract of Generate describes: calls of REST, the messages of an events API, the operations of a GraphQL one, or the methods of a gRPC service.
export type ContractProtocol = 'rest' | 'events' | 'graphql' | 'grpc';

export const PROTOCOL_TECHNIQUES: Record<ContractProtocol, Technique[]> = {
  rest: REST_TECHNIQUES, events: EVENT_TECHNIQUES, graphql: GRAPHQL_TECHNIQUES, grpc: GRPC_TECHNIQUES
};

export const contractProtocol = (contract: { events?: boolean; graphQl?: boolean; grpc?: boolean } | null): ContractProtocol => {
  if (contract?.graphQl) {
    return 'graphql';
  }
  if (contract?.grpc) {
    return 'grpc';
  }
  return contract?.events ? 'events' : 'rest';
};

// What the screen says of the examples of a contract that is not REST: what is not generated, and what the mock does.
const TO_KNOW: Record<ContractProtocol, string[]> = {
  rest: [],
  events: ['noStatus', 'noInvalid'],
  graphql: ['fewRules', 'enumerations', 'firstExample', 'noStatus', 'noInvalid'],
  grpc: ['enumerations', 'streams', 'dispatcher', 'noRule']
};

export const toKnow = (label: Label, protocol: ContractProtocol) => TO_KNOW[protocol].map(key => label(`ui.generate.${protocol}.${key}`));

// The algorithm a team switches off to stop a technique (GET /api/algorithms, E1.12).
const SWITCHED_BY: Record<string, string> = {
  'boundary-values': 'boundary.values',
  'equivalence-partitions': 'equivalence.partitions',
  'state-transitions': 'state.transitions'
};

// The codes of the techniques the team stopped.
export const stopped = (algorithms: AlgorithmRow[]) => {
  const off = new Set(algorithms.filter(row => row.state === 'OFF').map(row => row.algorithm));
  return Object.keys(SWITCHED_BY).filter(code => off.has(SWITCHED_BY[code] as string));
};

export const toggled = (techniques: Technique[], code: string) =>
  techniques.map(technique => (technique.code === code ? { ...technique, checked: !technique.checked } : technique));

// The codes sent: those checked, never one the team stopped.
export const asked = (techniques: Technique[], off: string[]) =>
  techniques.filter(technique => technique.checked && !off.includes(technique.code)).map(technique => technique.code);

// Each technique as the screen lists it, one the team stopped unchecked, closed and said so.
export const techniqueRows = (label: Label, techniques: Technique[], off: string[]) =>
  techniques.map(({ code, checked }) => {
    const closed = off.includes(code);
    return { code, label: label(`ui.technique.${code}`), checked: checked && !closed, off: closed ? label('ui.generate.techniques.off') : null };
  });
