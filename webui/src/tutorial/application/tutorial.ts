// The tutorial: the zones of each screen worth explaining, down to its controls. Two ways read them: the tour of the page
// (its zones one by one, or in the order the person picks them) and the main journeys (the zones a task crosses, screen
// after screen). Each zone is explained as one would onboard a newcomer to the team.

// An interactive step waits for the person: a click on a button, a change of a field.
export type Act = 'click' | 'change';

// The onboarding text of a zone: its name, then what a newcomer to the team needs to hear about it.
export type Explanation = { title: string; text: string };

export type TutorialStep = Explanation & {
  screen: string;
  key: string;
  // The element the step points at, by id; null for a step about the whole screen.
  target: string | null;
  action: Act | null;
  // The control the tutorial clicks when the element is not in the page: the tab of the page of an API that holds it.
  reveal: string | null;
  // The Review and its Preview open on a proposal, which Generate creates.
  needsProposal: boolean;
};

export type Tour = { id: string; kind: 'page' | 'journey'; title: string; summary: string; steps: TutorialStep[] };

type Zone = { key: string; target: string | null; action?: Act; reveal?: string };

// The step about the whole screen: it points at no zone, and blurs nothing.
const ABOUT: Zone = { key: 'about', target: null };

// A zone of a tab of the page of an API: the tutorial opens the tab when another one is shown.
const inTab = (tab: string, key: string, target: string): Zone => ({ key, target, reveal: `api-tab-${tab}` });
// A zone of the tab « Traffic coverage » of « Quality ».
const inCoverage = (key: string, target: string): Zone => ({ key, target, reveal: 'quality-tab-coverage' });
// The step that asks the person to open a tab of the page of an API.
const tab = (key: string, name: string): Zone => ({ key, target: `api-tab-${name}`, action: 'click' });

// The zones of each screen, in the order of its mock-up (PRD §19).
const ZONES: Record<string, Zone[]> = {
  admin: [ABOUT, { key: 'spaces', target: 'team-spaces-title' }, { key: 'identity', target: 'identity-provider-title' }, { key: 'claims', target: 'api-claims-title' }, { key: 'apis', target: 'api-assignments-title' }, { key: 'deletions', target: 'api-deletions-title' },
    { key: 'forges', target: 'trusted-forges-title' }, { key: 'pipelines', target: 'instance-pipelines-title' },
    { key: 'tokens', target: 'instance-tokens-title' }, { key: 'agents', target: 'instance-agents-title' }],
  overview: [ABOUT, { key: 'proposedContracts', target: 'proposed-contracts-title' },
    { key: 'coverage', target: 'coverage-title' }, { key: 'operationsCoverage', target: 'operations-coverage-title' },
    { key: 'contractTraffic', target: 'contract-traffic-title' }, { key: 'deliveries', target: 'deliveries-title' },
    { key: 'log', target: 'log-title' }],
  catalogue: [ABOUT, { key: 'search', target: 'search' }, { key: 'toValidate', target: 'claims-to-validate-title' },
    { key: 'filters', target: 'catalogue-filters' }, { key: 'refine', target: 'catalogue-refine' }, { key: 'apis', target: 'catalogue-apis' }],
  changes: [ABOUT, { key: 'list', target: 'recent-changes-title' }],
  quality: [ABOUT, { key: 'reliability', target: 'quality-reliability' }, { key: 'apis', target: 'quality-apis' }],
  agents: [ABOUT, { key: 'server', target: 'agents-server' }, { key: 'connect', target: 'agents-connect' },
    { key: 'access', target: 'agents-access' }, { key: 'also', target: 'agents-also' }, { key: 'tools', target: 'agents-tools' },
    { key: 'cli', target: 'agents-cli' }],
  cli: [ABOUT, { key: 'choices', target: 'cli-choices' }, { key: 'terminal', target: 'cli-terminal' }, { key: 'brings', target: 'cli-brings' },
    { key: 'output', target: 'cli-output' }, { key: 'exit', target: 'cli-exit' }, { key: 'origin', target: 'cli-origin' }, { key: 'token', target: 'cli-token' }],
  // The page of an API, opened from the catalogue: its header, then its tabs in their order, each zone in its tab.
  api: [ABOUT, { key: 'header', target: 'api-header' }, { key: 'visibility', target: 'api-visibility' }, { key: 'claim', target: 'api-claim-title' },
    { key: 'tabs', target: 'api-tabs' }, { key: 'menu', target: 'api-operations-menu', action: 'click', reveal: 'api-tab-operations' },
    inTab('operations', 'fields', 'fields-title'), inTab('operations', 'consumers', 'consumers-title'),
    inTab('operations', 'examples', 'examples-title'), inTab('operations', 'card', 'api-card-title'),
    inTab('operations', 'mock', 'api-mock-title'), inTab('operations', 'recette', 'api-recette-title'),
    inTab('operations', 'agent', 'api-agent-title'),
    tab('examplesTab', 'examples'), inTab('examples', 'allExamples', 'examples-of-0'),
    tab('sdkTab', 'sdk'), inTab('sdk', 'sdk', 'sdk-title'), inTab('sdk', 'sdkOrigin', 'sdk-origin-title'),
    inTab('sdk', 'sdkChecked', 'sdk-checked-title'), inTab('sdk', 'pipelines', 'api-pipelines-title'),
    tab('changesTab', 'changes'), inTab('changes', 'subscription', 'subscription-title'),
    inTab('changes', 'comparison', 'changes-comparison-0'), inTab('changes', 'impact', 'changes-impact-0'),
    inTab('changes', 'migrate', 'changes-migration-0'),
    inTab('changes', 'calendar', 'api-calendar-title'), inTab('changes', 'migrations', 'api-calendar-migrations'),
    inTab('changes', 'guides', 'migration-guides-title'),
    tab('qualityTab', 'quality'), inTab('quality', 'score', 'quality-score'),
    inTab('quality', 'contribution', 'quality-contribution'), inTab('quality', 'audit', 'quality-audit'), inTab('quality', 'divergences', 'quality-divergences'),
    tab('partnersTab', 'partners'), inTab('partners', 'partners', 'api-partners-title'),
    inTab('partners', 'mocks', 'api-partner-mocks-title'), inTab('partners', 'masks', 'partner-masks-title'), inTab('partners', 'journal', 'api-partners-journal')],
  generate: [ABOUT, { key: 'contract', target: 'step-contract' }, { key: 'filter', target: 'microcks-filter', action: 'change' },
    { key: 'api', target: 'microcks-api', action: 'change' }, { key: 'needs', target: 'generation-needs-title' },
    { key: 'protocols', target: 'protocols-title' }, { key: 'techniques', target: 'techniques', action: 'change' },
    { key: 'scenarios', target: 'step-scenarios' }, { key: 'output', target: 'step-output' },
    { key: 'run', target: 'generate', action: 'click' }, { key: 'regenerate', target: 'regenerate-ai' },
    { key: 'trafficContract', target: 'traffic-contract-title' }, { key: 'flow', target: 'traffic-flow', action: 'change' },
    { key: 'trafficPreview', target: 'traffic-preview', action: 'click' }],
  review: [ABOUT, { key: 'items', target: 'items' }, { key: 'why', target: 'why-heading' },
    { key: 'confidence', target: 'confidence-heading' }, { key: 'examplePreview', target: 'example-preview-heading' },
    { key: 'notices', target: 'notices-heading' }, { key: 'uncovered', target: 'uncovered-heading' },
    { key: 'pending', target: 'pending' }, { key: 'approve', target: 'approve' },
    { key: 'previewOpen', target: 'preview-open', action: 'click' }, { key: 'pullRequest', target: 'pull-request-open' }],
  preview: [{ key: 'files', target: 'preview-files-heading' }, { key: 'diff', target: 'preview-diff-heading' },
    { key: 'checks', target: 'preview-checks-heading' }, { key: 'title', target: 'preview-title' },
    { key: 'body', target: 'preview-body' }, { key: 'target', target: 'pull-request-target' },
    { key: 'open', target: 'preview-pull-request' }],
  workflows: [ABOUT, { key: 'documents', target: 'workflow-documents-title' },
    { key: 'detail', target: 'workflow-detail-title' }, { key: 'variants', target: 'workflow-variants-title' },
    { key: 'correlation', target: 'workflow-correlation-title' }, { key: 'links', target: 'contract-links-title' },
    { key: 'arazzo', target: 'review-arazzo-examples', action: 'click' }],
  // « Quality »: its findings, what each kind of them opens, then the tab of the traffic.
  audit: [ABOUT, { key: 'types', target: 'finding-types' }, { key: 'contracts', target: 'audited-contracts', action: 'click' },
    { key: 'findings', target: 'findings-title' }, { key: 'fix', target: 'audit-fix' },
    { key: 'correction', target: 'correction-heading' }, { key: 'differences', target: 'differences-heading' },
    { key: 'compatibility', target: 'compatibility-heading' },
    { key: 'declared', target: 'declared-contract-title' }, { key: 'observed', target: 'observed-traffic-title' },
    { key: 'whoIsRight', target: 'who-is-right-title' }, { key: 'coverageTab', target: 'quality-tab-coverage', action: 'click' },
    inCoverage('coverage', 'contract-coverage-title'), inCoverage('counts', 'traffic-counts-title'),
    inCoverage('secondary', 'secondary-sources-title'), inCoverage('unmatched', 'unmatched-traffic-title')],
  sources: [ABOUT, { key: 'listener', target: 'traffic-listener-title' },
    { key: 'reception', target: 'reception-status' }, { key: 'collector', target: 'collector-title' },
    { key: 'har', target: 'har-import' }, { key: 'patterns', target: 'path-patterns-title' },
    { key: 'candidates', target: 'traffic-candidates' }, { key: 'contracts', target: 'source-contracts-title' },
    { key: 'repositories', target: 'repositories-title' }],
  context: [ABOUT, { key: 'dictionaries', target: 'dictionaries-heading' },
    { key: 'algorithms', target: 'algorithms-heading' }, { key: 'rules', target: 'rules-heading' },
    { key: 'memory', target: 'memory-heading' }, { key: 'skills', target: 'skills-heading' },
    { key: 'ai', target: 'ai-heading' }, { key: 'threshold', target: 'threshold-heading' },
    { key: 'change', target: 'change-heading' }],
  'my-agents': [ABOUT, { key: 'list', target: 'my-agents-list-title' }],
  tokens: [ABOUT, { key: 'create', target: 'tokens-create-title' }, { key: 'list', target: 'tokens-list-title' }],
  join: [ABOUT, { key: 'spaces', target: 'join-spaces-title' }],
  rights: [ABOUT, { key: 'requests', target: 'join-requests-title' }, { key: 'tokens', target: 'space-tokens-title' }],
  settings: [ABOUT, { key: 'microcks', target: 'microcks-title' }, { key: 'outputs', target: 'outputs-title' },
    { key: 'retention', target: 'retention-title' }, { key: 'language', target: 'space-language-title' },
    { key: 'divergences', target: 'divergence-handling-title' }, { key: 'change', target: 'settings-change-heading' }]
};

// The main journeys: what a person comes to do, across the screens it takes, down to the controls. A step names a zone
// « screen.key ».
const JOURNEYS: Record<string, string[]> = {
  discover: ['overview.about', 'catalogue.about', 'generate.about', 'review.about', 'workflows.about', 'audit.about',
    'audit.coverageTab', 'sources.about', 'context.about', 'settings.about'],
  portal: ['catalogue.about', 'catalogue.search', 'catalogue.filters', 'catalogue.apis', 'api.about', 'api.header', 'api.tabs',
    'api.menu', 'api.fields', 'api.mock', 'api.agent', 'api.changesTab', 'api.comparison', 'api.impact', 'api.calendar',
    'api.migrations', 'api.guides', 'agents.about', 'agents.connect', 'agents.tools', 'cli.about', 'cli.terminal', 'cli.token'],
  deliver: ['generate.contract', 'generate.api', 'generate.needs', 'generate.techniques', 'generate.scenarios', 'generate.output',
    'generate.run', 'review.items', 'review.why', 'review.confidence', 'review.notices', 'review.pending', 'review.previewOpen',
    'preview.files', 'preview.diff', 'preview.checks', 'preview.title', 'preview.target', 'preview.open'],
  traffic: ['sources.listener', 'sources.collector', 'sources.har', 'sources.reception', 'sources.patterns', 'sources.contracts',
    'audit.unmatched', 'audit.coverage', 'audit.types', 'audit.findings', 'audit.declared', 'audit.observed', 'audit.whoIsRight'],
  fromTraffic: ['sources.patterns', 'generate.trafficContract', 'generate.flow', 'generate.trafficPreview', 'overview.proposedContracts'],
  audit: ['audit.contracts', 'audit.findings', 'audit.fix', 'audit.differences', 'audit.compatibility', 'audit.correction'],
  workflows: ['workflows.documents', 'workflows.correlation', 'workflows.detail', 'workflows.variants', 'workflows.links', 'workflows.arazzo'],
  setup: ['settings.microcks', 'settings.outputs', 'context.dictionaries', 'context.algorithms', 'context.memory', 'context.skills',
    'context.ai', 'context.threshold', 'context.change', 'settings.retention', 'settings.divergences']
};

const NEEDS_PROPOSAL = ['review', 'preview'];
// The pages of the portal are pages of standalone Foundry only.
const STANDALONE_ONLY = new Set(['catalogue', 'changes', 'quality', 'agents', 'cli', 'api', 'my-agents', 'tokens']);
// A page shown inside another screen: the page of an API opens from the catalogue.
const HOLDERS: Record<string, string> = { api: 'catalogue' };
// Where the person opens such a page on the screen that holds it: the cards of the APIs of the catalogue.
const ENTRIES: Record<string, string> = { api: 'catalogue-apis' };

// The screen of the page that shows a step's screen: the catalogue for the page of an API, else the screen itself.
export function holderOf(screen: string): string {
  return HOLDERS[screen] ?? screen;
}

// The element of the holding screen that opens a page shown inside it, null for a screen of its own.
export function entryOf(screen: string): string | null {
  return ENTRIES[screen] ?? null;
}

// The labels of a zone: ui.tutorial.step.<screen>.<zone>.title and .text.
function explanationOf(screen: string, key: string): Explanation {
  const base = `ui.tutorial.step.${screen}.${key}`;
  return { title: `${base}.title`, text: `${base}.text` };
}

function stepOf(screen: string, zone: Zone): TutorialStep {
  return {
    ...explanationOf(screen, zone.key),
    screen, key: zone.key, target: zone.target, action: zone.action ?? null, reveal: zone.reveal ?? null, needsProposal: NEEDS_PROPOSAL.includes(screen)
  };
}

function zoneStep(reference: string): TutorialStep {
  const [screen = '', key = ''] = reference.split('.');
  const zone = (ZONES[screen] ?? []).find(candidate => candidate.key === key);
  if (!zone) {
    throw new Error(`No tutorial zone ${reference}`);
  }
  return stepOf(screen, zone);
}

const shown = (standalone: boolean) => (step: TutorialStep) => standalone || !STANDALONE_ONLY.has(step.screen);

// The tour of the screen open, null for a screen without one.
export function pageTour(screen: string): Tour | null {
  const zones = ZONES[screen];
  return zones ? {
    id: `page:${screen}`, kind: 'page', title: `ui.tutorial.page.${screen}`, summary: 'ui.tutorial.page.summary',
    steps: zones.map(zone => stepOf(screen, zone))
  } : null;
}

// The main journeys, without the screens a host page does not show, nor a journey left without step.
export function journeys(standalone: boolean): Tour[] {
  return Object.entries(JOURNEYS).map(([id, references]) => ({
    id, kind: 'journey' as const, title: `ui.tutorial.journey.${id}.title`, summary: `ui.tutorial.journey.${id}.summary`,
    steps: references.map(zoneStep).filter(shown(standalone))
  })).filter(tour => tour.steps.length > 0);
}

// A tour by its id: « page:<screen> » or a journey.
export function tourOf(id: string, standalone: boolean): Tour | null {
  return id.startsWith('page:') ? pageTour(id.slice('page:'.length)) : journeys(standalone).find(tour => tour.id === id) ?? null;
}

// A step index kept inside the tour.
export function clamped(index: number, count: number): number {
  return Math.max(0, Math.min(index, count - 1));
}

// Whether the page may show the screen of a step now: the Review and its Preview wait for a proposal.
export function reachable(step: TutorialStep, hasProposal: boolean): boolean {
  return hasProposal || !step.needsProposal;
}

// Every zone of every screen, for the check that each one has its labels.
export function allSteps(): TutorialStep[] {
  return Object.entries(ZONES).flatMap(([screen, zones]) => zones.map(zone => stepOf(screen, zone)));
}
