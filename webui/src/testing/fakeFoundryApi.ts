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
    ...overrides
  };
}
