import type { EventChannelPage, GraphQlExample, GraphQlField, GraphQlOperationPage, GraphQlOperations, GrpcExample, GrpcField, GrpcMethodPage, GrpcMethods, ClientCommands, GeneratorProof, ApiPage, MockAnswer, OperationTrial, AuditOverview, AuditSummary, TypeTally, ContractAudit, ContractEvolution, CorrectionPreview, DeliveryPreview, DivergenceFollowUps, FieldDivergence, FieldDivergenceList, ProposedContract, ReviewItem, ReviewedProposal, TeamFolderChange, TrafficListener, VersionComparison, MigrationGuide, ApiCalendar, TeamMigrations, TokenPolicy } from '../shared/kernel/foundry';
import type { FoundryApi } from '../shared/infrastructure/FoundryApi';
import { FoundryRefusal } from '../shared/kernel/foundry';

// What an instance allows its personal tokens until an administrator decides.
const ANY_TOKEN: TokenPolicy = { open: true, longestDays: 90, permissions: ['reading', 'generation', 'proposal'] };

// The commands Foundry answers for a language it offers.
export function clientCommands(language: string): ClientCommands {
  return { client: `foundry client generate {api} --lang ${language}`, operations: `foundry client generate {api} --ops {operation} --lang ${language}` };
}

// The last proof of a language, as Foundry tells it.
export function aProof(overrides: Partial<GeneratorProof> = {}): GeneratorProof {
  return { provedAt: '2026-12-08T06:00:00', contract: 'order-api-1.3', examples: 12, stale: false, ...overrides };
}

// The page of an API as Foundry shows it, before any operation is asked, each part replaceable by a test.
export function anApiPage(overrides: Partial<ApiPage> = {}): ApiPage {
  return {
    name: 'acme-payments', version: '2.3.0', owner: { kind: 'team', teams: ['payments-team'] },
    mockUrl: 'https://microcks.acme.internal/rest/acme-payments/2.3.0', verifiedAt: null, stale: false, operations: [], operation: null,
    ...overrides
  };
}

// The channel orders/created of orders-events, on one Kafka server, with its one message; each part replaceable by a test.
export function anEventChannel(overrides: Partial<EventChannelPage> = {}): EventChannelPage {
  const rules = { values: [], minimum: null, maximum: null, minLength: null, maxLength: null, pattern: null, minItems: null, maxItems: null };
  const text = { kind: 'string', items: null, format: null, unit: null };
  return {
    api: 'orders-events', version: '1.0.0', operation: 'SUBSCRIBE orders/created', reading: 'read',
    channel: {
      operation: 'SUBSCRIBE orders/created', direction: 'sends', address: 'orders/created', description: 'Une commande vient d’être créée.', parameters: [],
      messages: [{ name: 'OrderCreated', payload: { readable: true, type: { ...text, kind: 'object' }, fields: [{ name: 'orderId', place: 'payload', type: text, required: true, rules }] } }]
    },
    servers: [{ name: 'production', address: 'broker.acme.test:9093', protocol: 'kafka' }],
    microcksUrl: null, mock: null,
    ...overrides
  };
}

// A field of a GraphQL schema, of which the schema says nothing but its type.
export function aGraphQlField(name: string, type: string, overrides: Partial<GraphQlField> = {}): GraphQlField {
  return { name, type, nullable: !type.endsWith('!'), description: null, deprecation: null, default: null, arguments: [], typeDescription: null, values: [], oneOf: [], ...overrides };
}

export function someGraphQlOperations(overrides: Partial<GraphQlOperations> = {}): GraphQlOperations {
  return {
    api: 'films-graph', version: '1.0.0', reading: 'read',
    operations: [
      { operation: 'QUERY film', description: 'Un film, par son identifiant', deprecated: false }, { operation: 'MUTATION addReview', description: null, deprecated: true }
    ],
    subscriptions: ['reviewAdded'],
    ...overrides
  };
}

// An example of film the mock answers its own call with; each part replaceable by a test.
export function aGraphQlExample(overrides: Partial<GraphQlExample> = {}): GraphQlExample {
  return {
    name: 'un film', query: 'query film($id: String) { film(id: $id) { title } }', variables: '{"id":"a"}', response: '{"data":{"film":{"title":"Un nouvel espoir"}}}',
    answered: 'itself', given: null, curl: "curl -X POST 'https://microcks.acme.internal/graphql/films-graph/1.0.0'", reviewed: false, microcksUrl: null, ...overrides
  };
}

export function aGraphQlOperation(overrides: Partial<GraphQlOperationPage> = {}): GraphQlOperationPage {
  return {
    api: 'films-graph', version: '1.0.0', operation: 'QUERY film', reading: 'read',
    detail: {
      result: aGraphQlField('film', 'Film', { description: 'Un film, par son identifiant' }),
      arguments: { shown: [aGraphQlField('id', 'String')], leftOut: 0 },
      inputs: { choices: [], leftOut: 0 },
      types: { choices: [{ name: 'Film', description: 'Un film de cinéma', fields: { shown: [aGraphQlField('title', 'String!')], leftOut: 0 } }], leftOut: 0 },
      call: { query: 'query film {\n  film\n}', variables: '{}', curl: "curl -X POST 'https://microcks.acme.internal/graphql/films-graph/1.0.0'" }
    },
    mock: null,
    microcksUrl: null,
    ...overrides
  };
}

// A field of a message of gRPC, of which the contract says nothing but its number and its type.
export function aGrpcField(number: number, name: string, type: string, overrides: Partial<GrpcField> = {}): GrpcField {
  return { number, name, type, kind: 'scalar', label: 'singular', key: null, choice: null, description: null, deprecated: false, ...overrides };
}

export function someGrpcMethods(overrides: Partial<GrpcMethods> = {}): GrpcMethods {
  return {
    api: 'acme.payments.v1.RefundService', version: 'v1', reading: 'read', description: 'Rembourse les paiements', deprecated: false,
    methods: [
      { method: 'CreateRefund', description: 'Rembourse un paiement', deprecated: false, streams: { sent: false, received: false } },
      { method: 'WatchRefunds', description: null, deprecated: true, streams: { sent: false, received: true } }
    ],
    imports: [],
    ...overrides
  };
}

type GrpcDetail = NonNullable<GrpcMethodPage['detail']>;

export function aGrpcDetail(overrides: Partial<GrpcDetail> = {}): GrpcDetail {
  const flow = (type: string, field: GrpcField): GrpcDetail['sent'] => ({
    type, kind: 'message', streamed: false, leftOut: 0, messages: [{ name: type, description: null, deprecated: false, fields: [field], leftOut: 0, reserved: [] }]
  });
  return {
    description: 'Rembourse un paiement', deprecated: false, sent: flow('RefundRequest', aGrpcField(1, 'payment_id', 'string')), received: flow('RefundReply', aGrpcField(1, 'refund_id', 'string')),
    mock: 'whole', call: { message: '{"payment_id":"string"}', command: "grpcurl -plaintext -d '{}' \"$MOCK_GRPC\" 'acme.payments.v1.RefundService/CreateRefund'" }, enumerations: [], missingFiles: [], ...overrides
  };
}

export function aGrpcExample(overrides: Partial<GrpcExample> = {}): GrpcExample {
  return {
    name: 'un remboursement', request: '{"payment_id":"PAY-1"}', response: '{"refund_id":"REF-1"}', error: null, answered: 'itself', given: null,
    command: "grpcurl -plaintext -d '{}' 'mocks.acme.test:9090' 'acme.payments.v1.RefundService/CreateRefund'", reviewed: false, microcksUrl: null, ...overrides
  };
}

export function aGrpcMethod(overrides: Partial<GrpcMethodPage> = {}): GrpcMethodPage {
  return { api: 'acme.payments.v1.RefundService', version: 'v1', method: 'CreateRefund', reading: 'read', detail: aGrpcDetail(), mock: null, mockAddress: null, microcksUrl: null, ...overrides };
}

// The trial of refunds.create on the mock of acme-payments (EP-001-S08): its target and « remboursement-nominal », reviewed,
// with its request; each part replaceable by a test.
export function anOperationTrial(overrides: Partial<OperationTrial> = {}): OperationTrial {
  return {
    target: 'https://microcks.acme.internal/rest/acme-payments/2.3.0',
    examples: [{
      example: 'remboursement-nominal', kind: 'nominal', status: '201',
      request: { method: 'POST', path: '/refunds', query: '', headers: { 'Content-Type': 'application/json' }, body: '{"paymentId":"pay_31Fz9c","amount":4990,"currency":"EUR"}' }
    }],
    ...overrides
  };
}

// The answer of the mock of acme-payments to « remboursement-nominal »: the refund rf_1042, « pending ».
export function aMockAnswer(overrides: Partial<MockAnswer> = {}): MockAnswer {
  return { status: 201, mediaType: 'application/json', body: '{"id":"rf_1042","status":"pending"}', ...overrides };
}

// A proposal of Acme Payments as Foundry shows it, each part replaceable by a test.
export function aProposal(overrides: Partial<ReviewedProposal> = {}): ReviewedProposal {
  return {
    proposalId: 'prop-1', apiName: 'Acme Payments API', apiVersion: '1.0.0', files: [], items: [], uncovered: [],
    pendingCount: 0, approved: false, notices: [], notes: [], threshold: '0.80', thresholdInvalid: false,
    weights: 'confidence.origins v1', automaticAcceptance: false, protocol: 'REST', ...overrides
  };
}

// acme-payments v3.0.0 proposed by the pull request 42, as diff.classifier v1 classified it against v2.4.1, compared on
// 2026-12-09 at 09:50 UTC.
export function aMigrationGuide(overrides: Partial<MigrationGuide> = {}): MigrationGuide {
  return {
    id: '3f9c2a71b04e8d15', currentVersion: '2.4.1', proposedVersion: '3.0.0', operation: 'refunds.create', key: 'POST /payments/{paymentId}/refunds',
    change: { part: 'request', location: ['body', 'reason'], kind: 'required', value: '', sign: 'added', verdict: 'breaking' },
    calls: {
      example: 'remboursement partiel',
      before: 'await client.Payments["pay-7731"].Refunds.PostAsync(new()\n{\n    Amount = 1250,\n    MerchantReference = "CHK-20931",\n});',
      after: 'await client.Payments["pay-7731"].Refunds.PostAsync(new()\n{\n    Amount = 1250,\n    MerchantReference = "CHK-20931",\n    Reason = "duplicate",\n});'
    },
    state: 'proposed', explanation: null, reviewedBy: null, reviewedAt: null,
    ...overrides
  };
}

// The « Calendrier » panel of acme-payments for payments-team: v3.0.0 available on the mock since 2027-01-12 at 10:50
// UTC, v2.4.1 served until 2027-07-31 as payments-team moved it on 2027-03-02 at 09:00 UTC, verified 2027-03-02 at 09:00.
export function anApiCalendar(overrides: Partial<ApiCalendar> = {}): ApiCalendar {
  return {
    missingRightIn: null,
    team: 'payments-team',
    newVersion: { version: '3.0.0', availableSince: '2027-01-12T10:50:00Z' },
    oldVersion: { version: '2.4.1', servedUntil: '2027-07-31', changedBy: 'payments-team', changedAt: '2027-03-02T09:00:00Z' },
    verifiedAt: '2027-03-02T09:00:00Z',
    stale: false,
    ...overrides
  };
}

// The teams migrated of acme-payments as payments-team, its owner, reads them: 2 of 5 counted on 2026-12-09 at 10:20 UTC,
// billing-team still on v2.4.1, fraud-team on both versions, qa-team subscribed without traffic.
export function someTeamMigrations(overrides: Partial<TeamMigrations> = {}): TeamMigrations {
  return {
    oldVersion: '2.4.1',
    newVersion: '3.0.0',
    migrated: 2,
    total: 5,
    verifiedAt: '2026-12-09T10:20:00Z',
    silent: 1,
    remaining: [
      { team: 'billing-team', services: [{ service: 'billing-service', oldCalls: 870, newCalls: 0 }] },
      { team: 'fraud-team', services: [{ service: 'fraud-service', oldCalls: 12, newCalls: 30 }] }
    ],
    silentTeams: ['qa-team'],
    ...overrides
  };
}

export function aVersionComparison(overrides: Partial<VersionComparison> = {}): VersionComparison {
  return {
    currentVersion: '2.4.1', proposedVersion: '3.0.0', state: 'proposed', mergedAt: null,
    pullRequest: { repository: 'acme/payments-contracts', number: 42, url: 'https://github.com/acme/payments-contracts/pull/42', head: 'a1b2c3d' },
    comparedAt: '2026-12-09T09:50:00Z', unavailable: false, replay: null,
    operations: [
      { operation: 'refunds.create', key: 'POST /refunds', changes: [
        { part: '201', location: ['body', 'reason'], kind: 'property', value: '', sign: 'removed', verdict: 'breaking' },
        { part: 'request', location: ['body', 'metadata'], kind: 'property', value: '', sign: 'added', verdict: 'compatible' }],
        consumers: ['billing-service', 'checkout-service'] },
      { operation: 'refunds.get', key: 'GET /refunds/{id}', changes: [
        { part: '200', location: ['body', 'status'], kind: 'enum-value', value: 'PARTIALLY_REFUNDED', sign: 'added', verdict: 'risky' }],
        consumers: [] }
    ],
    ...overrides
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

// The audits of Acme Payments: two contracts, the first read in Microcks (primary) with one error and two warnings.
export function anAuditOverview(overrides: Partial<AuditOverview> = {}): AuditOverview {
  const contracts: AuditSummary[] = overrides.contracts ?? [
    { key: 'microcks:Payments API-1.0.0.yaml', apiName: 'Payments API', apiVersion: '1.0.0', source: 'microcks', artifact: 'Payments API-1.0.0.yaml',
      ruleset: 'acme-payments v2', errors: 1, warnings: 2, types: [{ type: 'security', errors: 0, warnings: 1 }, { type: 'design', errors: 1, warnings: 1 }], auditedAt: '2026-04-02T09:30:00Z', role: 'primary' },
    { key: 'git:contracts/refunds.yaml', apiName: 'Refunds API', apiVersion: '2.0.0', source: 'git', artifact: 'contracts/refunds.yaml',
      ruleset: 'acme-payments v2', errors: 0, warnings: 0, types: [], auditedAt: '2026-04-02T09:30:00Z', role: 'primary' }];
  return { ruleset: 'acme-payments v2', disabledRules: [], contracts, types: talliesOf(contracts), unreached: [], unreadable: [], ...overrides };
}

// The findings of every contract by type, as Foundry counts them.
function talliesOf(contracts: AuditSummary[]): TypeTally[] {
  const tallies = contracts.flatMap(contract => contract.types);
  return ['security', 'design'].map(type => ({ type, errors: sumOf(tallies, type, 'errors'), warnings: sumOf(tallies, type, 'warnings') }))
    .filter(tally => tally.errors + tally.warnings > 0);
}

const sumOf = (tallies: TypeTally[], type: string, level: 'errors' | 'warnings') =>
  tallies.filter(tally => tally.type === type).reduce((sum, tally) => sum + tally[level], 0);

// The audit of the first contract: an unresolved reference (error) on one operation.
export function aContractAudit(overrides: Partial<ContractAudit> = {}): ContractAudit {
  return {
    key: 'microcks:Payments API-1.0.0.yaml', apiName: 'Payments API', apiVersion: '1.0.0', source: 'microcks', artifact: 'Payments API-1.0.0.yaml',
    auditedAt: '2026-04-02T09:30:00Z',
    findings: [{ rule: 'audit.references', version: 1, citation: 'audit.references v1', family: 'validity', type: 'design', level: 'error',
      arguments: ['#/components/schemas/Paymant'], places: [{ site: 'POST /payments', kind: 'operation', line: 24 }] }],
    ...overrides
  };
}

// The correction of that contract: one reference fixed, deliverable on its primary source, every check passed.
export function aCorrection(overrides: Partial<CorrectionPreview> = {}): CorrectionPreview {
  return {
    contract: 'git:contracts/payments.yaml', apiName: 'Payments API', apiVersion: '1.0.0', source: 'git', path: 'contracts/payments.yaml',
    target: { forge: 'github', repository: 'acme/payments', base: 'main' }, deliverable: true, branch: 'foundry/fix-payments-api',
    addedLines: 1, removedLines: 1,
    diff: [{ kind: 'UNCHANGED', text: 'paths:' }, { kind: 'REMOVED', text: "    $ref: '#/components/schemas/Paymant'" },
      { kind: 'ADDED', text: "    $ref: '#/components/schemas/Payment'" }],
    corrections: [{ rule: 'audit.references', citation: 'audit.references v1', arguments: ['#/components/schemas/Paymant'], site: 'POST /payments',
      line: 24, places: 1, outcome: 'corrected', correction: '#/components/schemas/Payment' }],
    corrected: 1, title: 'foundry: fix the findings of Payments API 1.0.0', body: 'Fixes one finding.', revised: 'paths:\n',
    digest: '3bf0',
    compatibility: { algorithm: 'diff.classifier v1', compatibility: 'compatible', currentVersion: '1.0.0', suggestedVersion: '1.0.1', changes: [] },
    checks: { deliverable: true, checks: [{ check: 'openapi-valid', outcome: 'passed', findings: [] }] },
    ...overrides
  };
}

// The divergences of Acme Payments: a required field the traffic leaves out (breaking) and a header it adds (non-breaking)
// on POST /payments, a status code it answers on GET /payments/{id}.
export const emailAbsent: FieldDivergence = {
  part: 'request', location: 'body', field: 'customer.email', rule: 'required-field-absent', impact: 'breaking', level: 'error', calls: 37, of: 40,
  declared: { required: true, type: 'string', format: 'email', enumeration: [] }, values: [], otherValues: 0, withheldValues: 0,
  evidence: ['4bf92f3577b34da6a3ce929d0e0e4736'], unlistedEvidence: 36
};
export const requestIdHeader: FieldDivergence = {
  part: '201', location: 'header', field: 'x-request-id', rule: 'header-not-declared', impact: 'non-breaking', level: 'info', calls: 40, of: 40,
  declared: null, values: [], otherValues: 0, withheldValues: 0, evidence: [], unlistedEvidence: 40
};
export const statusCode: FieldDivergence = {
  part: '202', location: 'status', field: '', rule: 'status-not-declared', impact: 'non-breaking', level: 'info', calls: 3, of: 12,
  declared: null, values: [], otherValues: 0, withheldValues: 0, evidence: [], unlistedEvidence: 3
};
export function aDivergenceList(overrides: Partial<FieldDivergenceList> = {}): FieldDivergenceList {
  return {
    algorithm: 'diff.classifier v1', rules: [], unreached: [],
    apis: [{ apiName: 'Payments API', apiVersion: '1.0.0', source: 'microcks', artifact: 'Payments API-1.0.0.yaml', operations: [
      { operation: 'POST /payments', calls: 40, impact: 'breaking', divergences: [emailAbsent, requestIdHeader], unlisted: 0, unreadCalls: 2, unnamedFields: 0 },
      { operation: 'GET /payments/{id}', calls: 12, impact: 'non-breaking', divergences: [statusCode], unlisted: 0, unreadCalls: 0, unnamedFields: 0 }] }],
    ...overrides
  };
}

// How the team follows those divergences up: its mode, an alert and a pull request on demand for each.
export function aDivergenceFollowUps(overrides: Partial<DivergenceFollowUps> = {}): DivergenceFollowUps {
  const reference = (operation: string, divergence: FieldDivergence) => ({
    apiName: 'Payments API', apiVersion: '1.0.0', operation, part: divergence.part, location: divergence.location, field: divergence.field, rule: divergence.rule
  });
  const followUps = [
    { divergence: reference('POST /payments', emailAbsent), treatment: 'alert', alert: true, pullRequest: 'on-demand', awaitsDecision: false, choice: 'none' },
    { divergence: reference('POST /payments', requestIdHeader), treatment: 'report', alert: false, pullRequest: 'on-demand', awaitsDecision: false, choice: 'none' },
    { divergence: reference('GET /payments/{id}', statusCode), treatment: 'report', alert: false, pullRequest: 'on-demand', awaitsDecision: false, choice: 'none' }
  ];
  return { mode: 'alert-pr-on-demand', update: 'on-demand', rules: [], apis: [], followUps, alerts: 1, ...overrides };
}

// A change of a contract the agent of Karim proposes, in review.
export const aContractEvolution = (): ContractEvolution => ({
  id: 'e1', api: 'acme-payments', version: '2.3.0', proposedAt: '2027-01-12T09:00:00Z', teamSpace: 'checkout-team', person: 'Karim', agent: 'claude-code',
  reason: 'double debits', changes: [], state: 'inReview', decidedBy: null, decidedByTeamSpace: null, decidedAt: null, pullRequest: null, rejectionReason: null
});

// A contract Foundry proposed from the traffic of payment-webhooks, pending, each part replaceable by a test.
export function aProposedContract(overrides: Partial<ProposedContract> = {}): ProposedContract {
  return {
    id: 'b6f1d1c0', flow: 'payment-webhooks', proposedAt: '2026-12-09T10:00:00Z', state: 'pending', decidedBy: null, decidedAt: null,
    operations: [{
      method: 'POST', path: '/webhooks/payments', calls: 12,
      fields: [{ place: 'body', path: 'amount', required: true, types: ['integer'] }]
    }],
    document: 'openapi: 3.0.3\ninfo:\n  title: payment-webhooks\n', ...overrides
  };
}

// A hand-written FoundryApi for tests: each resource answers what the test gave, nothing else.
export function fakeFoundryApi(overrides: Partial<FoundryApi> = {}): FoundryApi {
  return {
    url: path => `http://foundry${path}`,
    messages: async () => ({ messages: {}, language: 'en' }),
    decisions: async () => ({ entries: [] }),
    contractChanges: async () => ({ changes: [] }),
    partnerDecisions: async () => ({ decisions: [], masks: [], recettes: [] }),
    consumerNotices: async () => ({ notices: [] }),
    deliveredExamples: async () => ({ entries: [] }),
    proposedContracts: async () => ({ contracts: [] }),
    contractEvolutions: async () => ({ evolutions: [] }),
    acceptContractEvolution: async id => ({ ...aContractEvolution(), id, state: 'pullRequestOpened', decidedBy: 'Inès', decidedByTeamSpace: 'payments-team',
      decidedAt: '2027-01-12T14:20:00Z', pullRequest: 'https://github.com/payments/apis/pull/42' }),
    rejectContractEvolution: async (id, reason) => ({ ...aContractEvolution(), id, state: 'rejected', decidedBy: 'Inès', decidedByTeamSpace: 'payments-team',
      decidedAt: '2027-01-12T14:25:00Z', rejectionReason: reason || null }),
    sentEvolutions: async () => ({ evolutions: [] }),
    proposedContract: async id => ({ ...aProposedContract(), id }),
    acceptProposedContract: async id => ({ ...aProposedContract(), id, state: 'accepted', decidedBy: 'ines', decidedAt: '2026-12-11T14:20:00Z' }),
    rejectProposedContract: async id => ({ ...aProposedContract(), id, state: 'rejected', decidedBy: 'ines', decidedAt: '2026-12-11T14:25:00Z' }),
    microcksApis: async () => [],
    openProposals: async () => ({}),
    trafficCoverage: async () => ({ windowDays: 0, windowHours: 0, apis: [], unreached: [] }),
    trafficCounts: async () => ({ countedAt: null, windowDays: 0, windowHours: 0, apis: [] }),
    proposalCoverage: async () => ({
      operationCount: 0, withNominal: 0, withError: 0, techniques: [], operations: [], scenarios: { traced: 0, total: 0 }
    }),
    teamSpace: async () => ({ teamSpace: 'acme-payments', seed: null }),
    teamSetup: async () => ({ teamSpace: 'acme-payments', firstLaunch: false, withoutMicrocks: false, manageable: true }),
    repositoryContracts: async () => ({ count: 0, paths: [], truncated: false }),
    setUpTeamSpace: async choices => ({
      teamSpace: 'acme-payments', firstLaunch: false, manageable: true, forge: choices.forge, repository: choices.repository, contractFiles: choices.contractFiles,
      delivery: choices.delivery, microcksUrl: choices.microcks?.address ?? null, withoutMicrocks: choices.microcks === null
    }),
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
      file: `${flow}.yaml`, digest: 'digest', checks: { deliverable: false, checks: [] }, proposal: null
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
    auditOverview: async () => anAuditOverview(),
    runAudit: async () => anAuditOverview(),
    contractAudit: async key => aContractAudit({ key }),
    contractUrl: name => `http://foundry/api/portal/apis/${encodeURIComponent(name)}/contract`,
    sarifUrl: key => `http://foundry/api/audits/sarif?contract=${encodeURIComponent(key)}`,
    contractCorrection: async key => aCorrection({ contract: key }),
    openContractCorrection: async () => ({ address: 'https://github.com/acme/payments/pull/21', branch: 'foundry/fix-order-api' }),
    aiEngines: async () => ({ engines: [], chosen: null }),
    catalogue: async () => ({ apis: [], verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'], recentChanges: [] }),
    apiChanges: async () => ({ comparisons: [], firstVersion: false, importedAt: null, verifiedAt: null, stale: false }),
    apiSubscriptions: async () => ({ operations: [], mine: [] }),
    declareSubscription: async () => ({ operations: [], mine: [] }),
    withdrawSubscription: async () => ({ operations: [], mine: [] }),
    agentConnection: async () => ({ address: null, teamContext: null, permissions: [], tools: [], alsoAvailable: [] }),
    catalogueIndexUrl: () => 'http://foundry/llms.txt',
    migrationGuideReview: async () => ({ team: null, guides: [] }),
    acceptMigrationGuide: async () => ({ team: null, guides: [] }),
    rejectMigrationGuide: async () => ({ team: null, guides: [] }),
    publishedMigrationGuides: async () => ({ guides: [] }),
    contractScore: async () => null,
    scoring: async () => null,
    restartScoring: async () => undefined,
    contribution: async () => null,
    apiGuides: async () => ({ owner: { kind: 'team', teams: ['payments-team'] }, guides: [], leftOut: null, sharedWithPrivate: false }),
    apiGuide: async (_name, guide) => ({ owner: { kind: 'team', teams: ['payments-team'] }, name: guide, title: guide, changedAt: null, text: '' }),
    apiAgentCard: async () => ({ owner: { kind: 'team', teams: ['payments-team'] }, card: null, refused: null }),
    agentFindings: async () => [],
    apiVisibility: async () => ({ visibility: 'internal', team: null, missingRightIn: null, decisions: [] }),
    chooseVisibility: async (_name, visibility) => ({ visibility, team: null, missingRightIn: null, decisions: [] }),
    apiRecette: async () => ({ address: null, team: null, missingRightIn: null, lapsed: null, decisions: [] }),
    declareRecette: async (_name, address) => ({ address, team: null, missingRightIn: null, lapsed: null, decisions: [] }),
    withdrawRecette: async () => ({ address: null, team: null, missingRightIn: null, lapsed: null, decisions: [] }),
    apiCalendar: async () => ({ team: null, missingRightIn: null, newVersion: null, oldVersion: null, verifiedAt: null, stale: false }),
    announceServiceEnd: async () => ({ team: null, missingRightIn: null, newVersion: null, oldVersion: null, verifiedAt: null, stale: false }),
    partnerOpenings: async name => ({ api: name, changeable: false, missingRightIn: null, companies: [], decisions: [], masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0 }),
    openToPartner: async name => ({ api: name, changeable: false, missingRightIn: null, companies: [], decisions: [], masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0 }),
    closeToPartner: async name => ({ api: name, changeable: false, missingRightIn: null, companies: [], decisions: [], masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0 }),
    confirmPartnerOpening: async name => ({ api: name, changeable: false, missingRightIn: null, companies: [], decisions: [], masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0 }),
    dismissPartnerOpening: async name => ({ api: name, changeable: false, missingRightIn: null, companies: [], decisions: [], masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0 }),
    maskFromPartners: async name => ({ api: name, changeable: false, missingRightIn: null, companies: [], decisions: [], masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0 }),
    partnerMocks: async name => ({ api: name, microcksRead: true, mocks: [] }),
    maskableParts: async (_, operation) => ({ operation, fields: [], examples: [] }),
    searchPartnerCatalogue: async () => ({ results: [], total: 0 }),
    partnerCatalogue: async () => { throw new FoundryRefusal('Réservé aux personnes d\'une entreprise partenaire', 'NotAPartner'); },
    partnerPortal: async () => { throw new FoundryRefusal('Page introuvable', 'PageNotFound'); },
    partnerChanges: async () => { throw new FoundryRefusal('Page introuvable', 'PageNotFound'); },
    partnerApi: async () => { throw new FoundryRefusal('Page introuvable', 'PageNotFound'); },
    partnerOperation: async () => { throw new FoundryRefusal('Page introuvable', 'PageNotFound'); },
    partnerOperationContext: async () => { throw new FoundryRefusal('Page introuvable', 'PageNotFound'); },
    teamMigrations: async () => ({ oldVersion: null, newVersion: null, migrated: 0, total: 0, verifiedAt: null, silent: 0, remaining: null, silentTeams: null }),
    partnerClientGenerator: async () => ({ generator: 'Kiota', version: '1.40.0', languages: [
      { language: 'csharp', maturity: 'stable', proved: true, packages: [{ name: 'Microsoft.Kiota.Bundle', version: '2.2.0' }], commands: clientCommands('csharp') }] }),
    clientGenerator: async () => ({ generator: 'Kiota', version: '1.40.0', languages: [
      { language: 'csharp', maturity: 'stable', packages: [{ name: 'Microsoft.Kiota.Bundle', version: '2.2.0' }], proof: aProof(), commands: clientCommands('csharp') },
      { language: 'python', maturity: 'stable', packages: [{ name: 'microsoft-kiota-bundle', version: '1.19.1' }], proof: aProof(), commands: clientCommands('python') },
      { language: 'typescript', maturity: 'preview', packages: [{ name: '@microsoft/kiota-bundle', version: '1.0.0' }], proof: null, commands: clientCommands('typescript') },
    ] }),
    apiPage: async name => anApiPage({ name }),
    operationPage: async name => anApiPage({ name }),
    eventChannel: async (api, operation) => anEventChannel({ api, operation }),
    graphQlOperations: async api => someGraphQlOperations({ api }),
    graphQlOperation: async (api, operation) => aGraphQlOperation({ api, operation }),
    grpcMethods: async api => someGrpcMethods({ api }),
    grpcMethod: async (api, method) => aGrpcMethod({ api, method }),
    operationContext: async (name, operation) => `# ${name} ${operation}\n`,
    tryExample: async () => aMockAnswer(),
    proposedApiContract: async () => ({ name: null, version: null, operations: [] }),
    searchCatalogue: async () => ({ results: [], total: 0 }),
    aiProviders: async () => ({ providers: [] }),
    partnerCompanies: async () => ({ companies: [], decisions: [] }),
    declarePartnerCompany: async ({ name, issuer, administrator }) => ({
      companies: [{
        company: 'lumen-bank', name, address: 'lumen-bank', issuer, administrator, declaredBy: 'Nadia', declaredAt: '2027-01-06T10:00:00Z',
        changedBy: null, changedAt: null, revision: 'd1', openApis: 0
      }],
      decisions: [{ by: 'Nadia', at: '2027-01-06T10:00:00Z', company: name, kind: 'declaration', changes: [] }]
    }),
    changePartnerCompany: async () => ({ companies: [], decisions: [] }),
    withdrawPartnerCompany: async () => ({ companies: [], decisions: [] }),
    exportPartnerCompany: async company => ({ name: `partner-${company}.json`, text: '{"unnamedOpenings":0}' }),
    importPartnerCompany: async () => ({ imported: { name: 'Lumen Bank', awaiting: [], decided: [], withoutOwner: [], notFound: [], unnamed: 0 } }),
    myTeamSpaces: async () => ({ spaces: [{ name: 'payments-team', changeable: true, changeableApis: [] }] }),
    personalTokens: async () => ({ tokens: [], groupsReadAt: null, policy: ANY_TOKEN }),
    createPersonalToken: async ({ name, space, permission }) => ({ token: `foundry_pat_${'0'.repeat(64)}`, tokens: [{ id: 'token-1', name, space, permission, expiresOn: '2027-02-11', expired: false, asleep: false, lastUsedAt: null, lastUseUnknown: false, revoked: null }], groupsReadAt: '2027-01-12T09:00:00Z', policy: ANY_TOKEN }),
    spaceTokens: async () => ({ tokens: [] }),
    tokenPolicy: async () => ({ policy: ANY_TOKEN, decisions: [] }),
    changeTokenPolicy: async () => ({ policy: ANY_TOKEN, decisions: [] }),
    instanceTokens: async () => ({ tokens: [] }),
    revokePersonalToken: async () => undefined,
    myAgents: async () => ({ agents: [] }),
    instanceAgents: async () => ({ agents: [] }),
    letAgentPropose: async () => undefined,
    giveAgentAdministration: async () => undefined,
    withdrawAgentAdministration: async () => undefined,
    disconnectAgent: async () => undefined,
    agentHistory: async () => ({ calls: [], page: { number: 1, size: 30, total: 0 } }),
    waitingAgents: async () => ({ agents: [], spaces: [], hasConnected: false }),
    connectAgent: async () => undefined,
    refuseAgent: async () => undefined,
    agentSignIn: async () => 'https://sso.acme.example/authorize',
    joinableSpaces: async () => ({ address: 'claire@acme.example', spaces: [] }),
    askToJoin: async space => ({ address: 'claire@acme.example', spaces: [{ space, displayName: null, request: { id: 'request-1', standing: 'waiting' } }] }),
    withdrawJoinRequest: async () => ({ address: 'claire@acme.example', spaces: [] }),
    joinRequests: async () => ({ answerable: false, requests: [] }),
    acceptJoinRequest: async () => ({ answerable: true, requests: [] }),
    refuseJoinRequest: async () => ({ answerable: true, requests: [] }),
    teamSpaces: async () => ({ spaces: [], manageable: false, names: [], decisions: [] }),
    createTeamSpace: async (space, name) => ({ spaces: [space], manageable: true, names: [{ space, name }], decisions: [{ person: 'Nadia', at: '2027-01-06T10:00:00Z', space, created: true, from: null, to: name }] }),
    renameTeamSpace: async (space, name) => ({ spaces: [space], manageable: true, names: [{ space, name }], decisions: [{ person: 'Nadia', at: '2027-01-07T10:00:00Z', space, created: false, from: null, to: name }] }),
    spaceRepositories: async space => ({ space, repositories: [], decisions: [] }),
    attachRepository: async (space, repository) => ({ space, repositories: [{ ...repository, configured: false }], decisions: [{ person: 'Nadia', at: '2027-01-06T10:00:00Z', ...repository, attached: true }] }),
    detachRepository: async (space, repository) => ({ space, repositories: [], decisions: [{ person: 'Nadia', at: '2027-01-07T10:00:00Z', ...repository, attached: false }] }),
    spaceArchives: async () => ({ spaces: [], decisions: [] }),
    archiveSpace: async space => ({ spaces: [{ space, name: null, person: 'Nadia', at: '2027-02-03T09:00:00Z' }], decisions: [{ person: 'Nadia', at: '2027-02-03T09:00:00Z', space, archived: true }] }),
    restoreSpace: async space => ({ spaces: [], shared: [], decisions: [{ person: 'Nadia', at: '2027-02-05T09:00:00Z', space, archived: false }] }),
    apiAssignments: async () => ({ apis: [], decisions: [] }),
    assignApi: async (api, space) => ({ apis: [{ api, version: '1.0.0', teams: [space], ownerless: false, assignedTo: space, lostOnceWithdrawn: true, partners: [] }], decisions: [{ person: 'Nadia', at: '2027-01-06T10:00:00Z', api, space, assigned: true }] }),
    withdrawApiAssignment: async api => ({ apis: [{ api, version: '1.0.0', teams: [], ownerless: true, assignedTo: null, lostOnceWithdrawn: false, partners: [] }], decisions: [] }),
    apiClaims: async () => ({ claims: [] }),
    validateApiClaim: async () => ({ claims: [] }),
    refuseApiClaim: async () => ({ claims: [] }),
    otherTeamClaims: async () => ({ claims: [] }),
    validateOtherTeamClaim: async () => ({ claims: [] }),
    otherTeamValidation: async () => ({ active: true, decisions: [] }),
    decideOtherTeamValidation: async active => ({ active, decisions: [{ person: 'Nadia', at: '2027-01-13T09:00:00Z', active }] }),
    apiDeletions: async () => ({ apis: [], deleted: [], decisions: [] }),
    deleteApi: async () => ({ apis: [], deleted: [], decisions: [] }),
    restoreApi: async () => ({ apis: [], deleted: [], decisions: [] }),
    apiClaim: async () => ({ claimable: false, withdrawable: false, claim: null }),
    claimApi: async () => ({ claimable: false, withdrawable: true, claim: { id: 'c1', outcome: 'waiting', person: 'Claire', at: '2027-01-12T09:00:00Z' } }),
    withdrawApiClaim: async () => ({ claimable: true, withdrawable: false, claim: null }),
    closedApiClaims: async () => ({ claims: [] }),
    identityProvider: async () => ({ provider: { kind: 'oidc', address: 'https://id.acme.example/realms/acme', organisations: [] }, person: { id: '7c1e', name: 'Nadia Platform', email: 'nadia@acme.example', groups: ['foundry-admins'] } }),
    trustedForges: async () => ({ forges: [], decisions: [] }),
    declareForge: async () => ({ forges: [], decisions: [] }),
    withdrawForge: async () => ({ forges: [], decisions: [] }),
    trustedPipelines: async () => ({ readable: false, manageable: false, pipelines: [], decisions: [] }),
    apiPipelines: async () => ({ readable: false, manageable: false, pipelines: [], decisions: [] }),
    authorisePipeline: async () => ({ readable: false, manageable: false, pipelines: [], decisions: [] }),
    revokePipeline: async () => ({ readable: false, manageable: false, pipelines: [], decisions: [] }),
    spaceRoles: async space => ({ space, manageable: true, roles: [], decisions: [] }),
    giveRole: async (space, holder, role) => ({ space, manageable: true, roles: [{ ...holder, role }], decisions: [] }),
    withdrawRole: async space => ({ space, manageable: true, roles: [], decisions: [] }),
    apiRights: async space => ({ space, apis: [], given: [], decisions: [] }),
    explainedApiRights: async (space, api) => ({ space, api, rights: [] }),
    giveApiRight: async space => ({ space, apis: [], given: [], decisions: [] }),
    withdrawApiRight: async space => ({ space, apis: [], given: [], decisions: [] }),
    sandboxRepository: async () => ({ repository: null, unreadable: false }),
    declareSandboxRepository: async () => ({ repository: null, unreadable: false }),
    sdkRepositories: async () => ({ repositories: [] }),
    giveSdkRepository: async (api, language, given) => ({ repositories: [{ api, language, ...given, state: 'toInitialize' }] }),
    apiSdkRepositories: async () => ({ repositories: [] }),
    initialiseSdkRepository: async (api, language) => ({ repositories: [{ api, language, forge: 'github', repository: 'payments-team/acme-payments-sdk-dotnet',
      state: 'initializing', pullRequest: 'https://github.com/payments-team/acme-payments-sdk-dotnet/pull/1', contract: null, initializable: false }] }),
    aiUsage: async () => ({ days: 30, providers: [], latest: [], unreadable: [], listed: true }),
    teamMemory: async () => ({ proposed: [], promoted: [], threshold: 3 }),
    discardLearnedValue: async () => ({ proposed: [], promoted: [], threshold: 3 }),
    dictionaryProposals: async () => ({ proposed: [], threshold: 5 }),
    discardObservedValue: async () => ({ proposed: [], threshold: 5 }),
    teamSkills: async () => ({ skills: [], refused: [] }),
    spaceSettings: async () => ({
      language: 'en', languageValid: true, retentionDays: '7', retentionValid: true, retentionMinimum: 1, retentionMaximum: 30, manageable: true
    }),
    microcksConnection: async () => ({ configured: true, url: 'https://microcks.acme.test', serviceAccount: 'foundry-reader', reachable: true }),
    storageConnection: async () => ({ mode: 'postgresql', reachable: true }),
    divergenceFollowUps: async () => ({ mode: 'alert-pr-on-demand', update: 'on-demand', rules: [], apis: [], followUps: [], alerts: 0 }),
    fieldDivergences: async () => ({ algorithm: 'diff.classifier v1', rules: [], apis: [], unreached: [] }),
    decideDivergence: async (divergence, choice) => ({
      divergence, treatment: 'alert', alert: true, pullRequest: 'on-demand', awaitsDecision: false, choice, decider: 'ines', decidedAt: '2026-04-02T10:02:00Z'
    }),
    divergenceTestProposal: async (apiName, apiVersion, operation) => ({
      apiName, apiVersion, operation, service: `${apiName}:${apiVersion}`, address: 'https://microcks.acme.test/#/tests', contractChanged: false
    }),
    divergenceContractUpdate: async (apiName, apiVersion) => aCorrection({ apiName, apiVersion }),
    openDivergenceContractUpdate: async () => ({ address: 'https://github.com/acme/payments/pull/31', branch: 'foundry/update-orders' }),
    previewSpaceSettings: async () => aTeamFolderChange({ path: '.foundry/config.yaml', branch: 'foundry/settings' }),
    openSpaceSettings: async () => ({ address: 'https://github.com/acme/payments/pull/11', branch: 'foundry/settings' }),
    previewTeamFolderChange: async () => aTeamFolderChange(),
    openTeamFolderChange: async () => ({ address: 'https://github.com/acme/payments/pull/9', branch: 'foundry/context' }),
    previewScenarioWorkflows: async () => ({ workflows: { workflows: [], unread: [] }, deliveries: [], links: null }),
    previewTrafficWorkflows: async () => ({ workflows: { workflows: [], unread: [] }, deliveries: [] }),
    completeArazzo: async () => ({ examples: { file: 'place.arazzo.yaml', submitted: false, workflows: [], unreadWorkflows: 0 }, proposal: null }),
    scenarioWorkflowFile: async (_sources, workflowId) => ({ name: `${workflowId}.arazzo.yaml`, text: 'arazzo: 1.0.1' }),
    contractLinksFile: async () => ({ name: 'order-api-1.3.yaml', text: 'openapi: 3.0.3' }),
    trafficWorkflowFile: async (_sources, workflowId) => ({ name: `${workflowId}.arazzo.yaml`, text: 'arazzo: 1.0.1' }),
    ...overrides
  };
}
