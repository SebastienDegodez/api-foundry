// The data of Foundry's HTTP resources as the web UI reads and sends it, and the refusal Foundry answers with: the shared
// kernel of every feature (shared/infrastructure/ reads and sends them, each feature's gateway names the ones it uses).
export type Messages = { messages: Record<string, string>; language: string };

export type Delivery = { archiveName: string; href: string };

export type DecisionEntry = {
  decision: string;
  reviewer?: string;
  itemName?: string;
  operation?: string;
  decidedAt?: string;
  reason?: string;
  proposalId?: string;
  delivery?: Delivery | null;
};

export type Decisions = { entries: DecisionEntry[]; automaticAcceptance?: boolean; automaticMerge?: boolean };

export type ContractChange = { change: string; file: string; address: string; openedAt: string };

// GET /api/delivered-examples (FR-104): each example a pull request opened delivers, the most recent opening first. The
// origins are kinds only, never a value; reviewedBy is null when no person accepted the example; delivered only once
// the pull request is merged.
export type DeliveredExample = {
  api: string;
  version: string;
  operation: string;
  example: string;
  technique: string;
  origins: string[];
  reviewedBy: string | null;
  openedAt: string;
  pullRequest: { address: string; number: string };
  state: 'opened' | 'merged' | 'closed';
  delivered: boolean;
  // What the last reading of Microcks held of the example (FR-104); null before the first reading. Older servers omit it.
  microcks?: ExampleInMicrocks | null;
};

// What Microcks holds of a delivered example (FR-104): not imported, imported with its last test (passed or failed,
// launched at, ISO-8601 UTC) or never tested, or not yet imported in a later version of its API.
export type ExampleInMicrocks = {
  import: 'not-imported' | 'imported' | 'not-yet-in-later-version';
  lastTest: { outcome: 'passed' | 'failed'; at: string } | null;
  laterVersion: string | null;
};

// GET /api/delivered-examples: the journal, the date of the last reading of Microcks (null before the first one) and
// whether it is stale, beyond the staleness threshold of the instance (NFR-03).
export type DeliveredExamples = { entries: DeliveredExample[]; microcksReadAt?: string | null; stale?: boolean };

// A proposed contract (FR-107): the contract Foundry deduced from the traffic of a flow without a contract, kept until a
// person accepts or rejects it. Structure only, never a value of the traffic (NFR-02). The instants are ISO-8601, UTC.
export type ProposedContractState = 'pending' | 'accepted' | 'rejected';

// GET /api/proposed-contracts: the proposed contracts of the team space, the most recent first.
export type ProposedContractEntry = {
  id: string;
  flow: string;
  proposedAt: string;
  operations: number;
  state: ProposedContractState;
  decidedBy: string | null;
  decidedAt: string | null;
};

export type ProposedContracts = { contracts: ProposedContractEntry[] };

// GET /api/contract-evolutions: the changes agents propose of the contracts of the team's APIs, the most recent first (FR-204).
export type ContractEvolution = {
  id: string;
  api: string;
  version: string;
  proposedAt: string;
  teamSpace: string;
  person: string;
  agent: string;
  reason: string;
  // Each passage, from this line of the contract on, with the lines around it.
  changes: { line: number; lines: CorrectionLine[] }[];
  state: EvolutionState;
  // Who decided, for which team space and when; null while in review.
  decidedBy: string | null;
  decidedByTeamSpace: string | null;
  decidedAt: string | null;
  // Once accepted.
  pullRequest: string | null;
  // Once rejected with a reason, and for the team space that rejected it alone.
  rejectionReason: string | null;
};

export type EvolutionState = 'inReview' | 'pullRequestOpened' | 'rejected';

// GET /api/contract-evolutions/sent: what became of those the agents of the team space proposed. A rejection tells no reason (NFR-02).
export type SentEvolution = Pick<ContractEvolution, 'id' | 'api' | 'version' | 'proposedAt' | 'person' | 'agent' | 'reason' | 'state' | 'pullRequest'>;

export type SentEvolutions = { evolutions: SentEvolution[] };

export type ContractEvolutions = { evolutions: ContractEvolution[] };

export type ProposedField = { place: string; path: string; required: boolean; types: string[] };

export type ProposedOperation = { method: string; path: string; calls: number; fields: ProposedField[] };

// GET /api/proposed-contracts/{id}, and the answer of its accept and reject: the contract whole, to read it.
export type ProposedContract = Omit<ProposedContractEntry, 'operations'> & { operations: ProposedOperation[]; document: string };

export type OpenProposals = { openProposals?: number; pendingItems?: number; values?: number; aiValues?: number };

// GET /api/traffic/coverage (E2.18): the coverage of each contract by its traffic.
export type UndocumentedOperation = {
  method: string;
  pattern: string;
  status: string;
  parameters: string[];
  calls: number;
  response: string | null;
  action: string;
};
export type UndocumentedParameter = { operation: string; name: string; calls: number; of: number };
export type Omitted = { kind: string; count: number };
export type ApiCoverage = {
  apiName: string;
  apiVersion: string;
  source: string;
  calls: number;
  unobserved: { operation: string; impact: string }[];
  undocumented: UndocumentedOperation[];
  parameters: UndocumentedParameter[];
  omitted: Omitted[];
};
export type TrafficCoverage = {
  windowDays: number;
  windowHours: number;
  apis: ApiCoverage[];
  apisLeftOut?: number;
  unreached: string[];
};

// GET /api/traffic/counts (FR-102, FR-103, NFR-02): the counts of the traffic every replica kept, summed, that survive a
// restart: names and numbers only, never a value. An operation without any call counted is « no-traffic-observed », its
// impact « not-reported », none of its counts given.
export type FieldCount = { part: string; field: string; calls: number };
export type DivergenceCount = { part: string; location: string; field: string; rule: string; impact: string; calls: number };
export type OperationCounts = {
  operation: string;
  traffic: string;
  impact: string;
  calls: number | null;
  fields: FieldCount[];
  divergences: DivergenceCount[];
  breaking: number | null;
  nonBreaking: number | null;
};
export type TrafficCounts = {
  countedAt: string | null;
  windowDays: number;
  windowHours: number;
  apis: { apiName: string; apiVersion: string; operations: OperationCounts[] }[];
};

// GET /api/proposals/{id}/coverage (E5.2, E3.5): the coverage of a proposal.
export type TransitionCoverage = {
  covered: number;
  possible: number;
  missing: { field: string; from: string; to: string }[];
};
export type ProposalCoverage = {
  operationCount: number;
  withNominal: number;
  withError: number;
  techniques: { technique: string; covered: number }[];
  operations: { operation: string; techniques: string[]; errorCase: boolean }[];
  scenarios: { traced: number; total: number };
  transitions?: TransitionCoverage | null;
};

// GET /api/team-space: the caller's team space and its settings.
export type TeamSettings = { teamSpace: string; seed?: string | null; prLanguage?: string; examples?: string };
// What the first launch of a team space recorded (E5.6): whether it is still to run, its repository and forge, whether
// it works without Microcks.
export type TeamSetup = {
  teamSpace: string; firstLaunch: boolean; forge?: string | null; repository?: string | null; contractFiles?: string | null;
  delivery?: string | null; microcksUrl?: string | null; withoutMicrocks: boolean; gitHubAppRequired?: boolean; ai?: string;
  // Where the Foundry GitHub App is installed from (foundry.github-app.install-url), null when the instance sets none.
  gitHubAppInstallation?: string | null;
  // Whether the person may run it again (« Team context: Manage », A2.2).
  manageable: boolean;
};
// GET /api/team-space/setup/contracts (E5.6): the contract files of a repository, on its forge, that match a pattern; and
// what Foundry found on the branch main, truncated when the forge did not list every file.
export type RepositoryContractsQuery = { forge: string; repository: string; files: string };
export type RepositoryContracts = { count: number; paths: string[]; truncated: boolean };
// PUT /api/team-space/setup (E5.6): the choices of the first launch; Microcks only when it was connected.
export type SetupChoices = {
  forge: string; repository: string; contractFiles: string; delivery: string;
  microcks: { address: string; serviceAccount: string } | null;
};

// GET /api/microcks/apis (E1.1): an API Microcks imported, its owner teams, whether it has no owner (<common>), the caller's team's
// own, whether that team may change it (API ownership rule), its Microcks labels, and whether it is an API of events (AsyncAPI), of GraphQL or a gRPC service (E1.11).
export type ImportedApi = {
  name: string;
  version: string;
  owners: string[];
  common: boolean;
  mine: boolean;
  changeable: boolean;
  labels: string[];
  events?: boolean;
  graphQl?: boolean;
  grpc?: boolean;
};

// POST /api/contracts, GET /api/microcks/apis/{name}/{version}: a contract read, with its operation keys, and whether
// it describes messages (AsyncAPI, E1.11) instead of calls.
export type ContractOverview = { apiName: string; apiVersion: string; operations: string[]; events?: boolean; graphQl?: boolean; grpc?: boolean };

// The contract a generation reads: an API Microcks imported, else a file.
export type ContractSource = { kind: 'imported'; name: string; version: string } | { kind: 'file'; file: File };

// A feature file sent to Foundry with the path that names it.
export type FeatureUpload = { file: File; path: string };

// POST /api/proposals/scenarios/check (E1.3): what a feature file holds against the contract.
export type ScenarioFileSummary = { path: string; scenarios: number; linkedOperations: number };

// A proposal under review, as far as the Generate screen reads it (the Review screen reads ReviewedProposal).
export type Proposal = {
  proposalId: string;
  approved?: boolean;
  items: { decision: string; values: { kind: string }[] }[];
};

// GET /api/proposals/{id} and every decision on it (ProposalView): the API it is about, its files and items, what it
// could not cover, its notices and notes, the confidence threshold and weights, and whether the team space accepts
// examples on its own (E4.3).
export type ItemKey = { operation: string; itemName: string };
export type ReviewValue = { path: string; value: string; origin: string; originText: string; kind: string };
export type ReviewNote = { path: string; reason: string };
export type ConfidenceShare = { kind: string; values: number; weight: string; contribution: string };
export type Confidence = { score: string | null; belowThreshold: boolean; shares: ConfidenceShare[] };
export type ReviewItem = ItemKey & {
  technique: string;
  algorithm: string | null;
  decision: string;
  values: ReviewValue[];
  notes: ReviewNote[];
  scenario: { reference: string; link: string } | null;
  observedCalls: number | null;
  confidence: Confidence;
};
export type CoverageGap = {
  operation: string;
  field: string;
  technique: string;
  algorithm: string | null;
  reason: string;
  message: string;
};
export type ReviewedProposal = {
  proposalId: string;
  apiName: string;
  apiVersion: string;
  files: { path: string; content: string }[];
  items: ReviewItem[];
  uncovered: CoverageGap[];
  pendingCount: number;
  approved: boolean;
  notices: { operation: string; reason: string; message: string }[];
  notes: { reason: string; parameters: string[] }[];
  threshold: string;
  thresholdInvalid: boolean;
  weights: string;
  automaticAcceptance: boolean;
  // As the catalogue names it: EVENT when the examples are of messages (AsyncAPI), GRAPHQL of queries and mutations, GRPC of methods (E1.11).
  protocol: 'REST' | 'EVENT' | 'GRAPHQL' | 'GRPC';
};

// GET /api/proposals/{id}/automatic-merge (E4.3): whether the team allows it and where the merge of the pull request
// stands (state none, awaiting, merged or stopped).
export type AutomaticMerge = {
  allowed: boolean;
  state: string;
  address: string | null;
  cause: string | null;
  detail: string | null;
};

// POST /api/proposals/{id}/items/validation (E5.5): what the contract says of a value typed.
export type Conformance = {
  conforms: boolean;
  findings: { reason: string; detail: string; location: string; message: string }[];
};

// POST /api/proposals/{id}/items/cancel-acceptance (E4.3): the proposal as it now reads, and the withdrawal proposal
// (null before approval).
export type Cancellation = { proposal: ReviewedProposal; withdrawalProposalId: string | null };

export type ScenarioProposal = {
  proposal: Proposal;
  coverage: { links: { scenario: string; operation: string; origin: string }[]; orphanReferences: string[]; uncoveredScenarios: string[] };
};

// GET /api/traffic/bindings (E2.4): the APIs with the names that bind flows to them, and the flows no rule binds.
export type Correspondence = { rule: string; name: string };
export type TrafficBindings = {
  apis: {
    apiName: string;
    apiVersion: string;
    correspondences: Correspondence[];
    flows: { service: string; rule: string; exchanges: number }[];
    unlisted: number;
  }[];
  unmatched: { service: string; host?: string | null; exchanges: number; unknownApi?: string | null }[];
  unlisted: number;
  // The exchanges a Collector exported without service.name that no label binds by their host.
  unnamed?: number;
  unreached: string[];
};

// GET /api/traffic/contracts?flow= (E2.4): the OpenAPI consolidated from the traffic of a flow, with the checks of E1.10.
export type TypeCount = { type: string; count: number };
export type InferredField = {
  place: string;
  path: string;
  required: boolean;
  present: number;
  of: number;
  types: TypeCount[];
  conflict: boolean;
};
export type ConsolidatedContract = {
  flow: string;
  algorithms: string[];
  operations: { method: string; path: string; calls: number; fields: InferredField[] }[];
  toConfirm: { method: string; pattern: string; calls: number }[];
  leftOut: number;
  unread: { kind: string; count: number }[];
  document: string;
};
export type CheckVerdict = {
  check: string;
  outcome: string;
  findings: { reason?: string; path?: string | null; detail?: string | null }[];
};
export type TrafficContractPreview = {
  contract: ConsolidatedContract;
  file: string;
  digest: string;
  checks: { deliverable: boolean; checks: CheckVerdict[] };
  // The id of the contract the preview proposed to the team space; null when it has no operation or the checks block it.
  proposal: string | null;
};

// GET /api/proposals/{id}/preview (E1.10): what approving the proposal would let out of Foundry, and why.
export type DiffLine = { kind: 'added' | 'removed' | 'unchanged'; text: string };
export type PreviewFile = { path: string; addedLines: number; removedLines: number; diff: DiffLine[] };
export type PreviewChange = { operation: string; itemName: string; reason: string; algorithm: string | null; severity: string };
// A finding of a check, written in the request's language, and whether it fails its check rather than only flagging it.
export type DeliveryFinding = { reason: string; path?: string | null; detail?: string | null; message: string; fails: boolean };
export type DeliveryCheck = { check: string; name: string; outcome: string; findings: DeliveryFinding[] };
export type DeliveryPreview = {
  proposalId: string;
  api: string;
  files: PreviewFile[];
  changes: PreviewChange[];
  checks: { deliverable: boolean; checks: DeliveryCheck[] };
  approved: boolean;
};

// GET and PUT /api/proposals/{id}/pull-request-description (E1.10): the title and Markdown body of the pull request.
export type PullRequestText = { title: string; body: string };
export type PullRequestDescription = PullRequestText & { language: string; edited: boolean };

// GET /api/team-folder (E5.3, §11): the repositories the team space allows, where a pull request may be opened.
export type Repository = { forge: string; name: string };
export type TeamFolder = {
  dictionaries: { name: string; field: string; values: number; text: string }[];
  confidenceThreshold: string;
  confidenceThresholdValid: boolean;
  repositories: Repository[];
};

// GET /api/algorithms (E1.12): the catalogue with the state the team gives each algorithm, and the names of
// disabledAlgorithms that switch nothing off.
export type AlgorithmRow = { algorithm: string; version: number; state: 'ON' | 'OFF' | 'ALWAYS_ON' };
export type IgnoredSwitch = { name: string; reason: 'UNKNOWN' | 'ALWAYS_ON' };
export type Algorithms = { algorithms: AlgorithmRow[]; ignored: IgnoredSwitch[] };

// GET /api/audits/rules (E1.18): the team's ruleset, each rule with its setting (error, warning, disabled) and, for a
// security rule, its OWASP category (empty for the others).
export type AuditRule = { rule: string; version: number; family: string; setting: string; category: string };
export type AuditRules = { ruleset: string; rules: AuditRule[] };

// GET /api/audits and POST /api/audits (E1.9, E1.18, E1.19): the ruleset the latest audit ran, the rules it disabled, each
// audited contract with its counts, the findings of all of them by type, the contract sources that did not answer and the
// contracts it could not audit. The role of a source among those of its API (E2.4) is primary, secondary, no-microcks-copy, or empty for a file.
export type TypeTally = { type: string; errors: number; warnings: number };
export type AuditSummary = {
  key: string;
  apiName: string;
  apiVersion: string;
  source: string;
  artifact: string;
  ruleset: string;
  errors: number;
  warnings: number;
  types: TypeTally[];
  auditedAt: string;
  role: string;
};
export type AuditOverview = {
  ruleset: string;
  disabledRules: string[];
  contracts: AuditSummary[];
  types: TypeTally[];
  unreached: string[];
  unreadable: string[];
};

// GET /api/audits/findings?contract= (E1.9): the audit of one contract, each finding with the rule it cites, its level,
// its arguments and its places.
export type AuditPlace = { site: string; kind: string; line: number };
export type AuditFinding = {
  rule: string;
  version: number;
  citation: string;
  family: string;
  type: string;
  level: string;
  arguments: string[];
  places: AuditPlace[];
};
export type ContractAudit = {
  key: string;
  apiName: string;
  apiVersion: string;
  source: string;
  artifact: string;
  auditedAt: string;
  findings: AuditFinding[];
};

// GET /api/audits/correction?contract= (E1.9, E1.15, E1.14): the corrected version of an audited contract as the pull
// request it would open: its diff, what became of each finding, the compatibility with the current contract and the
// checks of E1.10.
export type CorrectionLine = { kind: 'ADDED' | 'REMOVED' | 'UNCHANGED'; text: string };
export type FindingCorrection = {
  rule: string;
  citation: string;
  arguments: string[];
  site: string;
  line: number;
  places: number;
  outcome: string;
  correction: string;
};
export type CompatibilityChange = {
  operation: string;
  part: string;
  location: string[];
  kind: string;
  value: string;
  sign: string;
  verdict: string;
};
export type ContractCompatibility = {
  algorithm: string;
  compatibility: string;
  currentVersion: string;
  suggestedVersion: string;
  changes: CompatibilityChange[];
};
export type CorrectionPreview = {
  contract: string;
  apiName: string;
  apiVersion: string;
  source: string;
  path: string;
  // The repository and base branch the pull request opens onto, empty names for a contract read in Microcks.
  target: { forge: string; repository: string; base: string };
  deliverable: boolean;
  branch: string;
  addedLines: number;
  removedLines: number;
  diff: CorrectionLine[];
  corrections: FindingCorrection[];
  corrected: number;
  title: string;
  body: string;
  revised: string;
  digest: string;
  compatibility: ContractCompatibility;
  checks: { deliverable: boolean; checks: CheckVerdict[] };
};

// GET /api/ai-engines (E4.5): the engines the instance enables and the provider the space uses, if any.
export type AiEngines = { engines: { provider: string; model: string }[]; chosen: string | null };

// GET /api/admin/ai-providers (E4.5, §11 Audit): the providers the instance enables, the spaces each serves and where its
// secret comes from (an environment variable or a key file, never the secret).
export type AiProvider = {
  provider: string;
  model: string;
  endpoint: string;
  credential: string;
  everySpace: boolean;
  spaces: string[];
};
export type AiProviders = { providers: AiProvider[] };

// GET /api/admin/ai-usage: the AI calls of the last `days` days, per provider then the latest; the spaces whose journal could
// not be read are left out, and `listed` says whether the journals could be listed at all.
export type AiCall = { teamSpace: string; at: string; provider: string; model: string; skill: string; input: string; score: string };
export type AiUsage = {
  days: number;
  providers: { provider: string; calls: number }[];
  latest: AiCall[];
  unreadable: string[];
  listed: boolean;
};

// GET /api/portal/catalogue (FR-101, FR-102): each REST API of Microcks once per name, its most recent version, its owner
// (its teams, none, or unknown, never none when unknown) and when Microcks imported it (null when Microcks gave no date).
export type CatalogueOwner = { kind: 'team' | 'common' | 'unknown'; teams: string[] };
// The dated summary of its last audit (EP-001-S03, FR-102, NFR-03): its errors and warnings and their date, the date of
// its last failed audit; all null while never audited. Never its detail.
export type CatalogueAudit = { errors: number | null; warnings: number | null; auditedAt: string | null; failedAt: string | null };
// An API without contract, seen in the traffic (EP-001-S15, FR-107), carries the dated review of its proposed contract:
// in review since its proposal, accepted or rejected on the day of the decision; never its reason nor who decided (NFR-02).
export type CatalogueProposal = { state: 'inReview' | 'accepted' | 'rejected'; at: string };
// Its contract / traffic divergences (EP-001-S10, FR-102, NFR-02, NFR-03): breaking, non-breaking and how many of them
// its team accepted, when they were checked (the start of the last hour of counts read) and how many whole minutes ago;
// all null when no traffic was observed. A dated fact, never a verdict nor a value of the traffic.
export type CatalogueDivergences = {
  breaking: number | null;
  nonBreaking: number | null;
  accepted: number | null;
  checkedAt: string | null;
  ageMinutes: number | null;
};
// The examples of an API a person reviewed and a merged pull request delivered (EP-001-S07, FR-102, FR-104): how many,
// and when the last of them merged (null when none); never those the team's rule accepted. Among them, how many are
// verified, their last test in Microcks passed, and when the most recent of those tests was launched (EP-001-S13; null
// when none is verified).
export type CatalogueExamples = { reviewed: number; deliveredAt: string | null; verified: number; verifiedAt: string | null };
export type CatalogueApi = {
  name: string;
  version: string;
  protocol: string;
  owner: CatalogueOwner;
  // What the contract says of the API (info.description), as written; none when it says nothing (EP-001-S18, FR-102).
  description?: string | null;
  importedAt?: string | null;
  audit?: CatalogueAudit | null;
  proposedContract?: CatalogueProposal | null;
  divergences?: CatalogueDivergences | null;
  examples?: CatalogueExamples | null;
  // Whether a version proposed of the API breaks a consumer: « changement cassant » on its card (EP-001-S21).
  breaking?: boolean;
};
// With the date of the last pass of the projection, how many whole minutes ago it ran and whether that is stale (NFR-03;
// null and false before the first pass), and the protocols the protocol filter offers.
export type Catalogue = {
  apis: CatalogueApi[];
  verifiedAt: string | null;
  ageMinutes: number | null;
  stale: boolean;
  protocols: string[];
  recentChanges: RecentChange[];
  // What Foundry counts under the filters chosen (EP-001-S19): none from a Foundry that does not count yet.
  counts?: CatalogueCounts | null;
  // The divergences no team accepted, the most recently seen first, ten at most (EP-001-S21).
  recentDivergences?: RecentDivergence[];
  // The team spaces of the person who asks, whose APIs « Mes API » lists (FR-501); none from a Foundry that does not say it yet.
  myTeams?: string[];
};
// The APIs listed and the teams that own them, and how many APIs each scope keeps under the other filters chosen
// (EP-001-S19, FR-101): Foundry's counts, the page counts nothing again.
export type CatalogueCounts = { apis: number; teams: number; scopes: Record<CatalogueScope, number> };
// The « Changements récents » panel (FR-301, NFR-03): each comparison the last pass kept, the most recent first, whatever
// the filters; how many of its changes diff.classifier v1 finds breaking, and when it was compared.
// With the change that says what the version proposed changes, its first breaking change or else its first one, and how
// many other changes it found (EP-001-S21); none from a Foundry that does not say it yet.
export type RecentChange = {
  api: string;
  currentVersion: string;
  proposedVersion: string;
  breaking: number;
  comparedAt: string;
  headline?: ApiChange | null;
  otherChanges?: number;
};
// A divergence no team accepted, as the « Changements récents » panel lists it (EP-001-S21): its API, its operation, the rule
// of diff.classifier v1 that found it, the part of the call (« request » or a status) and its field, empty for a status, and
// when the pass first saw it. Names only, never a value of the traffic.
export type RecentDivergence = { api: string; operation: string; rule: string; part: string; field: string; seenAt: string };

// GET /api/portal/apis/{name}/changes (FR-301, NFR-03): the comparisons of an API, the most recent first, each version
// proposed by an open pull request (or merged, kept until the next comparison) against the version in force, its changes
// by operation with the verdict of diff.classifier v1, unchanged; whether it is the first version of its name, with
// nothing to compare, and when Microcks imported it.
// guide: under a breaking change of the « Changements » page, its migration guide published or not (FR-304); none for a
// compatible or risky change, and none in a guide itself.
export type ApiChange = { part: string; location: string[]; kind: string; value: string; sign: string; verdict: string; guide?: ChangeGuide | null; effects?: ChangeEffects | null };
// What a change of a gRPC service does to a client, twice over: to the exchanges of the code already generated (« kept », « binary », kept but
// in JSON, « uncertain », a value may be misread, « broken ») and to that code once generated again (« kept », « changed »).
export type ChangeEffects = { exchanges: string; code: string };
// The guide of a breaking change as the owner team published it: its explanation and calls as accepted, who reviewed it and
// when, stale beyond the threshold of the instance (NFR-03); or not published (in review or rejected), nothing else.
export type ChangeGuide = {
  published: boolean;
  explanation: string | null;
  calls: MigrationCalls | null;
  reviewedBy: string | null;
  reviewedAt: string | null;
  stale: boolean;
};
// consumers: the services seen calling the operation in the traffic of the version in force, names only (FR-303).
// The traffic samples the replay of the version proposed writes for an operation (FR-302): counts only, never a value
// (NFR-02); no call is « pas de trafic observé ». Null for an operation no replay sampled.
export type TrafficSamples = { samples: number; calls: number; sampledAt: string };
// What the last replay test the team's CI launched in Microcks found for an operation (FR-302): the examples replayed and
// failing, the traffic samples replayed and refused, and the calls the refused ones represent; counts only (NFR-02). Null
// while no test replayed anything of it.
export type ReplayedImpact = { examples: number; failedExamples: number; samples: number; refusedSamples: number; refusedCalls: number };
// One side of a channel of an Events API: its address, and whether the API sends or receives there, as far as the contract says.
export type ChannelSide = { address: string; direction: string };
// What was not compared of an Events contract, and why: a content in a language Foundry does not read (« format », « Avro »), a
// part the contract does not hold (« elsewhere », its reference), a channel without direction (« unsaid »); of a GraphQL schema, a
// type it names without declaring it (« undeclared »), as those a gRPC service uses.
export type UncomparedPlace = { channel: ChannelSide | null; location: string[]; kind: string; value: string };
export type UncomparedPlaces = { places: UncomparedPlace[]; others: number };
// What of a GraphQL schema changes: a « query », a « mutation », a « subscription » or a « type », its name; for a type, the first
// operations that lead to it (« QUERY film »), and how many others. Of a gRPC service, a « method », a « message » or an « enum », with the
// first methods that lead to it.
export type SchemaElement = { kind: string; name: string; calls: string[]; otherCalls: number };
export type OperationChanges = {
  operation: string;
  key: string;
  changes: ApiChange[];
  consumers: string[];
  samples?: TrafficSamples | null;
  replayed?: ReplayedImpact | null;
  // The side of the channel the operation is, of an Events API.
  channel?: ChannelSide | null;
  // What of the schema it is, of a GraphQL API.
  graphQl?: SchemaElement | null;
  // What of the service it is, of a gRPC one.
  grpc?: SchemaElement | null;
};
export type ProposingPullRequest = { repository: string; number: number; url: string; head: string };
export type VersionComparison = {
  currentVersion: string;
  proposedVersion: string;
  state: 'proposed' | 'merged';
  mergedAt: string | null;
  pullRequest: ProposingPullRequest;
  comparedAt: string;
  unavailable: boolean;
  operations: OperationChanges[];
  // The replay of the version proposed (FR-302): its pull request, when it was opened, how many verified examples it writes,
  // how many it leaves out because their operation is removed, and since when they are on the mock; null while none.
  replay: VersionReplay | null;
  // The first places that were not compared, and how many others.
  notCompared?: UncomparedPlaces;
  // The name of the version proposed, of a gRPC service: its package bears the version, so that it is another service.
  proposedApi?: string | null;
  // The other gRPC service the same pull request touches, whose comparison is not shown.
  leftAside?: string | null;
};
// testedAt: when the last replay test the team's CI launched in Microcks was launched; null while none was read.
export type VersionReplay = { url: string; openedAt: string; examples: number; withdrawn: number; importedAt: string | null; testedAt?: string | null };
// The date of the last pass that verified the page and whether it is older than the staleness threshold (NFR-03).
export type ApiChanges = {
  comparisons: VersionComparison[];
  firstVersion: boolean;
  importedAt: string | null;
  verifiedAt: string | null;
  stale: boolean;
  // Whether it is an Events API, whose operations are the sides of its channels.
  events?: boolean;
  // Whether it is a GraphQL API, whose operations are those of its schema and the types they use.
  graphQl?: boolean;
  // Whether it is a gRPC service, whose operations are its methods and the messages they use.
  grpc?: boolean;
};
// GET /api/consumer-notices (FR-303, NFR-02): the notices kept in the team space, the most recent first: a version a pull
// request still open proposes that breaks an operation a service of the team calls, dated by its comparison, with each
// such operation and the services of the team that call it. Names and a date only.
// subscribedTeam: the team space when it is told of the operation by its subscription only, no service of it seen (FR-303).
export type NoticedOperation = { operation: string; services: string[]; subscribedTeam?: string | null };
export type ConsumerNotice = { api: string; currentVersion: string; proposedVersion: string; noticedAt: string; operations: NoticedOperation[] };
export type ConsumerNotices = { notices: ConsumerNotice[] };
// GET, POST, DELETE /api/portal/apis/{name}/subscriptions (FR-303, NFR-03): beside each operation the comparisons change,
// by its verb and path, the teams subscribed the traffic does not show, dated, and the services seen whose team is
// subscribed; then the subscriptions of the caller's team: the operation it covers alone, null for the whole API.
export type DeclaredConsumer = { team: string; declaredAt: string };
export type OperationSubscribers = { key: string; declared: DeclaredConsumer[]; subscribed: string[] };
export type TeamSubscription = { operation: string | null; declaredAt: string };
export type ApiSubscriptions = { operations: OperationSubscribers[]; mine: TeamSubscription[] };
// GET /api/portal/apis/{name}/migration-guides[/review] (FR-304, FR-410, NFR-02): the guide of each breaking change of a
// comparison kept, deterministic: the change as diff.classifier v1 gave it, the calls before and after in C# drawn from a
// verified example (none when no verified example illustrates it; none after for an operation removed), its state, and once
// reviewed the owner team and the day, the explanation once accepted. The review names the owner team the person reviews
// for, none when they belong to none; the published guides are the accepted ones only.
export type MigrationCalls = { example: string; before: string; after: string | null };
export type MigrationGuide = {
  id: string;
  currentVersion: string;
  proposedVersion: string;
  operation: string;
  key: string;
  change: ApiChange;
  calls: MigrationCalls | null;
  state: 'proposed' | 'accepted' | 'rejected';
  explanation: string | null;
  reviewedBy: string | null;
  reviewedAt: string | null;
};
export type MigrationGuidesReview = { team: string | null; guides: MigrationGuide[] };
export type PublishedMigrationGuides = { guides: MigrationGuide[] };
// GET /api/portal/apis/{name}/calendar (EP-003-S10, NFR-03): the « Calendrier » panel of the « Changements » page of an
// API: the owner team of the person (null for anyone else, who only reads), the new version the most recent comparison
// proposes and since when the portal saw it on the mock (null while Microcks does not hold it), the old version and the
// day until which it stays served, with the team that fixed it and when (null while none was announced); no version while
// the API has no comparison. The date of the last pass that verified it, and whether it is stale.
export type CalendarNewVersion = { version: string; availableSince: string | null };
export type CalendarOldVersion = { version: string; servedUntil: string | null; changedBy: string | null; changedAt: string | null };
export type ApiCalendar = {
  team: string | null;
  // The owner team the person belongs to without the right « API: Manage »; null when they have it, or are of no owner team.
  missingRightIn: string | null;
  newVersion: CalendarNewVersion | null;
  oldVersion: CalendarOldVersion | null;
  verifiedAt: string | null;
  stale: boolean;
};
// GET /api/portal/apis/{name}/calendar/migrations (EP-003-S11, FR-303, NFR-02): the teams migrated to the new version over
// the teams seen calling either version, dated by the pass that counted the calls (null before a count), and the teams
// subscribed without traffic counted apart; for the owner team only, the teams remaining with the calls of each of their
// services by version, and the teams subscribed without traffic by name (null for anyone else). No version without
// comparison.
export type ServiceCalls = { service: string; oldCalls: number; newCalls: number };
export type RemainingTeam = { team: string; services: ServiceCalls[] };
export type TeamMigrations = {
  oldVersion: string | null;
  newVersion: string | null;
  migrated: number;
  total: number;
  verifiedAt: string | null;
  silent: number;
  remaining: RemainingTeam[] | null;
  silentTeams: string[] | null;
};
// GET /api/portal/apis/{name}/score: the last score of the contract of the API, its version, when it was scored, and its points
// for the agents and for the humans, in total and by family of criteria; the points of each criterion for its owner team only
// (null for anyone else).
// Each criterion with the family of the grid it belongs to: what it tells of the contract.
export type CriterionFamily = 'understand' | 'call' | 'recover' | 'secure' | 'follow';
export type FamilyPoints = { family: CriterionFamily; earned: number; possible: number };
export type CriterionPoints = { criterion: string; family: CriterionFamily; earned: number; possible: number };
// What to do on a criterion to earn points: those it brings for each audience, at how many places something lacks, and the
// first of them (« Claim › policyId »), none when it is the contract itself.
export type ScoreImprovement = { criterion: string; agents: number; humans: number; count: number; places: string[] };
// What is too heavy for an agent, by the one correction that lightens it, without any effect on the points: how many operations need
// it, and the first of them, the heaviest first. Each tells what the agent sends (more than 100 fields, or than 5 levels), or the list it
// receives: what a row weighs, from how many rows a page is too long, the maximum the contract writes, none when it writes none, and
// one that would do, none when a single row is too long. None for who does not own the API; absent from an older Foundry.
export type ReceivedList = { rowTokens: number; tooManyRows: number; maximum: number | null; suggestedMaximum: number | null };
export type HeavyOperation = { operation: string; sent: { fields: number; levels: number } | null; received: ReceivedList | null };
export type ScoreOverload = { correction: 'lighten-sends' | 'write-maximum' | 'lower-maximum'; count: number; operations: HeavyOperation[] };
// The status for an audience follows the share of the points, in percent, unless a limit of the contract keeps it lower:
// the reasons are then given, by code.
// What an agent may do of the API, or how ready it is for a person.
export type AgentStatus = 'human-only' | 'machine-readable' | 'agent-ready' | 'agent-native';
export type HumanStatus = 'not-ready' | 'basic' | 'almost-ready' | 'ready' | 'exemplary';
export type ReadinessStatus = AgentStatus | HumanStatus;
// The status kept since the grid changed: until when, and the points that lack to keep it after, none when only a limit is in
// the way; absent when the contract reaches its status.
export type ScoreGrace = { until: string; missingPoints: number };
export type AudienceScore = { earned: number; possible: number; percent: number; status: ReadinessStatus; limits: string[]; families?: FamilyPoints[]; criteria: CriterionPoints[] | null; grace?: ScoreGrace | null };
export type ContractScore = { version: string; scoredAt: string; agents: AudienceScore; humans: AudienceScore; improvements: ScoreImprovement[] | null; overloads?: ScoreOverload[] | null; moves?: ScoreMove[] };
// Why the points moved, the most recent first: when, the version scored then, the one cause, and for each audience its total
// and its status before and after; the criteria that moved for the owner team alone, null for anyone else.
export type ScoreStanding = Omit<AudienceScore, 'limits' | 'families' | 'criteria' | 'grace'>;
export type CriterionMove = { criterion: string; from: { earned: number; possible: number }; to: { earned: number; possible: number } };
export type AudienceMove = { from: ScoreStanding; to: ScoreStanding; criteria: CriterionMove[] | null };
export type ScoreMove = { at: string; version: string; cause: 'contract' | 'grid' | 'agent-card'; agents: AudienceMove; humans: AudienceMove };
// GET /api/portal/apis/{name}/scoring: whether the score is the one of the last contract, whose version it tells. To do or failed, it is not;
// failed, its owner team alone may have it tried again (POST .../scoring/restart).
export type Scoring = { version: string; state: 'to-do' | 'done' | 'verified' | 'failed'; canRestart: boolean };
// GET /api/agent-findings: each criterion the contract of an API of the team space does not meet in full for the agents, that its audit does
// not tell; the first places where something lacks, none when it is the contract itself. Never its points.
export type AgentFinding = { apiName: string; apiVersion: string; criterion: string; count: number; places: string[] };
// GET /api/portal/apis/{name}/guides: the guides the owner team wrote for its API in its repository, in its order, never verified; what
// was left out of them, and both limits, for that team only (null for anyone else, and when nothing was);
// for it only too, whether a private API of the same folder keeps them from the other teams.
export type GuideOutline = { name: string; title: string; changedAt: string | null };
export type GuidesLeftOut = { tooLong: string[]; tooMany: number; most: number; longestKilobytes: number };
export type ApiGuides = { owner: CatalogueOwner; guides: GuideOutline[]; leftOut: GuidesLeftOut | null; sharedWithPrivate: boolean };
// GET /api/portal/apis/{name}/guides/{guide}/text: one of them, by its file, its Markdown as written.
export type ApiGuide = GuideOutline & { owner: CatalogueOwner; text: string };
// GET /api/portal/apis/{name}/agent-card: the card of the agent that serves the API, declared by its owner team and checked in its form only,
// none when no agent serves it; the file that is not published and each place to correct, for that team only (null for anyone else, and
// when nothing is). The place is the path of a field, the number of a line (json), or empty for the whole file.
export type AgentSkill = { id: string; name: string; description: string; tags: string[] };
export type AgentAddress = { url: string; protocol: string; protocolVersion: string };
export type AgentScheme = { name: string; kind: 'apiKey' | 'http' | 'oauth2' | 'openIdConnect' | 'mutualTls' | 'other'; detail: string | null };
export type AgentCard = {
  name: string; description: string; version: string; skills: AgentSkill[]; addresses: AgentAddress[]; authentication: AgentScheme[]; changedAt: string | null;
};
export type AgentCardFault = { place: string; expected: 'json' | 'shorterFile' | 'text' | 'object' | 'list' | 'filledList' | 'uniqueIdentifier' | 'definedScheme' };
export type RefusedAgentCard = { file: string; faults: AgentCardFault[] };
export type ApiAgentCard = { owner: CatalogueOwner; card: AgentCard | null; refused: RefusedAgentCard | null };
// GET /api/portal/apis/{name}/contribution: what Foundry and Microcks add to the API, apart from the points of its contract;
// the points of each need for its owner team only (null for anyone else), and when its traffic was last compared with its
// contract (null when it never was).
export type NeedPoints = { need: string; earned: number; possible: number };
export type Contribution = { earned: number; possible: number; needs: NeedPoints[] | null; trafficComparedAt: string | null; moves?: ContributionMove[] };
// Its rises and falls, the most recent first: when a pass counted it, its total before and after, and the needs whose points
// changed for the owner team only (null for anyone else).
type PointsOf = Pick<NeedPoints, 'earned' | 'possible'>;
export type NeedMove = { need: string; from: PointsOf; to: PointsOf };
export type ContributionMove = { at: string; from: PointsOf; to: PointsOf; needs: NeedMove[] | null };
// GET and PUT /api/portal/apis/{name}/visibility (A5.2, principle 7): who may read the API, internal before any decision;
// the owner team of the person (null for anyone else, who only reads), the only one that may change it; and the journal
// of its decisions, the most recent first.
export type Visibility = 'public' | 'internal' | 'private';
export type VisibilityDecision = { person: string; team: string; at: string; from: Visibility; to: Visibility };
export type ApiVisibility = { visibility: Visibility; team: string | null; missingRightIn: string | null; decisions: VisibilityDecision[] };
// GET, PUT and DELETE /api/portal/apis/{name}/recette (FR-502): the address `foundry call --target recette` sends its calls
// to, null before any declaration; the owner team the person manages the API for, who may change it (null for anyone else,
// who only reads); the owner team they belong to without the right « API: Manage » (null otherwise); the former owner team
// whose address lapsed as it no longer owns the API (null otherwise); and the journal of its decisions, the most recent
// first. Foundry never calls that address.
export type RecetteDecision = { person: string; team: string; at: string; from: string | null; to: string | null };
export type ApiRecette = { address: string | null; team: string | null; missingRightIn: string | null; lapsed: string | null; decisions: RecetteDecision[] };
// GET /api/portal/apis/{name}/operations[/{operation}] (FR-103, FR-105, NFR-03): the page of an API and of one of its
// operations, as the last pass kept them: the card of the API (its owner and its version), the address of its mock in
// Microcks (null when Foundry knows none), the date of the last pass and whether it is stale, the operations of the version
// in force, and the operation asked (null on the page of the API) with the fields of its request, their type facts and the
// rules of the contract. Never a value of the traffic.
export type OperationEntry = { operation: string; key: string; group: string | null };
export type FieldBound = { value: string; exclusive: boolean };
export type FieldRules = {
  values: string[];
  minimum: FieldBound | null;
  maximum: FieldBound | null;
  minLength: number | null;
  maxLength: number | null;
  pattern: string | null;
  minItems: number | null;
  maxItems: number | null;
};
export type FieldType = { kind: string | null; items: string | null; format: string | null; unit: string | null };
export type OperationField = { name: string; place: string; type: FieldType; required: boolean; rules: FieldRules; meaning?: FieldMeaning };
// What the contract says of a field beside them, each as written and left out when it says nothing.
export type FieldMeaning = { description?: string; default?: string; example?: string; deprecated?: boolean };
// What a response of an operation carries: its status as the contract writes it, what the contract says of it, whether Foundry
// could read it, the type of its content, null for a response without content, and its fields, those of one item for a list.
export type OperationAnswer = { status: string; readable: boolean; type: FieldType | null; fields: OperationField[]; description: string | null };
// GET /api/portal/apis/{name}/channels?operation= (FR-101, FR-103): the channel of an operation of an Events API as the last
// pass read it in its AsyncAPI contract. What the contract does not say is left out or null; « readable » and « format » say
// why a content has no field, « reading » why there is no channel.
export type EventContent = { readable: boolean; type: FieldType | null; fields: OperationField[]; format?: string };
export type EventMessage = { name: string | null; title?: string; description?: string; contentType?: string; headers?: EventContent; payload: EventContent };
export type EventAccess = { security: string[]; securityOptional: boolean };
// « unresolved »: the contract places the server in another file, or does not hold it: only its name is known.
export type EventServer = { name: string; address: string | null; protocol: string | null; unresolved?: boolean; description?: string; access?: EventAccess };
export type EventChannel = {
  operation: string;
  // What the API does, whatever the version of the contract; null when the contract does not say.
  direction: 'sends' | 'receives' | null;
  address: string | null;
  description?: string;
  purpose?: string;
  // The servers the contract names for it, which it may declare none of; left out when it is on all of them.
  servers?: string[];
  // Whether the contract places it in another file, or does not hold it: its messages and its servers are not known.
  unresolved?: boolean;
  access?: EventAccess;
  parameters: OperationField[];
  messages: EventMessage[];
};
export type EventChannelPage = {
  api: string;
  version: string;
  operation: string;
  reading: 'read' | 'awaited' | 'unreadable' | 'undescribed' | 'tooLarge';
  channel: EventChannel | null;
  servers: EventServer[];
  // The operation in the console of Microcks; null when Foundry knows none.
  microcksUrl: string | null;
  // Null until a pass reads the mock of the operation.
  mock: EventMock | null;
};
// The queries and mutations of a GraphQL API (FR-101), each named by its verb then its name (« QUERY film »), and the subscriptions its
// schema declares, which Microcks does not simulate.
export type GraphQlReading = 'read' | 'awaited' | 'unreadable' | 'undescribed' | 'tooLarge' | 'unserved';
export type GraphQlOperations = {
  api: string;
  version: string;
  reading: GraphQlReading;
  operations: { operation: string; description: string | null; deprecated: boolean }[];
  subscriptions: string[];
};
// A field of a type, or an argument: its name from the start (« director.name »), its type as the schema writes it (« [Film!]! »).
export type GraphQlField = {
  name: string;
  type: string;
  nullable: boolean;
  description: string | null;
  // Empty when it is deprecated without a reason; null when it is not.
  deprecation: string | null;
  default: string | null;
  // The arguments it takes itself (« first: Int = 10 »).
  arguments: string[];
  // What the schema says of its type, when that is an enumeration or a scalar.
  typeDescription: string | null;
  // Those of its enumeration, and the types of its union or of its interface.
  values: { value: string; description: string | null; deprecated: boolean }[];
  oneOf: string[];
};
// Those left out are counted.
export type GraphQlFields = { shown: GraphQlField[]; leftOut: number };
export type GraphQlTypes = { choices: { name: string; description: string | null; fields: GraphQlFields }[]; leftOut: number };
// An example Microcks holds of an operation (FR-104, FR-105): its call, its response, and what the mock answers to this very call.
export type GraphQlExample = {
  name: string;
  query: string;
  // As JSON; null when the call has none.
  variables: string | null;
  response: string;
  answered: 'itself' | 'another' | 'nothing' | 'untold';
  // The example the mock gives instead; null unless it is another.
  given: string | null;
  // Null when the mock does not answer the call with this example, or when Foundry does not know the address of Microcks.
  curl: string | null;
  reviewed: boolean;
  microcksUrl: string | null;
};
export type GraphQlMock = {
  // The mock chooses by the values of the arguments, always gives its first example, or follows a rule set in Microcks.
  dispatch: 'arguments' | 'first' | 'rule';
  examples: GraphQlExample[];
  leftOut: number;
};
// One of them (FR-101, FR-103, FR-105); its detail is null unless Foundry read it, and its call when an example would be too large or too deep.
export type GraphQlOperationPage = {
  api: string;
  version: string;
  operation: string;
  reading: GraphQlReading;
  detail: {
    result: GraphQlField;
    arguments: GraphQlFields;
    // The input types the arguments name without opening them.
    inputs: GraphQlTypes;
    types: GraphQlTypes;
    // The command is null when Foundry does not know the address of Microcks, or when the mock holds no example.
    call: { query: string; variables: string; curl: string | null } | null;
  } | null;
  // Null until a pass reads the examples of the operation.
  mock: GraphQlMock | null;
  microcksUrl: string | null;
};
// The methods of a gRPC service Microcks serves (FR-101), each named as the contract names it (« CreateRefund »), what the contract says of the
// service, and the files the .proto file to download imports without holding them.
export type GrpcReading = 'read' | 'awaited' | 'unreadable' | 'undescribed' | 'tooLarge';
export type GrpcStreams = { sent: boolean; received: boolean };
export type GrpcMethods = {
  api: string;
  version: string;
  reading: GrpcReading;
  description: string | null;
  deprecated: boolean;
  // Its streams are null when the contract does not describe the method.
  methods: { method: string; description: string | null; deprecated: boolean; streams: GrpcStreams | null }[];
  imports: string[];
};
// A type by its name, one of another package by its whole name; « wellKnown » is given by Google, « missing » is in a file Microcks does not hold.
export type GrpcTypeKind = 'scalar' | 'message' | 'enumeration' | 'wellKnown' | 'missing';
export type GrpcField = {
  number: number;
  name: string;
  type: string;
  kind: GrpcTypeKind;
  label: 'singular' | 'optional' | 'required' | 'repeated' | 'map' | 'oneOf';
  // The type of the keys of a map, and the name of the exclusive choice; null for another field.
  key: string | null;
  choice: string | null;
  description: string | null;
  deprecated: boolean;
};
export type GrpcMessage = {
  name: string;
  description: string | null;
  deprecated: boolean;
  fields: GrpcField[];
  leftOut: number;
  // The numbers, the ranges and the names the message no longer uses, as the contract writes them.
  reserved: string[];
};
// What a method takes or gives: its message first, then those its fields name, each once; those left out are counted.
export type GrpcFlow = { type: string; kind: GrpcTypeKind; streamed: boolean; messages: GrpcMessage[]; leftOut: number };
export type GrpcEnumeration = {
  name: string;
  description: string | null;
  deprecated: boolean;
  values: { number: number; name: string; description: string | null; deprecated: boolean }[];
};
// An example Microcks holds of a method (FR-104, FR-105): its message, its response, and what the mock answers to this very message.
export type GrpcExample = {
  name: string;
  // As JSON.
  request: string;
  // As JSON, or the text of the error.
  response: string;
  // The gRPC status of the error (« NOT_FOUND »); null for a success.
  error: string | null;
  // « failed »: the response the mock chooses does not follow the contract, or the request holds several messages and it takes one; « unsent »: the message does not, and grpcurl refuses to send it.
  answered: 'itself' | 'another' | 'failed' | 'unsent' | 'untold';
  // The example the mock gives instead; null unless it is another.
  given: string | null;
  // Null when the mock does not answer the message with this example.
  command: string | null;
  reviewed: boolean;
  microcksUrl: string | null;
};
export type GrpcMock = {
  // The mock chooses by the values of the fields it compares, always gives the same example, or Foundry does not know.
  dispatch: 'fields' | 'same' | 'untold';
  compared: string[];
  examples: GrpcExample[];
  leftOut: number;
};
export type GrpcMethodPage = {
  api: string;
  version: string;
  method: string;
  reading: GrpcReading;
  // Null unless Foundry read the method.
  detail: {
    description: string | null;
    deprecated: boolean;
    sent: GrpcFlow;
    received: GrpcFlow;
    // What the mock of Microcks serves of its streams: all, a single message of the one received, of the one sent, or of both.
    mock: 'whole' | 'oneReceived' | 'oneSent' | 'oneEachWay';
    // Null when an example would be too large or too deep, or holds a type the contract misses.
    // Its command is null when the mock holds no example to answer with.
    call: { message: string; command: string | null } | null;
    enumerations: GrpcEnumeration[];
    missingFiles: string[];
  } | null;
  // Null until a pass reads the examples of the method.
  mock: GrpcMock | null;
  // Where the mock answers, host and port; null when the administrator of Foundry did not give it.
  mockAddress: { address: string; tls: boolean } | null;
  microcksUrl: string | null;
};
// The mock of the operation (FR-104, FR-105): whether Microcks sends its messages by itself, else why not; the interval and where to
// listen, not given when it does not; its examples as Microcks holds them, and how many of them are not given. « unconfirmed »: Microcks
// does not tell whether it sends over the protocols of the operation, so that no interval is given.
export type EventMockStanding = 'sent' | 'unconfirmed' | 'noComponent' | 'stopped' | 'intervalNotServed' | 'onRequest' | 'noExample' | 'noProtocol';
// The protocol as Microcks names it (KAFKA), whether Microcks sends over it as shipped, else it does not tell, its broker, null when Microcks does not tell it, and the topics, queues or paths on it.
export type EventMockTarget = { protocol: string; confirmed: boolean; broker: string | null; destinations: string[] };
export type EventExample = {
  name: string;
  // The place of its message among those of the channel; null when neither Microcks nor the contract tells it.
  message: number | null;
  headers: { name: string; value: string }[];
  content: string;
  ofContract: boolean;
  reviewed: boolean;
  microcksUrl: string | null;
};
export type EventMock = { standing: EventMockStanding; everySeconds: number | null; targets: EventMockTarget[]; destinationsLeftOut: number; examples: EventExample[]; leftOut: number };
// An example of an operation a merged pull request delivered (EP-001-S07, FR-104, NFR-02): its name, nominal or error with
// the status of its response when known, its technique and the kinds of origin of its values (never a value), who
// reviewed it and when (null for the team's rule, the date null for an older line of the journal), and when it merged.
// Its last test in Microcks, passed or failed, and when it was launched (null when no test replayed it), and whether it is
// verified, as Foundry decides it: reviewed by a person and its last test passed (EP-001-S13).
export type ExampleLastTest = { outcome: 'passed' | 'failed'; at: string };
export type OperationExample = {
  example: string;
  kind: 'nominal' | 'error';
  status: string | null;
  technique: string;
  origins: string[];
  reviewedBy: string | null;
  reviewedAt: string | null;
  deliveredAt: string;
  verified: boolean;
  lastTest: ExampleLastTest | null;
  // Its request and its response as Microcks imported them from the example delivered, bodies as text (EP-001-S22); none
  // for one of the team's rule, or whose request the last pass did not keep.
  exchange?: ExampleExchange | null;
  // Its address in the console of Microcks (P1.4), when the last pass read it there.
  microcksUrl?: string;
};
export type ExampleExchange = { request: string; status: string | null; response: string | null };
// Those a person reviewed, then apart those the team's rule accepted; never one whose pull request did not merge. Whether
// the operation has reviewed examples and every one of them is verified, as Foundry decides it (EP-001-S13).
export type OperationExamples = { reviewed: OperationExample[]; automatic: OperationExample[]; allVerified: boolean };
// The traffic counted of an operation (EP-001-S11, FR-103, NFR-02, NFR-03): whether it was observed in the last seven days of
// counts, its calls, when the pass counted them and how long ago, « ancienne » beyond the threshold, and the calls of each
// field of its request the counts cover. Numbers and dates only, never a value of the traffic.
export type FieldTraffic = { name: string; calls: number };
// A service seen calling an operation in the traffic counted, by the name the traffic gave it, and its calls (EP-003-S01).
export type ConsumerTraffic = { service: string; calls: number };
export type OperationTraffic = {
  observed: boolean;
  calls: number;
  countedAt: string;
  ageMinutes: number;
  stale: boolean;
  fields: FieldTraffic[];
  // The services seen calling it, the most calls first, and the calls of no named caller (EP-003-S01).
  consumers: ConsumerTraffic[];
  unidentified: number;
};
// The operations of the API observed, out of those of the version in force, dated as the traffic of an operation.
export type ApiTraffic = { observed: number; operations: number; countedAt: string; ageMinutes: number; stale: boolean };
// The request of a reviewed example, which the trial starts from (EP-001-S08): its verb, its path, its query string
// (empty when none), the headers it declares and its body as text (empty when none).
export type ExampleRequest = { method: string; path: string; query: string; headers: Record<string, string>; body: string };
// What the person changed in that request (P1.5): values of its path by their names, its whole query string, its body as text;
// each absent when it stays as the example writes it.
export type TrialParameter = { name: string; value: string };
export type TrialChanges = { path?: Record<string, string>; query?: TrialParameter[]; body?: string };
// A reviewed example that pre-fills the trial: its name, nominal or an error, the status of its response when known, its request.
export type TryableExample = { example: string; kind: 'nominal' | 'error'; status: string | null; request: ExampleRequest };
// The trial of an operation on the mock of its API (EP-001-S08, FR-104, FR-105): its one target, the address of the mock,
// and the reviewed examples whose request the last pass kept; none when Foundry knows no Microcks.
export type OperationTrial = { target: string; examples: TryableExample[] };
// The answer of the mock to the trial, as it is: its status, its media type and its body as text (EP-001-S08).
export type MockAnswer = { status: number; mediaType: string; body: string };
export type OperationPage = {
  operation: string;
  key: string;
  group: string | null;
  // What the contract says of the operation, as written; none when it says nothing (EP-001-S18, FR-103).
  description?: string | null;
  fields: OperationField[];
  // The accesses that open it (« http bearer »), any of them, and whether it also opens without any; null before the pass that reads them.
  security?: string[] | null;
  securityOptional?: boolean;
  // What the contract says of its fields waits for the next pass.
  awaitsMeanings?: boolean;
  // The statuses of the responses the contract declares, then what each carries; null before the pass that reads it.
  responses?: string[] | null;
  answers?: OperationAnswer[] | null;
  examples?: OperationExamples | null;
  // The address of the operation in the console of Microcks (P1.4); none when Foundry knows no Microcks.
  microcksUrl?: string;
  traffic?: OperationTraffic | null;
  trial?: OperationTrial | null;
  // The fields the version in force added to its request, with that version (EP-001-S23, FR-301); none when it added
  // none, or when Foundry keeps no comparison that delivered it.
  added?: AddedFields | null;
};
// A field added to the request of an operation by its place (« body », « query »…) and its name, as its fields name it.
export type AddedField = { place: string; name: string };
export type AddedFields = { version: string; fields: AddedField[] };
// The divergences of one operation of the API, counted at the last pass (EP-001-S24, FR-102): its breaking and
// non-breaking divergences, and how many of them its team accepted. Numbers only, never a value of the traffic.
export type OperationDivergenceCount = { operation: string; key: string; breaking: number; nonBreaking: number; accepted: number };
// The divergences of the API, dated as on its card, and those of each operation that has one (EP-001-S24).
export type ApiPageDivergences = { api: CatalogueDivergences; operations: OperationDivergenceCount[] };
// The examples delivered of one operation of the API, for the tab « Exemples » of its page (EP-001-S24, FR-104).
export type ApiOperationExamples = { operation: string; key: string; group: string | null; examples: OperationExamples };
// GET /api/portal/client-generator (FR-411, EP-004-S02): the client generator Foundry pins (Kiota) and its version, and
// for each language delivered the packages its client needs, as Kiota lists them at that version, the same for every API.
export type ClientPackage = { name: string; version: string };
// The last successful proof of the version of Kiota pinned in a language (EP-004-S03, FR-404): when, on which reference
// contract, with how many verified examples, and whether it is older than the staleness threshold of the portal; null before
// the first one.
export type GeneratorProof = { provedAt: string; contract: string; examples: number; stale: boolean };
// GET /api/admin/sdk-repositories, GET /api/portal/apis/{name}/sdk-repositories (EP-007): the repositories the
// administrators created and gave to Foundry to hold the SDK of an API in a language (csharp), each « toInitialize » until
// its owner team initialises it.
// Its state (EP-007): toInitialize, initializing with the link to the pull request of its initialisation; then, with the
// version of the contract its code is generated from, upToDate, regenerationInReview with the version its pull request
// proposes and its link, regenerationExpected with the version in force, or autonomous when no version is in force; unknown
// while its forge tells nothing of it; initializable when the
// caller may initialise it now (owner team); its address, the page of the repository on its forge, on the « SDK » tab.
export type SdkRepository = { api: string; language: string; forge: string; repository: string; state: string;
  address?: string | null; pullRequest?: string | null; contract?: string | null; regeneration?: string | null; initializable?: boolean };
export type SdkRepositories = { repositories: SdkRepository[] };
// The commands that generate the client in a language, of the whole API and of the operations called alone: {api} and
// {operation} stand for words the page writes as a shell reads them (EP-004-S20, EP-004-S22).
export type ClientCommands = { client: string; operations: string };
// How far Kiota says it has brought a language.
export type ClientMaturity = 'experimental' | 'preview' | 'stable';
// A language a client is generated in, whether Foundry proved it or not: its packages and its commands.
export type OfferedLanguage = { language: string; maturity: ClientMaturity; packages: ClientPackage[]; commands: ClientCommands };
// The same with its own proof, none before the first one.
export type ClientLanguage = OfferedLanguage & { proof?: GeneratorProof | null };
export type ClientGenerator = { generator: string; version: string; languages: ClientLanguage[] };
// GET /api/partner/client-generator (EP-006-S10): the same for a partner, told whether each language is proved, never the proof.
export type PartnerClientLanguage = OfferedLanguage & { proved: boolean };
export type PartnerClientGenerator = { generator: string; version: string; languages: PartnerClientLanguage[] };
export type ApiPage = {
  name: string;
  version: string;
  owner: CatalogueOwner;
  mockUrl: string | null;
  verifiedAt: string | null;
  stale: boolean;
  operations: OperationEntry[];
  operation: OperationPage | null;
  traffic?: ApiTraffic | null;
  // How Microcks serves the API (« REST », « EVENT », « GRAPHQL », « GRPC »), the dated summary of its last audit, never its
  // detail, its divergences by operation, and the examples of each operation (EP-001-S24).
  protocol?: string;
  audit?: CatalogueAudit | null;
  divergences?: ApiPageDivergences | null;
  examples?: ApiOperationExamples[];
  // The bound repository that carries its contract (EP-001-S23); none when Foundry knows none.
  repository?: string | null;
  // Whether its contract in force can be downloaded: never one only proposed.
  downloadable?: boolean;
  // When Microcks imported it; with its name, its protocol and its version, all that is read of an API no team owns (A4.2).
  importedAt?: string | null;
};
// GET /api/portal/search?q= (EP-001-S05, FR-106): the APIs, operations and fields of the catalogue whose name each word
// typed starts, the APIs first, then what their agents can do, the operations and the fields, 50 at most, and how many were
// found in all. A result leads to the page of its API, or of its operation.
export type CatalogueSearchResult = {
  kind: 'api' | 'skill' | 'operation' | 'field';
  api: string;
  version: string;
  owner: CatalogueOwner;
  operation: string | null;
  field: string | null;
  // What the agent that serves the API can do, for a skill found on its card.
  skill?: string | null;
  // How Microcks serves the API and when it imported it: with the owner, all that is read of an API no team owns (A4.2).
  protocol?: string;
  importedAt?: string | null;
};
export type CatalogueSearch = { results: CatalogueSearchResult[]; total: number };
// The filters a person chooses (FR-101): « Toutes », « Mes API » (the teams of their identity) or « Sans propriétaire », and a
// protocol, none for every protocol; they add up.
// The state filter (FR-101, EP-001-S15, EP-001-S10): the APIs without contract, those whose proposed contract is in review
// or accepted, or those with a contract / traffic divergence their team did not accept; none for every state.
export type CatalogueScope = 'all' | 'mine' | 'common';
export type CatalogueState = 'without-contract' | 'proposed' | 'divergences';
// The order of the APIs (EP-001-S19): by last verification, the most recently checked first, or by name; Foundry's own
// order, by name, when none is given.
export type CatalogueSort = 'verified' | 'name';
export type CatalogueFilter = { scope: CatalogueScope; protocol: string | null; state?: CatalogueState | null; sort?: CatalogueSort | null };

// GET /api/portal/apis/{name}/proposed-contract (EP-001-S15, FR-107, NFR-02): the proposed contract of an API without
// contract, proposed and not verified: its version, its team, its dated review and its shape (each operation, its fields,
// where they stand, whether they are required and their types), never a value of the traffic, the reason of a decision
// nor who decided. For a name the catalogue does not hold without contract: name and version null, no operation, owner
// and review left out.
export type ProposedContractField = { place: string; path: string; required: boolean; types: string[] };
export type ProposedContractOperation = { method: string; path: string; fields: ProposedContractField[] };
export type ProposedApiContract = {
  name: string | null;
  version: string | null;
  owner?: CatalogueOwner | null;
  proposedContract?: CatalogueProposal | null;
  operations: ProposedContractOperation[];
};

// GET /api/team-memory and POST /api/team-memory/discard (E4.2): the values the team confirmed, to promote or discard.
export type LearnedValue = { field: string; value: string; confirmations: number };
export type TeamMemory = {
  proposed: LearnedValue[];
  promoted: { file: string; field: string; values: number }[];
  threshold: number;
};

// GET /api/dictionary-proposals and POST /api/dictionary-proposals/discard (E4.7): values seen in traffic that a
// dictionary lacks.
export type ObservedValue = { field: string; value: string; observations: number; dictionary: string };
export type DictionaryProposals = { proposed: ObservedValue[]; threshold: number };

// GET /api/skills (E4.1): the skills and agents of the company and of the team, and the files refused with the code of
// their reason.
export type TeamSkill = {
  name: string;
  from: string;
  kind: string;
  file: string;
  description: string;
  commit: string | null;
};
export type RefusedSkill = { from: string; file: string; reason: string };
export type TeamSkills = { skills: TeamSkill[]; refused: RefusedSkill[] };

// A change of the team folder (E5.3), as the person asks it: a dictionary rewritten, the confidence threshold, a learned
// value promoted into the memory (E4.2) or a value seen in traffic promoted into its dictionary (E4.7).
export type TeamFolderEdit =
  | { kind: 'dictionary'; name: string; text: string }
  | { kind: 'threshold'; threshold: string }
  | { kind: 'memory'; field: string; value: string }
  | { kind: 'observed'; field: string; value: string };

// POST /api/team-folder/.../preview (E5.3, E1.10): the pull request the change would open, its diff and the flags of
// its no-secret check, in the language of the request.
export type TeamFolderChange = {
  path: string;
  branch: string;
  addedLines: number;
  removedLines: number;
  diff: { kind: 'ADDED' | 'REMOVED' | 'UNCHANGED'; text: string }[];
  title: string;
  body: string;
  flags: { reason: string; path: string; detail: string; message: string }[];
};

// GET /api/team-folder/settings (E5.3, §11 Languages, §11 Données): the pull request language and the retention in days
// of the team space, each given as written in config.yaml and marked not valid when it is not one, with the bounds of the
// retention.
export type SpaceSettings = {
  language: string;
  languageValid: boolean;
  retentionDays: string;
  retentionValid: boolean;
  retentionMinimum: number;
  retentionMaximum: number;
  // Whether who reads them may change them (« Team context: Manage », A2.2).
  manageable: boolean;
};

// The settings a person changed, each left out when unchanged (POST /api/team-folder/settings/preview and /pull-request).
export type SettingsChange = { language?: string; retentionDays?: string };

// GET /api/microcks/connection (NFR-003): the Microcks of the instance, its read-only service account and whether it
// answers (null: Foundry cannot ask).
export type MicrocksConnection = { configured: boolean; url: string | null; serviceAccount: string; reachable: boolean | null };

// GET /api/storage/connection (#618 AC-04): where the instance keeps its state, chosen by its administrator, and whether
// its database answers (null: files, or Foundry cannot say).
export type StorageConnection = { mode: 'file' | 'sqlite' | 'postgresql'; reachable: boolean | null };

// GET /api/traffic/divergences/follow-ups (E2.6, E2.10, E2.13): how the team follows its divergences up: its mode, how a
// contract update is proposed, the treatment of each rule, the APIs whose mode it overrides and the follow-up of each
// divergence.
export type DivergenceReference = {
  apiName: string;
  apiVersion: string;
  operation: string;
  part: string;
  location: string;
  field: string;
  rule: string;
};
export type FollowUp = {
  divergence: DivergenceReference;
  treatment: string;
  alert: boolean;
  pullRequest: string;
  awaitsDecision: boolean;
  choice: string;
  decider?: string | null;
  decidedAt?: string | null;
};
export type DivergenceFollowUps = {
  mode: string;
  update: string;
  rules: { rule: string; treatment: string }[];
  apis: { apiName: string; apiVersion: string; mode: string }[];
  followUps: FollowUp[];
  alerts: number;
};

// GET /api/traffic/divergences (E2.9, E2.11): the field-level divergences between each contract and its traffic, each
// with the rule that classified it, what the contract declares, the values the traffic shows and the traces that prove it.
export type DeclaredField = { required: boolean; type: string; format: string; enumeration: string[] };
export type DivergenceValue = { value: string; calls: number };
export type FieldDivergence = {
  part: string;
  location: string;
  field: string;
  rule: string;
  impact: string;
  level: string;
  calls: number;
  of: number;
  declared: DeclaredField | null;
  values: DivergenceValue[];
  otherValues: number;
  withheldValues: number;
  evidence: string[];
  unlistedEvidence: number;
};
export type OperationDivergences = {
  operation: string;
  calls: number;
  impact: string;
  divergences: FieldDivergence[];
  unlisted: number;
  unreadCalls: number;
  unnamedFields: number;
};
export type ApiDivergences = { apiName: string; apiVersion: string; source: string; artifact: string; operations: OperationDivergences[] };
export type FieldDivergenceList = {
  algorithm: string;
  rules: { rule: string; impact: string; level: string }[];
  apis: ApiDivergences[];
  unreached: string[];
};

// GET /api/traffic/divergences/test-proposal (E2.10): the Microcks test of an operation, proposed and never run.
export type MicrocksTestProposal = {
  apiName: string;
  apiVersion: string;
  operation: string;
  service: string;
  address: string;
  contractChanged: boolean;
};

// POST /api/proposals/{id}/pull-request (E1.5): the repository and base branch the pull request is opened onto, and
// the pull request opened.
export type PullRequestTarget = { forge: string; repository: string; base: string };
export type OpenedPullRequest = { address: string; branch: string };

// GET /api/contracts/sources (E2.4): the primary and secondary source of each contract of the team space, the secondary
// compared with its primary, and the contract sources that did not answer.
export type ArtifactSource = { source: string; artifact: string; key: string };
export type ApiSources = {
  apiName: string;
  apiVersion: string;
  primary: ArtifactSource;
  secondary: ArtifactSource | null;
  comparison: string;
  operations: number;
};
export type ContractSources = { apis: ApiSources[]; unreached: string[] };

// GET /api/traffic (E2.1, E2.3, E2.7): the traffic listener of the team space, its reception report, the protocols it
// receives, its team token masked, the body attributes it reads, and the endpoint a Collector exports to.
export type TrafficProtocol = { name: string; address: string; received: boolean };
export type TrafficListener = {
  receiving: boolean;
  switchedOff: boolean;
  lastReceivedAt: string | null;
  exchanges: number;
  ignoredSpans: number;
  incomplete: number;
  maskedToken: string | null;
  requestBodyAttributes: string[];
  responseBodyAttributes: string[];
  retentionDays: number;
  endpoint: string;
  protocols: TrafficProtocol[];
};

// GET /api/traffic/candidates (E2.3, E2.16): the APIs that received traffic, the candidate examples each gave, and
// whether the caller's team may open them (API ownership rule).
export type CandidateApi = {
  apiName: string;
  apiVersion: string;
  source: string;
  owners: string[];
  common: boolean;
  changeable: boolean;
  candidates: number;
  operations: number;
  incomplete: number;
  leftOut: number;
  sameArguments: number;
  // The calls of a GraphQL API that give no example, by reason, the most frequent first.
  unread: { reason: string; calls: number }[];
};
export type TrafficCandidates = { apis: CandidateApi[]; unreached: string[] };

// POST /api/traffic/har (E2.17): what one HAR import added.
export type HarReport = { exchanges: number; ignored: number; incomplete: number };

// GET /api/traffic/path-patterns (E2.8, E2.12) and the decisions on it: the patterns of the traffic with the origin of
// each parameter name, and the journal of the decisions, most recent first.
export type PathParameter = { name: string; origin: string; detail: string | null };
export type PathPattern = { pattern: string; status: string; calls: number; observed: string[]; parameters: PathParameter[] };
export type PathDecision = { decision: string; pattern: string; corrected: string | null; decider: string; decidedAt: string };
export type PathPatterns = {
  algorithm: string;
  patterns: PathPattern[];
  hidden: number;
  unreached: string[];
  decisions: PathDecision[];
};

// POST /api/workflows/scenarios, /traffic and /arazzo-examples (E3.1 to E3.8): the Arazzo workflows Foundry builds, each
// with its steps grounded in the contract or flagged, the checks of its file, and the links deduced from traffic.
export type WorkflowStepInput = { parameter: string; in?: string; fromStep: string; output?: string; origin?: string | null };
export type WorkflowStepOutput = { name: string; expression: string; origin?: string | null };
export type WorkflowStep = {
  position: number;
  text: string;
  stepId: string;
  operation: string;
  example: string;
  inputs: WorkflowStepInput[];
  outputs: WorkflowStepOutput[];
  criteria: string[];
  flag: string;
  detail: string;
};
export type ScenarioWorkflow = {
  scenario: string;
  name: string;
  feature: string;
  workflowId: string;
  built: boolean;
  file: string;
  steps: WorkflowStep[];
  document: string;
  builtFrom?: string;
};
export type UnreadCount = { kind: string; count: number };
export type WorkflowDelivery = { scenario: string; workflowId: string; file: string; digest: string; checks: { deliverable: boolean; checks: CheckVerdict[] } };
export type LinkParameter = { name: string; expression: string };
export type DeducedLink = { operation: string; status: string; target: string; targetId: string; parameters: LinkParameter[]; calls: number };
export type ContractLinksPreview = {
  file: string;
  links: DeducedLink[];
  refused: DeducedLink[];
  addedLines: number;
  removedLines: number;
  diff: CorrectionLine[];
  digest: string;
};
export type ScenarioWorkflowsPreview = {
  workflows: { workflows: ScenarioWorkflow[]; unread: UnreadCount[]; deducedLinks?: DeducedLink[] };
  deliveries: WorkflowDelivery[];
  links?: ContractLinksPreview | null;
};
export type JourneyVariant = { operations: string[]; sessions: number; traceSessions?: number };
export type Journey = { correlation: string; review: boolean; sessions: number; traceSessions?: number; variants: JourneyVariant[] };
export type TrafficWorkflow = { workflow: ScenarioWorkflow; journey: Journey };
export type TrafficWorkflowsPreview = {
  workflows: { workflows: TrafficWorkflow[]; unread: UnreadCount[] };
  deliveries: WorkflowDelivery[];
};
export type Propagated = { parameter: string; expression: string; value: string };
export type ArazzoStep = {
  position: number;
  stepId: string;
  operation: string;
  example: string;
  reuse: string;
  values: Propagated[];
  flag: string;
  detail: string;
};
export type ArazzoWorkflow = { workflowId: string; steps: ArazzoStep[] };
// 201 with the proposal that holds the new examples, 200 and none when nothing is new.
export type ArazzoCompletion = {
  examples: { file: string; submitted: boolean; workflows: ArazzoWorkflow[]; unreadWorkflows: number };
  proposal: ReviewedProposal | null;
};
// What the workflow resources are sent: the contract and the feature files (each with its path), or the contract and how
// the traffic is correlated.
export type GherkinWorkflowSources = { contract: File; features: FeatureUpload[] };
export type Correlation = { header: string; traceFallback: boolean };
export type TrafficWorkflowSources = { contract: File; correlation: Correlation };
// A file Foundry built, under the name it gives it.
export type BuiltFile = { name: string; text: string };

// A refusal of Foundry: the message it wrote, its reason and the parameters of the reason, to write the message again
// in another language.
export class FoundryRefusal extends Error {
  readonly reason: string | undefined;
  readonly parameters: unknown[];

  constructor(message: string, reason?: string, parameters: unknown[] = []) {
    super(message);
    this.reason = reason;
    this.parameters = parameters;
  }
}

// The page « Connecter un agent » (EP-002-S03, FR-206, NFR-04), GET /api/portal/agents: the address of API Foundry MCP the
// instance publishes (null while it publishes none), the accesses an agent the person connects receives (the team context of
// the team space they work in, the permissions Foundry grants it), the tools the server exposes with their use, and what else an agent reads of the
// portal. Never a token nor a secret.
export type AgentToolUse = 'read' | 'review' | 'administer';
export type AgentConnection = {
  address: string | null;
  teamContext: string | null;
  permissions: string[];
  tools: { name: string; use: AgentToolUse }[];
  alsoAvailable: string[];
};

// The « Partenaires » tab of the page of an API (FR-601), GET /api/portal/apis/{name}/partners, and what PUT and DELETE
// …/partners/{company} answer once they opened or closed it: each partner company the platform declares, whether the API is
// open to it, whether the person, of its owner team, may change it, and the journal of its decisions, the most recent first.
// « awaiting »: the import of the company proposed to open the API, and its owner team has yet to confirm it (PUT) or to dismiss it
// (DELETE …/partners/{company}/proposal); absent from an older Foundry.
export type PartnerCompanyOpening = { company: string; name: string; open: boolean; awaiting?: boolean };
export type PartnerDecisionKind = 'opening' | 'closing' | 'dismissal';
export type PartnerDecision = { by: string; at: string; company: string; companyName: string; kind: PartnerDecisionKind };
// What the owner team masks from every partner (FR-602): an operation, by its verb and path and its name; one of its fields, at
// its place in the request or in a response, with its status; or one of its examples. Neither a field nor an example: the whole
// operation. A mask hides its part, hides nothing any longer (absent from the contract in force), or hides a field a request
// now requires.
export type PartnerMaskedField = { place: string; status: string | null; path: string };
export type PartnerMask = { operation: string; name: string; field: PartnerMaskedField | null; example: string | null };
export type PartnerMaskStanding = 'hiding' | 'absent' | 'required';
export type PartnerMaskInForce = { mask: PartnerMask; standing: PartnerMaskStanding };
export type PartnerMaskKind = 'masking' | 'lifting';
export type PartnerMaskDecision = { api: string; by: string; at: string; kind: PartnerMaskKind; mask: PartnerMask };
// The operations that may still be masked, whole or in part.
export type MaskableOperation = { operation: string; name: string };
// GET /api/portal/apis/{name}/partner-masks?operation=: what may still be masked in one of them, for the owner team alone; a
// field a request requires is named, and cannot be.
export type MaskableField = { field: PartnerMaskedField; required: boolean };
export type MaskableParts = { operation: string; fields: MaskableField[]; examples: string[] };
// PUT /api/portal/apis/{name}/partner-masks: masks this part, or lifts its mask.
export type PartnerMaskMove = { operation: string; field?: PartnerMaskedField; example?: string; masked: boolean };
export type PartnerOpenings = {
  api: string;
  changeable: boolean;
  // The owner team the person belongs to without the right « Partners: Manage »; null for anyone else.
  missingRightIn: string | null;
  companies: PartnerCompanyOpening[];
  decisions: PartnerDecision[];
  masks: PartnerMaskInForce[];
  maskDecisions: PartnerMaskDecision[];
  maskable: MaskableOperation[];
  // How many texts of the contract at least one company does not read, because they name what is masked or a name it may not read, for the owner team alone.
  withheld: number;
  // How many breaking changes with a published guide a company the API is open to does not read, or not whole; for the owner team alone.
  guidesWithheld: number;
};
// GET /api/portal/apis/{name}/partner-mocks (FR-604): how the mock of each partner company stands, derived by Foundry from what
// was decided and from what Microcks serves; when it was asked for, or imported; what it serves once imported alone.
export type PartnerMockStanding = 'awaitingRepository' | 'awaitingWorkflow' | 'preparing' | 'imported' | 'withdrawing';
export type PartnerMock = {
  company: string; companyName: string; mock: string; standing: PartnerMockStanding; at: string | null;
  served: { version: string; operations: number; examples: number } | null;
};
export type PartnerMocks = { api: string; microcksRead: boolean; mocks: PartnerMock[] };

// GET and PUT /api/admin/sandbox-repository (FR-604): the repository the mocks come through, how its workflow stands on the forge,
// and the pull requests Foundry opened there; null before the first declaration.
export type SandboxWorkflowStanding = 'toMerge' | 'toUpdate' | 'inPlace' | 'unread';
export type DeclaredSandbox = {
  forge: string; name: string; by: string; at: string; workflow: SandboxWorkflowStanding; workflowPullRequest: string | null; mocksPullRequests: MocksPullRequest[];
};
// A pull request of the mocks open there; pending when it waits for a person.
export type MocksPullRequest = { number: number; address: string; pending: boolean };
// Unreadable: the last declaration can no longer be read, and is to be made again.
export type SandboxRepository = { repository: DeclaredSandbox | null; unreadable: boolean };

// GET /api/partner-decisions (FR-601, FR-602): the openings, the closings and the masks of the APIs of the team space, the most
// recent first.
export type TeamPartnerDecision = PartnerDecision & { api: string };
// The recette address of an API of the team space declared, changed or withdrawn (FR-502), without the address.
export type TeamRecetteDecision = { api: string; by: string; at: string; kind: 'declaration' | 'withdrawal' };
// The third list is absent from an older Foundry.
export type TeamPartnerDecisions = { decisions: TeamPartnerDecision[]; masks: PartnerMaskDecision[]; recettes?: TeamRecetteDecision[] };

// The « Portail partenaires » (FR-601, principle 7), GET /api/partner/catalogue, for a person of a partner company alone: their
// company and the APIs open to it, by name, each with its version and the date the projection verified it; nothing else.
export type PartnerApi = { name: string; version: string; verifiedAt: string };
// Whether the person is the administrator declared for their company (FR-603), and the notices of the breaking changes of these
// APIs (FR-609), the most recent first; both absent from an older Foundry.
export type PartnerCatalogue = { company: string; name: string; apis: PartnerApi[]; administrator?: boolean; notices?: PartnerNotice[] };
// A breaking change of an operation of an API open to the company, the day the owner team published its migration guide.
export type PartnerNotice = { api: string; operation: string; publishedOn: string };

// GET /api/partner/search (FR-106, FR-602): the APIs, the operations and the fields of that view a term finds, and how many.
export type PartnerSearchResult = PartnerApi & { kind: 'api' | 'operation' | 'field'; operation: string | null; field: string | null };
export type PartnerSearch = { results: PartnerSearchResult[]; total: number };

// The portal at the address of a partner company (FR-603), GET /api/partner/portals/{company}: the company, and the address of
// the sign-in at its identity provider while no one is signed in; null once a person of that company is. A former address of the
// portal answers too, and « address » names the present one (absent from an older Foundry). Any other address is refused with
// PageNotFound, whether the company exists, was withdrawn or never was.
export type PartnerPortalAddress = { company: string; name: string; address?: string; signIn: string | null };

// GET and POST /api/admin/partner-companies (FR-603): the partner companies the platform welcomes, by name, each with the issuer
// that federates its people, its administrator, the address of its portal, who declared it and when, who changed it last and
// when, and how many APIs its people see; no administrator, nobody and no date for a company the settings of the platform seed,
// whose « revision » is null: it is neither changed nor withdrawn here. The revision of another one is the last decision made
// about it, which a change or a withdrawal gives back. Then the journal of what was decided, the most recent first.
export type PartnerCompany = {
  company: string;
  name: string;
  address: string;
  issuer: string;
  administrator: string | null;
  declaredBy: string | null;
  declaredAt: string | null;
  changedBy: string | null;
  changedAt: string | null;
  revision: string | null;
  // None when Foundry cannot count them for now.
  openApis: number | null;
};
export type PartnerCompanyDecision = {
  by: string;
  at: string;
  company: string;
  kind: 'declaration' | 'change' | 'withdrawal';
  changes: { subject: 'name' | 'address' | 'issuer' | 'administrator'; from: string | null; to: string | null }[];
};
export type PartnerCompanies = { companies: PartnerCompany[]; decisions: PartnerCompanyDecision[] };
// POST /api/admin/partner-companies/import, once the company is declared: what became of each API the file names: to be confirmed by
// its owner team, decided by it already, owned by no team, or not found in the catalogue; then how many it counts without naming
// them. None when that could not be read: the company is declared all the same.
export type PartnerCompanyImported = {
  imported: { name: string; awaiting: string[]; decided: string[]; withoutOwner: string[]; notFound: string[]; unnamed: number } | null;
};
export type PartnerCompanyDeclaration = { name: string; issuer: string; administrator: string };
// PUT /api/admin/partner-companies/{company}: what the company becomes, and the decision its form was read at.
export type PartnerCompanyForm = PartnerCompanyDeclaration & { address: string; revision: string };

// The page of an API of the portal (FR-607), GET /api/partner/apis/{name}: what the contract says of it and its operations,
// each by the name the page gives it, its key and its group; nothing of a team.
export type PartnerOperationEntry = { operation: string; key: string; group: string | null };
// The licence its contract gives it (EP-006-S10), an untrusted text, its address https alone; absent when it gives none, and from an older Foundry.
export type PartnerLicense = { name: string; url: string | null };
export type PartnerApiPage = PartnerApi & { description: string | null; operations: PartnerOperationEntry[]; license?: PartnerLicense | null };

// The « Changements » page of an API of the portal (FR-609, FR-607), GET /api/partner/apis/{name}/changes: version by version, the
// most recent first, the breaking changes whose migration guide is published, and the date until which the version in force
// stays served, null while none is announced; proposed until its pull request is merged; an explanation or a call is null where the guide holds none a partner may read.
// Nothing of a team, a consumer, a repository nor the traffic.
export type PartnerGuide = { reviewedOn: string; explanation: string | null; before: string | null; after: string | null };
export type PartnerChange = { operation: string; change: ApiChange; guide: PartnerGuide };
export type PartnerVersionChanges = { currentVersion: string; proposedVersion: string; proposed: boolean; servedUntil: string | null; changes: PartnerChange[] };
export type PartnerChanges = { api: string; versions: PartnerVersionChanges[] };

// The page of an operation of the portal (FR-607, FR-104), GET /api/partner/apis/{name}/operations/{operation}: the API, the
// operation, the fields of its request with their type and rules, and its verified examples, each with the day the owner
// team last reviewed it (null for an older review), never who; no traffic, no divergence, no audit, no provenance.
export type PartnerExample = { example: string; kind: 'nominal' | 'error'; status: string | null; technique: string; reviewedAt: string | null };
export type PartnerOperation = {
  api: string;
  version: string;
  verifiedAt: string;
  operation: string;
  key: string;
  group: string | null;
  description: string | null;
  fields: OperationField[];
  // The accesses that open it, null before the pass that reads them or when one would name what is masked, and whether it also opens without any.
  security?: string[] | null;
  securityOptional?: boolean;
  // What each response carries, without what the owner team masks; null before the pass that reads it.
  answers?: OperationAnswer[] | null;
  examples: PartnerExample[];
};

// The team spaces whose roles and rights the person may read (A2.2), by identifier, and the name of those that have one.
// « manageable »: whether the person creates and renames them; the decisions, the most recent first, are for them alone.
export type TeamSpaces = { spaces: string[]; manageable: boolean; names: SpaceName[]; decisions: SpaceDecision[] };
// The name a team space is shown under: it changes, its identifier does not.
export type SpaceName = { space: string; name: string };
// Who created or renamed which team space and when; « from » is null for a first name.
export type SpaceDecision = { person: string; at: string; space: string; created: boolean; from: string | null; to: string };
// The repositories of a team space (A2.8): « configured » for those the settings of the instance attach, which it alone detaches,
// the only ones that may name every repository of an owner (acme/*). The decisions, the most recent first.
export type SpaceRepositories = { space: string; repositories: SpaceRepository[]; decisions: RepositoryDecision[] };
export type SpaceRepository = { forge: string; repository: string; configured: boolean };
export type RepositoryDecision = { person: string; at: string; forge: string; repository: string; attached: boolean };
// The APIs an administrator may assign to a team space (A4.1), those without owner first, and the decisions, the most recent first.
export type ApiAssignments = { apis: AssignableApi[]; decisions: ApiAssignmentDecision[] };
// Its version is null once the catalogue holds it no more, though it is still assigned; « teams » is empty for one without owner
// (« ownerless ») or whose owner Foundry cannot tell; « assignedTo » is null when its repositories tell its owner;
// « lostOnceWithdrawn » when none of them would, its assignment withdrawn, so that its partners lose it; never for a private one.
export type AssignableApi = {
  api: string; version: string | null; teams: string[]; ownerless: boolean; assignedTo: string | null; lostOnceWithdrawn: boolean;
  partners: { company: string; name: string }[];
};
export type ApiAssignmentDecision = { person: string; at: string; api: string; space: string; assigned: boolean };
// Where the last claim of a team space on an API stands (A4.9): it waits, an administrator answered it, or the API received an owner otherwise.
export type ApiClaimOutcome = 'waiting' | 'refused' | 'validated' | 'closedAsYours' | 'closedElsewhere';
// « person » and « at »: who answered it and when; who claimed, for one that waits or closed by itself.
export type LastApiClaim = { id: string; outcome: ApiClaimOutcome; person: string; at: string };
// Whether the person may claim the API, or take back the claim that waits; « claim » is null when there is none to tell.
export type ApiClaimStanding = { claimable: boolean; withdrawable: boolean; claim: LastApiClaim | null };
// The claims that wait for an administrator of the instance (A4.5), the oldest first, each with the partners its API is open to.
export type WaitingApiClaim = { id: string; api: string; space: string; person: string; at: string; partners: { company: string; name: string }[] };
export type ApiClaims = { claims: WaitingApiClaim[] };
// The claims of the other teams on APIs without owner (A4.6), the oldest first, for a person who may change a space: what each asks, and
// what keeps the person from validating it, null when nothing does. Neither who asked nor the partners is told.
export type ClaimObstacle = 'MemberOfClaimingTeam' | 'ClaimMadeByThemselves' | 'SeveralTeamsClaim' | 'ClaimKeptForAdministrator';
export type OtherTeamClaim = { id: string; api: string; space: string; at: string; obstacle: ClaimObstacle | null };
export type OtherTeamClaims = { claims: OtherTeamClaim[] };
// Whether a person of another team may validate a claim (A4.7), and who decided it, the most recent first.
export type OtherTeamValidation = { active: boolean; decisions: { person: string; at: string; active: boolean }[] };
// The APIs an administrator of the instance may delete from the catalogue (A2.9), those deleted, the most recent first, and the journal, the
// most recent first. « version » is the one Microcks holds now, null once it holds the API no more; « partners » read the API, or will read
// it again once it is restored.
export type ApiDeletions = { apis: DeletableApi[]; deleted: DeletedApi[]; decisions: ApiDeletionDecision[] };
export type ApiReader = { company: string; name: string };
export type DeletableApi = { api: string; version: string; partners: ApiReader[] };
export type DeletedApi = { api: string; version: string | null; teams: string[]; person: string; at: string; partners: ApiReader[] };
export type ApiDeletionDecision = { person: string; at: string; api: string; deleted: boolean };
// The team spaces archived (A2.2), by identifier, each with the name it was given, and the journal of the archivings and the
// restorations, the most recent first.
export type SpaceArchives = { spaces: ArchivedSpace[]; decisions: SpaceArchiveDecision[] };
// The same once a space is restored, with the repositories it now shares with others (A2.8), null when Foundry cannot tell.
export type SpaceRestored = SpaceArchives & { shared: SharedRepository[] | null };
export type SharedRepository = { forge: string; repository: string; spaces: string[] };
export type ArchivedSpace = { space: string; name: string | null; person: string; at: string };
export type SpaceArchiveDecision = { person: string; at: string; space: string; archived: boolean };
// The claims on an API that closed when their team space was archived (A2.2), for whoever had a role in it: none once it is restored.
export type ClosedApiClaims = { claims: ClosedApiClaim[] };
export type ClosedApiClaim = { space: string; person: string; at: string };
// The organisations of Azure DevOps whose pipelines Foundry trusts (EP-007), by name, each with its identifier and the address of its
// issuer, and the decisions about them, the most recent first.
export type TrustedForges = { forges: TrustedForge[]; decisions: ForgeTrustDecision[] };
export type TrustedForge = { forge: string; name: string; organisation: string; issuer: string; person: string; at: string };
export type ForgeTrustDecision = { person: string; at: string; name: string; organisation: string; declared: boolean };
// The pipelines trusted with the contract of an API, or of every API (EP-007), by API then by repository, and the decisions about them, the
// most recent first. « readable » is false, and the rest empty, for who may not read them; « manageable » tells who authorises and revokes.
// Foundry did not always keep who gave an SDK repository; « suspended » reads nothing, its team having lost the API or the repository.
export type TrustedPipelines = { readable: boolean; manageable: boolean; pipelines: TrustedPipeline[]; decisions: PipelineDecision[] };
export type TrustedPipeline = { api: string; forge: string; repository: string; person: string | null; at: string | null; sdk: boolean; suspended: boolean };
export type PipelineDecision = { person: string; at: string; api: string; repository: string; authorised: boolean };
// What a group or a person may do in a team space: see it, work in it, manage it.
export type SpaceRole = 'reader' | 'contributor' | 'administrator';
// A group, by its name at the identity provider, or a person, by their e-mail address.
export type RoleHolder = { kind: 'group' | 'person'; name: string };
export type HeldRole = RoleHolder & { role: SpaceRole };
// Who decided what about whom and when; null for no role.
export type RoleDecision = RoleHolder & { person: string; at: string; from: SpaceRole | null; to: SpaceRole | null };
// The roles in force in a team space, the team's own group first, and the decisions, the most recent first.
// « manageable »: whether the person may change them, and the rights on the APIs of the space (« Members: Manage »).
export type SpaceRoles = { space: string; manageable: boolean; roles: HeldRole[]; decisions: RoleDecision[] };
// What a person may do with one API, from the least to the most.
export type ApiRight = 'read' | 'modify' | 'manage';
export type GivenApiRight = RoleHolder & { api: string; right: ApiRight; person: string; at: string };
export type ApiRightDecision = RoleHolder & { person: string; at: string; api: string; from: ApiRight | null; to: ApiRight | null };
// The APIs of a team space, the rights given on one of them alone, and the decisions, the most recent first.
export type ApiRights = { space: string; apis: string[]; given: GivenApiRight[]; decisions: ApiRightDecision[] };
// Who has a right on an API and why: given is null when the right comes from the role, role is null for someone only given the API.
export type ExplainedApiRight = RoleHolder & { role: SpaceRole | null; right: ApiRight; given: { person: string; at: string } | null };
export type ExplainedApiRights = { space: string; api: string; rights: ExplainedApiRight[] };
// The team spaces where the person has a role, by name: they change a changeable one and only read the others, and manage an administered one.
// « changeableApis »: the APIs that a reader of the space was given and may change all the same (A2.2).
export type MyTeamSpace = { name: string; displayName?: string | null; changeable: boolean; administered?: boolean; changeableApis: string[] };
export type MyTeamSpaces = { spaces: MyTeamSpace[] };
// Where the last request of a person for a team space stands (A2.10).
export type JoinStanding = 'waiting' | 'refused' | 'closed';
// A team space the person may ask to join: its name alone, and their last request for it.
export type JoinableSpace = { space: string; displayName: string | null; request: { id: string; standing: JoinStanding } | null };
// « address »: the verified address a request carries; null, with no space, when the identity provider did not verify it.
export type JoinableSpaces = { address: string | null; spaces: JoinableSpace[] };
// A request that waits for an answer of the person (A2.11): who asks, for which space, and whether nobody administers that space.
export type JoinRequest = {
  id: string; space: string; displayName: string | null; person: string; address: string; at: string; proposedRole: SpaceRole; withoutAdministrator: boolean;
};
// « answerable »: whether the person administers a team space, or the instance; the oldest request first.
export type JoinRequests = { answerable: boolean; requests: JoinRequest[] };
// An agent that waits for the person to connect it (A6.5), by the client its token was issued to.
export type WaitingAgent = { client: string; askedAt: string };
// A team space the person may connect an agent for, and what they may give it there: to propose, its roles, or one of these APIs to manage.
export type AgentSpace = { id: string; mayPropose: boolean; managesRoles: boolean; managedApis: string[] };
export type WaitingAgents = { agents: WaitingAgent[]; spaces: AgentSpace[]; hasConnected: boolean };
// What an agent is given to administer, for how many days (A6.8): one API, or the roles of its space.
export type AdministrationGiven = { charge: 'api'; api: string; days: number } | { charge: 'roles'; days: number };
// What the person ticks for an agent: one space, to read, or also to propose, and what it administers when they give it something.
export type ConnectedAgent = { client: string; space: string; mayPropose: boolean; administration?: AdministrationGiven };
// What a personal token allows, each including the one before (A6.1).
export type TokenPermission = 'reading' | 'generation' | 'proposal' | 'administration';
// A personal token as the person reads it again, never the token itself; « expiresOn », the last day it serves, in UTC; its last
// use, up to an hour late, null when none was kept; who revoked it and when, null while nobody did (A6.4).
export type PersonalToken = {
  id: string;
  name: string;
  space: string;
  permission: TokenPermission;
  expiresOn: string;
  expired: boolean;
  // Refused until its person signs in to Foundry again (A6.2).
  asleep: boolean;
  lastUsedAt: string | null;
  // What was kept of its last use cannot be read.
  lastUseUnknown: boolean;
  revoked: { person: string; at: string } | null;
};
// The provider that gave the identity of the administrator who asks, and what it sent of them, null for what it did not (A1.7).
export type IdentityProvider = {
  provider: { kind: 'oidc' | 'github'; address: string | null; organisations: string[] };
  person: { id: string | null; name: string | null; email: string | null; groups: string[] };
};
// An agent connected (A6.10): its person, by the name they had when they last gave it its rights, the one team space it is for, whether it also proposes, what
// it administers until which day, « api » null for the roles of its space, and its last activity, at most an hour late.
export type AgentInService = {
  id: string; client: string; person: string;
  rights: { space: string; mayPropose: boolean; givenAt: string; administration: { api: string | null; lastDay: string } | null };
  lastUsedAt: string | null; lastUseUnknown: boolean;
};
export type AgentsInService = { agents: AgentInService[] };
// A call of an agent to Foundry (A6.11): when, the operation, what it is about, the right used, none when it had none, and what became of it.
export type AgentCall = { at: string; operation: string; target: string | null; right: 'reading' | 'generation' | 'administration' | null; outcome: 'done' | 'refused' | 'failed' };
// A page of what an agent did, the last call first, and where it stands.
export type AgentHistory = { calls: AgentCall[]; page: { number: number; size: number; total: number } };
// The tokens of a team space or of the instance and whose each is, the most recent first, for who administers them (A6.4).
export type IssuedTokens = { tokens: { person: string; token: PersonalToken }[] };
// What the instance allows its personal tokens (A6.2): whether they are open, the days a new one lasts at most, and the permissions
// allowed, from the least to the most.
export type TokenPolicy = { open: boolean; longestDays: number; permissions: TokenPermission[] };
// What an administrator changes of it: what is absent stays as it is.
export type TokenPolicyChange = { open?: boolean; longestDays?: number; strongestPermission?: TokenPermission };
// The policy as it now is, and the decisions that led there, the most recent first, each with the policy it left.
export type TokenPolicyJournal = { policy: TokenPolicy; decisions: { person: string; at: string; policy: TokenPolicy }[] };
// The tokens of the person, the most recent first, when their groups were last read, null before their first token, and what the
// instance allows them.
export type PersonalTokens = { tokens: PersonalToken[]; groupsReadAt: string | null; policy: TokenPolicy };
export type PersonalTokenRequest = { name: string; space: string; permission: TokenPermission; days: number };
// The one answer that holds the token itself.
export type CreatedPersonalToken = PersonalTokens & { token: string };
