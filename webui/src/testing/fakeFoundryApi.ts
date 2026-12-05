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
    ...overrides
  };
}
