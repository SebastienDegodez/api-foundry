// What the web UI asks of Foundry's HTTP resources. The adapters/ folder implements it; use cases and view models
// know nothing else of the network.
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
};
// GET /api/team-space/setup/contracts (E5.6): the contract files of a repository, on its forge, that match a pattern; and
// what Foundry found on the branch main, truncated when the forge did not list every file.
export type RepositoryContractsQuery = { forge: string; repository: string; files: string };
export type RepositoryContracts = { count: number; paths: string[]; truncated: boolean };
// PUT /api/team-space/setup (E5.6): the choices of the first launch; Microcks only when it was connected.
export type SetupChoices = {
  forge: string; repository: string; contractFiles: string; delivery: string;
  microcks: { url: string; serviceAccount: string } | null;
};

// GET /api/microcks/apis (E1.1): an API Microcks imported, its owner teams, whether it is common, the caller's team's
// own, whether that team may change it (API ownership rule), and its Microcks labels.
export type ImportedApi = {
  name: string;
  version: string;
  owners: string[];
  common: boolean;
  mine: boolean;
  changeable: boolean;
  labels: string[];
};

// POST /api/contracts, GET /api/microcks/apis/{name}/{version}: a contract read, with its operation keys.
export type ContractOverview = { apiName: string; apiVersion: string; operations: string[] };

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
  // The exchanges a Collector exported without service.name: no rule binds them until it names one.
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
// audited contract with its counts, the contract sources that did not answer and the contracts it could not audit. The
// role of a source among those of its API (E2.4) is primary, secondary, no-microcks-copy, or empty for a file.
export type AuditSummary = {
  key: string;
  apiName: string;
  apiVersion: string;
  source: string;
  artifact: string;
  ruleset: string;
  errors: number;
  warnings: number;
  auditedAt: string;
  common: boolean;
  role: string;
};
export type AuditOverview = {
  ruleset: string;
  disabledRules: string[];
  contracts: AuditSummary[];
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
};

// The settings a person changed, each left out when unchanged (POST /api/team-folder/settings/preview and /pull-request).
export type SettingsChange = { language?: string; retentionDays?: string };

// GET /api/microcks/connection (NFR-003): the Microcks of the instance, its read-only service account and whether it
// answers (null: Foundry cannot ask).
export type MicrocksConnection = { configured: boolean; url: string | null; serviceAccount: string; reachable: boolean | null };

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


export interface FoundryApi {
  url(path: string): string;
  messages(): Promise<Messages>;
  // The journal of the team space, or of one proposal.
  decisions(proposalId?: string): Promise<Decisions>;
  contractChanges(): Promise<{ changes: ContractChange[] }>;
  microcksApis(): Promise<ImportedApi[]>;
  openProposals(): Promise<OpenProposals>;
  trafficCoverage(): Promise<TrafficCoverage>;
  proposalCoverage(proposalId: string): Promise<ProposalCoverage>;
  teamSpace(): Promise<TeamSettings>;
  teamSetup(): Promise<TeamSetup>;
  // Counts the contract files the first launch would read; changes nothing.
  repositoryContracts(query: RepositoryContractsQuery): Promise<RepositoryContracts>;
  // Records the choices of the first launch under the caller's name; answers the setup as it now reads.
  setUpTeamSpace(choices: SetupChoices): Promise<TeamSetup>;
  inspectContractFile(file: File): Promise<ContractOverview>;
  inspectImportedContract(name: string, version: string): Promise<ContractOverview>;
  checkScenarioFile(contract: ContractSource, feature: FeatureUpload): Promise<ScenarioFileSummary>;
  // The examples of a contract; regenerateAi asks the AI again about every gap (E1.7, 2nd sentence).
  generate(contract: ContractSource, techniques: string[], regenerateAi: boolean): Promise<Proposal>;
  generateFromScenarios(contract: ContractSource, features: FeatureUpload[]): Promise<ScenarioProposal>;
  proposal(proposalId: string): Promise<ReviewedProposal>;
  automaticMerge(proposalId: string): Promise<AutomaticMerge>;
  acceptItem(proposalId: string, item: ItemKey): Promise<ReviewedProposal>;
  rejectItem(proposalId: string, item: ItemKey, reason: string): Promise<ReviewedProposal>;
  correctItem(proposalId: string, item: ItemKey, path: string, value: string): Promise<ReviewedProposal>;
  // What the contract says of the value typed in the editor of an example; changes nothing.
  validateValue(proposalId: string, item: ItemKey, path: string, value: string): Promise<Conformance>;
  cancelAcceptance(proposalId: string, item: ItemKey): Promise<Cancellation>;
  approve(proposalId: string): Promise<ReviewedProposal>;
  // Where the examples archive of an approved proposal is downloaded.
  archiveUrl(proposalId: string): string;
  trafficBindings(): Promise<TrafficBindings>;
  contractSources(): Promise<ContractSources>;
  trafficListener(): Promise<TrafficListener>;
  trafficCandidates(): Promise<TrafficCandidates>;
  // Opens the candidate examples of an API as a proposal to review.
  openTrafficCandidates(apiName: string, apiVersion: string): Promise<ReviewedProposal>;
  // Posts a HAR file as it is, its bytes unread by the page (E2.17).
  importHar(file: Blob): Promise<HarReport>;
  pathPatterns(): Promise<PathPatterns>;
  // A person confirms or corrects a pattern as listed; both answer the patterns as they now read.
  confirmPathPattern(pattern: string): Promise<PathPatterns>;
  correctPathPattern(pattern: string, corrected: string): Promise<PathPatterns>;
  previewTrafficContract(flow: string): Promise<TrafficContractPreview>;
  // Where the consolidated file is downloaded, as previewed (its digest).
  trafficContractFile(flow: string, digest: string): string;
  deliveryPreview(proposalId: string): Promise<DeliveryPreview>;
  pullRequestDescription(proposalId: string): Promise<PullRequestDescription>;
  // Rewrites the title and body of the pull request; answers the description as it now reads.
  editPullRequestDescription(proposalId: string, text: PullRequestText): Promise<PullRequestDescription>;
  // Approves the proposal when nobody did, then opens the pull request with the reviewed text.
  openPullRequest(proposalId: string, target: PullRequestTarget): Promise<OpenedPullRequest>;
  teamFolder(): Promise<TeamFolder>;
  algorithms(): Promise<Algorithms>;
  auditRules(): Promise<AuditRules>;
  // The audits of the team space: read, or run again on every contract Foundry finds (E1.9).
  auditOverview(): Promise<AuditOverview>;
  runAudit(): Promise<AuditOverview>;
  contractAudit(key: string): Promise<ContractAudit>;
  // Where the SARIF report of an audited contract is downloaded.
  sarifUrl(key: string): string;
  // The corrected contract as a pull request to preview, then that pull request opened onto the primary source of the
  // contract, holding the patch the preview showed (its digest).
  contractCorrection(key: string): Promise<CorrectionPreview>;
  openContractCorrection(key: string, digest: string): Promise<OpenedPullRequest>;
  aiEngines(): Promise<AiEngines>;
  // Only an administrator reads them.
  aiProviders(): Promise<AiProviders>;
  aiUsage(): Promise<AiUsage>;
  teamMemory(): Promise<TeamMemory>;
  // Discards a learned value for good; answers the memory as it now reads.
  discardLearnedValue(field: string, value: string): Promise<TeamMemory>;
  dictionaryProposals(): Promise<DictionaryProposals>;
  discardObservedValue(field: string, value: string): Promise<DictionaryProposals>;
  teamSkills(): Promise<TeamSkills>;
  spaceSettings(): Promise<SpaceSettings>;
  // Asked on its own: an unreachable Microcks is a state, never a refusal.
  microcksConnection(): Promise<MicrocksConnection>;
  divergenceFollowUps(): Promise<DivergenceFollowUps>;
  // The field-level divergences of the contracts (E2.9, E2.11).
  fieldDivergences(): Promise<FieldDivergenceList>;
  // The person's choice about one divergence, journaled under her name: « contract-outdated », « implementation-suspect » or
  // « rule-ignored ». Answers the follow-up as it now reads.
  decideDivergence(divergence: DivergenceReference, choice: string): Promise<FollowUp>;
  // The Microcks test of an operation, proposed; nothing runs.
  divergenceTestProposal(apiName: string, apiVersion: string, operation: string): Promise<MicrocksTestProposal>;
  // The minimal update of a contract to its traffic as the pull request it would open, then that pull request opened holding
  // the patch the preview showed (its digest).
  divergenceContractUpdate(apiName: string, apiVersion: string): Promise<CorrectionPreview>;
  openDivergenceContractUpdate(preview: Pick<CorrectionPreview, 'apiName' | 'apiVersion' | 'digest'>): Promise<OpenedPullRequest>;
  // The pull request on .foundry/config.yaml the changed settings would open; nothing is written.
  previewSpaceSettings(change: SettingsChange): Promise<TeamFolderChange>;
  openSpaceSettings(change: SettingsChange, target: PullRequestTarget): Promise<OpenedPullRequest>;
  // The pull request a change of the team folder would open; nothing is written.
  previewTeamFolderChange(edit: TeamFolderEdit): Promise<TeamFolderChange>;
  // Opens that pull request onto the repository and base branch given.
  openTeamFolderChange(edit: TeamFolderEdit, target: PullRequestTarget): Promise<OpenedPullRequest>;
  // The workflows Foundry builds from the contract and the feature files, from the traffic, or from an existing Arazzo
  // document (E3.1 to E3.8); nothing is written. The last creates the proposal of the new examples when there are some.
  previewScenarioWorkflows(sources: GherkinWorkflowSources): Promise<ScenarioWorkflowsPreview>;
  previewTrafficWorkflows(sources: TrafficWorkflowSources): Promise<TrafficWorkflowsPreview>;
  completeArazzo(contract: File, arazzo: File): Promise<ArazzoCompletion>;
  // The file of a workflow, or the contract with its links, as previewed (its digest): Foundry builds it again and refuses
  // one that changed.
  scenarioWorkflowFile(sources: GherkinWorkflowSources, workflowId: string, digest: string): Promise<BuiltFile>;
  contractLinksFile(sources: GherkinWorkflowSources, digest: string): Promise<BuiltFile>;
  trafficWorkflowFile(sources: TrafficWorkflowSources, workflowId: string, digest: string): Promise<BuiltFile>;
}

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
