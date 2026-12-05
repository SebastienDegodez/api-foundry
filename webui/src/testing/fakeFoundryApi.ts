import type { FoundryApi } from '../ports/FoundryApi';

// A hand-written FoundryApi for tests: each resource answers what the test gave, nothing else.
export function fakeFoundryApi(overrides: Partial<FoundryApi> = {}): FoundryApi {
  return {
    url: path => `http://foundry${path}`,
    messages: async () => ({ messages: {}, language: 'en' }),
    decisions: async () => ({ entries: [] }),
    contractChanges: async () => ({ changes: [] }),
    microcksApis: async () => [],
    openProposals: async () => ({}),
    trafficCoverage: async () => ({ windowDays: 0, windowHours: 0, apis: [], unreached: [] }),
    proposalCoverage: async () => ({
      operationCount: 0, withNominal: 0, withError: 0, techniques: [], operations: [], scenarios: { traced: 0, total: 0 }
    }),
    teamSpace: async () => ({ teamSpace: 'acme-payments', seed: null }),
    inspectContractFile: async () => ({ apiName: '', apiVersion: '', operations: [] }),
    inspectImportedContract: async () => ({ apiName: '', apiVersion: '', operations: [] }),
    checkScenarioFile: async (_contract, feature) => ({ path: feature.path, scenarios: 0, linkedOperations: 0 }),
    generate: async () => ({ proposalId: 'prop-1', items: [] }),
    generateFromScenarios: async () => ({
      proposal: { proposalId: 'prop-1', items: [] }, coverage: { links: [], orphanReferences: [], uncoveredScenarios: [] }
    }),
    trafficBindings: async () => ({ apis: [], unmatched: [], unlisted: 0, unreached: [] }),
    previewTrafficContract: async flow => ({
      contract: { flow, algorithms: [], operations: [], toConfirm: [], leftOut: 0, unread: [], document: '' },
      file: `${flow}.yaml`, digest: 'digest', checks: { deliverable: false, checks: [] }
    }),
    trafficContractFile: (flow, digest) => `http://foundry/api/traffic/contracts/file?flow=${flow}&previewed=${digest}`,
    ...overrides
  };
}
