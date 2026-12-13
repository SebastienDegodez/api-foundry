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
  // The Review and its Preview open on a proposal, which Generate creates.
  needsProposal: boolean;
};

export type Tour = { id: string; kind: 'page' | 'journey'; title: string; summary: string; steps: TutorialStep[] };

type Zone = { key: string; target: string | null; action?: Act };

// The step about the whole screen: it points at no zone, and blurs nothing.
const ABOUT: Zone = { key: 'about', target: null };

// The zones of each screen, in the order of its mock-up (PRD §19).
const ZONES: Record<string, Zone[]> = {
  overview: [ABOUT, { key: 'proposedContracts', target: 'proposed-contracts-title' },
    { key: 'coverage', target: 'coverage-title' }, { key: 'operationsCoverage', target: 'operations-coverage-title' },
    { key: 'contractTraffic', target: 'contract-traffic-title' }, { key: 'deliveries', target: 'deliveries-title' },
    { key: 'log', target: 'log-title' }],
  catalogue: [ABOUT, { key: 'changes', target: 'recent-changes-title' }],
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
  divergences: [ABOUT, { key: 'filters', target: 'divergence-filters' },
    { key: 'list', target: 'divergence-list', action: 'click' }, { key: 'detail', target: 'divergence-detail-title' },
    { key: 'declared', target: 'declared-contract-title' }, { key: 'observed', target: 'observed-traffic-title' },
    { key: 'whoIsRight', target: 'who-is-right-title' }, { key: 'fields', target: 'field-divergences-title' },
    { key: 'coverage', target: 'contract-coverage-title' }, { key: 'counts', target: 'traffic-counts-title' },
    { key: 'secondary', target: 'secondary-sources-title' }, { key: 'unmatched', target: 'unmatched-traffic-title' }],
  audit: [ABOUT, { key: 'contracts', target: 'audited-contracts', action: 'click' },
    { key: 'findings', target: 'findings-title' }, { key: 'fix', target: 'fix-title' },
    { key: 'correction', target: 'correction-heading' }, { key: 'differences', target: 'differences-heading' },
    { key: 'compatibility', target: 'compatibility-heading' }],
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
  settings: [ABOUT, { key: 'microcks', target: 'microcks-title' }, { key: 'outputs', target: 'outputs-title' },
    { key: 'retention', target: 'retention-title' }, { key: 'language', target: 'space-language-title' },
    { key: 'divergences', target: 'divergence-handling-title' }, { key: 'change', target: 'settings-change-heading' }]
};

// The main journeys: what a person comes to do, across the screens it takes, down to the controls. A step names a zone
// « screen.key ».
const JOURNEYS: Record<string, string[]> = {
  discover: ['overview.about', 'catalogue.about', 'generate.about', 'review.about', 'workflows.about', 'divergences.about',
    'audit.about', 'sources.about', 'context.about', 'settings.about'],
  deliver: ['generate.contract', 'generate.api', 'generate.needs', 'generate.techniques', 'generate.scenarios', 'generate.output',
    'generate.run', 'review.items', 'review.why', 'review.confidence', 'review.notices', 'review.pending', 'review.previewOpen',
    'preview.files', 'preview.diff', 'preview.checks', 'preview.title', 'preview.target', 'preview.open'],
  traffic: ['sources.listener', 'sources.collector', 'sources.har', 'sources.reception', 'sources.patterns', 'sources.contracts',
    'divergences.unmatched', 'divergences.filters', 'divergences.list', 'divergences.declared', 'divergences.observed',
    'divergences.whoIsRight', 'divergences.coverage'],
  fromTraffic: ['sources.patterns', 'generate.trafficContract', 'generate.flow', 'generate.trafficPreview', 'overview.proposedContracts'],
  audit: ['audit.contracts', 'audit.findings', 'audit.fix', 'audit.differences', 'audit.compatibility', 'audit.correction'],
  workflows: ['workflows.documents', 'workflows.correlation', 'workflows.detail', 'workflows.variants', 'workflows.links', 'workflows.arazzo'],
  setup: ['settings.microcks', 'settings.outputs', 'context.dictionaries', 'context.algorithms', 'context.memory', 'context.skills',
    'context.ai', 'context.threshold', 'context.change', 'settings.retention', 'settings.divergences']
};

const NEEDS_PROPOSAL = ['review', 'preview'];
// The catalogue is an entry of standalone Foundry only.
const STANDALONE_ONLY = ['catalogue'];

// The labels of a zone: ui.tutorial.step.<screen>.<zone>.title and .text.
function explanationOf(screen: string, key: string): Explanation {
  const base = `ui.tutorial.step.${screen}.${key}`;
  return { title: `${base}.title`, text: `${base}.text` };
}

function stepOf(screen: string, zone: Zone): TutorialStep {
  return {
    ...explanationOf(screen, zone.key),
    screen, key: zone.key, target: zone.target, action: zone.action ?? null, needsProposal: NEEDS_PROPOSAL.includes(screen)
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

const shown = (standalone: boolean) => (step: TutorialStep) => standalone || !STANDALONE_ONLY.includes(step.screen);

// The tour of the screen open, null for a screen without one.
export function pageTour(screen: string): Tour | null {
  const zones = ZONES[screen];
  return zones ? {
    id: `page:${screen}`, kind: 'page', title: `ui.tutorial.page.${screen}`, summary: 'ui.tutorial.page.summary',
    steps: zones.map(zone => stepOf(screen, zone))
  } : null;
}

// The main journeys, without the screens a host page does not show.
export function journeys(standalone: boolean): Tour[] {
  return Object.entries(JOURNEYS).map(([id, references]) => ({
    id, kind: 'journey' as const, title: `ui.tutorial.journey.${id}.title`, summary: `ui.tutorial.journey.${id}.summary`,
    steps: references.map(zoneStep).filter(shown(standalone))
  }));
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
