import type { DeliveryPreview, FoundryApi, ReviewItem, ReviewedProposal, TeamFolderChange, TrafficListener } from '../ports/FoundryApi';

// A proposal of Acme Payments as Foundry shows it, each part replaceable by a test.
export function aProposal(overrides: Partial<ReviewedProposal> = {}): ReviewedProposal {
  return {
    proposalId: 'prop-1', apiName: 'Acme Payments API', apiVersion: '1.0.0', files: [], items: [], uncovered: [],
    pendingCount: 0, approved: false, notices: [], notes: [], threshold: '0.80', thresholdInvalid: false,
    weights: 'confidence.origins v1', automaticAcceptance: false, ...overrides
  };
}

// An item of that proposal: a nominal creation with one value of the contract, pending.
export function anItem(overrides: Partial<ReviewItem> = {}): ReviewItem {
  return {
    operation: 'POST /payments', itemName: '201 created', technique: 'nominal', algorithm: 'schema.example v1',
    decision: 'pending', values: [{ path: 'request.body.amount', value: '1250', origin: 'contract', originText: 'from the contract', kind: 'contract' }],
    notes: [], scenario: null, observedCalls: null,
    confidence: { score: '0.90', belowThreshold: false, shares: [{ kind: 'contract', values: 1, weight: '0.90', contribution: '0.90' }] },
    ...overrides
  };
}

// The preview of that proposal: one added file, one change, every check passed.
export function aPreview(overrides: Partial<DeliveryPreview> = {}): DeliveryPreview {
  return {
    proposalId: 'prop-1', api: 'Acme Payments API',
    files: [{ path: 'examples/acme-payments-api.examples.yaml', addedLines: 2, removedLines: 0, diff: [{ kind: 'added', text: 'operations:' }, { kind: 'added', text: '  POST /payments:' }] }],
    changes: [{ operation: 'POST /payments', itemName: '201 created', reason: 'nominal', algorithm: 'schema.example v1', severity: 'COMPATIBLE' }],
    checks: { deliverable: true, checks: [{ check: 'operation-keys', name: 'Operation keys match the contract', outcome: 'passed', findings: [] }] },
    approved: false, ...overrides
  };
}

// The pull request a change of the team folder would open: one line added to a dictionary.
export function aTeamFolderChange(overrides: Partial<TeamFolderChange> = {}): TeamFolderChange {
  return {
    path: '.foundry/dictionaries/order-status.csv', branch: 'foundry/dictionary-order-status', addedLines: 1, removedLines: 0,
    diff: [{ kind: 'UNCHANGED', text: 'PENDING' }, { kind: 'ADDED', text: 'SHIPPED' }],
    title: 'foundry: update dictionary order-status.csv', body: 'Adds SHIPPED.', flags: [], ...overrides
  };
}

// The traffic listener of Acme Payments: receiving, the three OTLP protocols, a masked token.
export function aListener(overrides: Partial<TrafficListener> = {}): TrafficListener {
  return {
    receiving: true, switchedOff: false, lastReceivedAt: '2026-04-02T09:30:00Z', exchanges: 12, ignoredSpans: 30, incomplete: 1,
    maskedToken: 'fnd_••••3f9a', requestBodyAttributes: ['http.request.body.content'], responseBodyAttributes: ['http.response.body.content'],
    retentionDays: 7, endpoint: 'https://foundry.acme.test:4318',
    protocols: [{ name: 'grpc', address: ':4317', received: true }, { name: 'http-protobuf', address: ':4318 /v1/traces', received: true }],
    ...overrides
  };
}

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
    proposal: async () => aProposal({ items: [anItem()], pendingCount: 1 }),
    automaticMerge: async () => ({ allowed: false, state: 'none', address: null, cause: null, detail: null }),
    acceptItem: async () => aProposal(),
    rejectItem: async () => aProposal(),
    correctItem: async () => aProposal(),
    validateValue: async () => ({ conforms: true, findings: [] }),
    cancelAcceptance: async () => ({ proposal: aProposal(), withdrawalProposalId: null }),
    approve: async () => aProposal({ approved: true }),
    archiveUrl: proposalId => `http://foundry/api/proposals/${proposalId}/archive`,
    trafficBindings: async () => ({ apis: [], unmatched: [], unlisted: 0, unreached: [] }),
    previewTrafficContract: async flow => ({
      contract: { flow, algorithms: [], operations: [], toConfirm: [], leftOut: 0, unread: [], document: '' },
      file: `${flow}.yaml`, digest: 'digest', checks: { deliverable: false, checks: [] }
    }),
    trafficContractFile: (flow, digest) => `http://foundry/api/traffic/contracts/file?flow=${flow}&previewed=${digest}`,
    contractSources: async () => ({ apis: [], unreached: [] }),
    trafficListener: async () => aListener(),
    trafficCandidates: async () => ({ apis: [], unreached: [] }),
    openTrafficCandidates: async () => aProposal(),
    importHar: async () => ({ exchanges: 0, ignored: 0, incomplete: 0 }),
    pathPatterns: async () => ({ algorithm: 'path.naming v2', patterns: [], hidden: 0, unreached: [], decisions: [] }),
    confirmPathPattern: async () => ({ algorithm: 'path.naming v2', patterns: [], hidden: 0, unreached: [], decisions: [] }),
    correctPathPattern: async () => ({ algorithm: 'path.naming v2', patterns: [], hidden: 0, unreached: [], decisions: [] }),
    deliveryPreview: async proposalId => aPreview({ proposalId }),
    pullRequestDescription: async () => ({ language: 'en', title: 'foundry: examples', body: 'Reviewed.', edited: false }),
    editPullRequestDescription: async (_proposalId, text) => ({ language: 'en', ...text, edited: true }),
    openPullRequest: async () => ({ address: 'https://github.com/acme/payments/pull/7', branch: 'foundry/examples-prop-1' }),
    teamFolder: async () => ({
      dictionaries: [], confidenceThreshold: '0.80', confidenceThresholdValid: true,
      repositories: [{ forge: 'github', name: 'acme/payments' }]
    }),
    algorithms: async () => ({ algorithms: [], ignored: [] }),
    auditRules: async () => ({ ruleset: 'foundry-default v1', rules: [] }),
    aiEngines: async () => ({ engines: [], chosen: null }),
    teamMemory: async () => ({ proposed: [], promoted: [], threshold: 3 }),
    discardLearnedValue: async () => ({ proposed: [], promoted: [], threshold: 3 }),
    dictionaryProposals: async () => ({ proposed: [], threshold: 5 }),
    discardObservedValue: async () => ({ proposed: [], threshold: 5 }),
    teamSkills: async () => ({ skills: [], refused: [] }),
    spaceSettings: async () => ({
      language: 'en', languageValid: true, retentionDays: '7', retentionValid: true, retentionMinimum: 1, retentionMaximum: 30
    }),
    microcksConnection: async () => ({ configured: true, url: 'https://microcks.acme.test', serviceAccount: 'foundry-reader', reachable: true }),
    divergenceFollowUps: async () => ({ mode: 'alert-pr-on-demand', update: 'on-demand', rules: [], apis: [], followUps: [], alerts: 0 }),
    previewSpaceSettings: async () => aTeamFolderChange({ path: '.foundry/config.yaml', branch: 'foundry/settings' }),
    openSpaceSettings: async () => ({ address: 'https://github.com/acme/payments/pull/11', branch: 'foundry/settings' }),
    previewTeamFolderChange: async () => aTeamFolderChange(),
    openTeamFolderChange: async () => ({ address: 'https://github.com/acme/payments/pull/9', branch: 'foundry/context' }),
    ...overrides
  };
}
