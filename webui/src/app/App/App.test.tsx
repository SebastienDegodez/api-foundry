import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { Profiler } from 'react';
import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';
import type { AgentFinding } from '../../shared/kernel/foundry';
import { aContractAudit, aCorrection, aDivergenceFollowUps, aDivergenceList, aPreview, aProposal, anApiPage, anAuditOverview, anItem } from '../../testing/fakeFoundryApi';
import { HostAccountContext } from '../AccountMenu/HostAccount';
import { App } from './App';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// jsdom has no showModal: the menu opens without making the page inert, which Playwright checks.
beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function showModal(this: HTMLDialogElement) { this.setAttribute('open', ''); };
  HTMLDialogElement.prototype.close = function close(this: HTMLDialogElement) { this.removeAttribute('open'); };
});

const labels = {
  'ui.tab.rights': 'Rights', 'ui.tab.join': 'Join a space', 'ui.join.none': 'You belong to no space', 'ui.join.title': 'Join a space', 'ui.join.elsewhere': 'Open the page of Foundry', 'ui.join.check': 'Was I answered', 'ui.join.waiting': 'Request pending', 'ui.rights.space': 'Space', 'ui.rights.back': 'Back to the spaces', 'ui.admin.spaces.members': 'Members', 'ui.reader.title': 'Reader of {0}', 'ui.reader.missing': 'Missing right: API: Modify',
  'ui.reader.titleExcept': 'Reader of {0}, except {1}', 'ui.reader.missingElsewhere': 'Missing on the rest: API: Modify',
  'ui.screens': 'Screens', 'ui.tab.overview': 'Overview', 'ui.tab.generate': 'Generate',
  'ui.generate.heading': 'Generate examples', 'ui.generate': 'Generate', 'ui.microcks.choose': 'Choose an API',
  'ui.overview.findings.many': '{0} findings to handle', 'ui.overview.findings.see': 'See the findings', 'ui.audit.type': 'Type of finding', 'ui.audit.type.traffic': 'Traffic', 'ui.audit.type.count': '{0} {1}', 'ui.refusal.NotYours': 'Not yours: {0}',
  'ui.tab.review': 'Review', 'ui.review.heading': 'Review of the examples',
  'ui.preview': 'Preview before delivery', 'ui.review.pullRequest.open': 'Open PR on {0}', 'ui.review.pullRequest.noAccepted': 'Accept an example first',
  'ui.preview.open': 'Open preview',
  'ui.tab.context': 'Context', 'ui.context': 'Team context', 'ui.context.algorithms.title': 'Algorithms',
  'ui.context.dictionaries': 'Dictionaries',
  'ui.tab.settings': 'Settings', 'ui.settings.heading': 'Settings', 'ui.settings.intro': 'Settings of {0}', 'ui.settings.retention.hint': 'Between {0} and {1} days',
  'ui.tab.sources': 'Sources', 'ui.sources.title': 'Sources of traffic', 'ui.sources.openCandidatesOf': 'Open the candidates of {0}',
  'ui.sources.candidates.many': '{0} candidates on {1} operations', 'ui.sources.candidates.one': '{0} candidates on {1} operation',
  'ui.tab.workflows': 'Workflows', 'ui.workflows.title': 'Arazzo workflows', 'ui.workflows.fromArazzo': 'Complete an Arazzo',
  'ui.workflows.contract': 'Contract', 'ui.workflows.arazzo.file': 'Arazzo document', 'ui.workflows.arazzo.complete': 'Complete the examples',
  'ui.workflows.arazzo.review': 'Review the new examples', 'ui.workflows.builtFromArazzo': 'Arazzo · {0}', 'ui.workflows.arazzo.status.complete': '{0} new · {1} reused',
  'ui.tab.audit': 'Quality', 'ui.audit.column.api': 'API',
  'ui.quality.tab.findings': 'Findings',
  'ui.tab.admin': 'Instance', 'ui.nav.administration': 'Administration', 'ui.admin.title': 'Administration of the AI providers', 'ui.admin.crumbs': 'Administration',
  'ui.admin.back': 'Back to {0}', 'ui.admin.usage.calls': 'Calls over {0} days', 'ui.context.ai.administration': 'Administration',
  'ui.connections.repository': '{0} · {1}', 'ui.teamSpace.settings': 'Team space: {0} · seed {1} · {2} examples', 'ui.ownership.mine': 'My APIs', 'ui.ownership.common': 'APIs without owner', 'ui.ownership.all': 'All APIs',
  'ui.tutorial.start': 'Tutorial', 'ui.tutorial.position': 'Step {0} of {1}', 'ui.tutorial.next': 'Next', 'ui.tutorial.previous': 'Previous',
  'ui.tutorial.close': 'Close', 'ui.tutorial.finish': 'Finish', 'ui.tutorial.skip': 'Skip', 'ui.tutorial.step.overview.about.title': 'The Overview',
  'ui.tutorial.step.generate.about.title': 'Generate step', 'ui.tutorial.page.overview': 'Tour of the Overview', 'ui.tutorial.journey.discover.title': 'Discover Foundry',
  'ui.tutorial.journey.deliver.title': 'Deliver examples', 'ui.tutorial.needsProposal': 'Generate first',
  'ui.tutorial.page.catalogue': 'Tour of the Catalogue', 'ui.tutorial.page.api': 'Tour of the page of an API', 'ui.tutorial.journey.portal.title': 'Discover an API',
  'ui.tutorial.inside.api': 'Open an API of the catalogue', 'ui.tutorial.step.catalogue.about.title': 'The catalogue',
  'ui.search.result.operation': '{0} · {1}', 'ui.search.kind.operation': 'Operation', 'ui.search.result.skill': '{0} · {1}', 'ui.search.kind.skill': 'Skill',
  'ui.nav.examples': 'Examples', 'ui.nav.first.settings': 'General', 'ui.nav.first.catalogue': 'APIs', 'ui.nav.menu': 'Menu', 'ui.top.team': 'Team: {0}', 'ui.top.join': 'Join a team', 'ui.top.joinAnother': 'Join another team', 'ui.top.company': 'Company',
  'ui.agents.link.more': 'See what the agent can do', 'ui.agents.link.noTeam': 'An agent works for a team', 'ui.account.of': 'My account: {0}', 'ui.account.member': 'Member of {0}', 'ui.account.noTeam': 'In no team yet', 'ui.account.signOut': 'Sign out', 'ui.top.skip': 'Go to the content', 'ui.tab.catalogue': 'Catalogue', 'ui.tab.changes': 'Changes', 'ui.tab.agents': 'Connect an agent', 'ui.agents.title': 'Connect an AI agent', 'ui.catalogue.title': 'API catalogue',
  'ui.catalogue.recent.title': 'Recent changes', 'ui.catalogue.recent.line': '{0} {1} → {2} · {3} breaking · {4}'
};
const order = { name: 'Order API', version: '1.3', owners: ['payments-team'], common: false, mine: true, changeable: true, labels: [] };
let asked: { url: string; method: string; headers?: Record<string, string> | undefined }[] = [];
let decided = false;
let audits: () => { status: number; body: unknown } = () => ({ status: 200, body: anAuditOverview() });
// Holds the answer of the first GET /api/audits until the test releases it.
let auditsGate: Promise<void> | null = null;
let agentFindings: AgentFinding[] = [];
let divergences: () => { status: number; body: unknown } = () => ({ status: 200, body: aDivergenceList() });
let teamFolder: () => { status: number; body: unknown } = () => ({ status: 200, body: { dictionaries: [], confidenceThreshold: '0.80', confidenceThresholdValid: true, repositories: [{ forge: 'github', name: 'acme/payments' }] } });
let administrator: () => { status: number; body: unknown } = () => ({ status: 200, body: { providers: [] } });
let teamSpace: () => { status: number; body: unknown } = () => ({ status: 200, body: { teamSpace: 'acme-payments', seed: 'seed-1' } });
const NO_SPACE = { spaces: [] as string[], manageable: false, names: [] as { space: string; name: string }[], decisions: [] };
let administered = NO_SPACE;
// The width of the window: a computer, unless a test says otherwise.
let width = 1440;
let mySpaces: { name: string; displayName?: string | null; changeable: boolean; changeableApis: string[] }[] = [];
let setup: () => { status: number; body: unknown } = () => ({ status: 200, body: { teamSpace: 'acme-payments', firstLaunch: false, withoutMicrocks: false, manageable: true, forge: 'github', repository: 'acme/payments' } });
let generation: () => { status: number; body: unknown } = () => ({ status: 201, body: { proposalId: 'prop-9', items: [] } });

let portal: (company: string) => { status: number; body: unknown } = () => ({ status: 404, body: { title: 'Refused', status: 404, detail: 'Page introuvable', reason: 'PageNotFound', parameters: [] } });
let partner: () => { status: number; body: unknown } = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'Réservé', reason: 'NotAPartner', parameters: [] } });

function answer(url: string, method: string): { status: number; body: unknown } {
  if (url.endsWith('/api/partner/catalogue')) return partner();
  if (url.includes('/api/partner/portals/')) return portal(url.split('/').pop()!);
  if (url.endsWith('/api/admin/personal-token-policy')) return { status: 200, body: { policy: { open: true, longestDays: 90, permissions: ['reading', 'generation', 'proposal'] }, decisions: [] } };
  if (url.endsWith('/personal-tokens')) return { status: 200, body: { tokens: [] } };
  if (url.endsWith('/api/admin/partner-companies')) return { status: 200, body: { companies: [], decisions: [] } };
  if (url.endsWith('/trusted-pipelines')) return { status: 200, body: { readable: true, manageable: true, pipelines: [], decisions: [] } };
  if (url.endsWith('/api/admin/archived-team-spaces')) return { status: 200, body: { spaces: [], decisions: [] } };
  if (url.includes('/api/my-api-claims/closed?api=')) return { status: 200, body: { claims: [] } };
  if (url.endsWith('/api/admin/deleted-apis')) return { status: 200, body: { apis: [], deleted: [], decisions: [] } };
  if (url.endsWith('/api/admin/api-claim-validation')) return { status: 200, body: { active: true, decisions: [] } };
  if (url.endsWith('/api/admin/api-claims') || url.endsWith('/api/api-claims')) return { status: 200, body: { claims: [] } };
  if (url.endsWith('/api/admin/identity-provider')) return { status: 200, body: { provider: { kind: 'oidc', address: 'https://id.acme.example', organisations: [] }, person: { id: '7c1e', name: 'Nadia', email: null, groups: ['foundry-admins'] } } };
  if (url.endsWith('/api/admin/trusted-forges')) return { status: 200, body: { forges: [], decisions: [] } };
  if (url.endsWith('/api/partner/apis/acme-payments')) {
    return { status: 200, body: { name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z', description: null, operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: null }] } };
  }
  if (url.endsWith('/api/partner/apis/acme-payments/operations/refunds.create')) {
    return { status: 200, body: { api: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z', operation: 'refunds.create', key: 'POST /refunds', group: null, description: null, fields: [], examples: [] } };
  }
  if (url.includes('/api/partner/apis/')) return { status: 404, body: { title: 'Refused', status: 404, detail: 'Page introuvable', reason: 'PageNotFound', parameters: [] } };
  if (url.endsWith('/api/messages')) return { status: 200, body: { language: 'en', messages: labels } };
  if (url.endsWith('/api/admin/team-spaces/paiements/roles')) return { status: 200, body: { space: 'paiements', manageable: true, roles: [], decisions: [] } };
  if (url.endsWith('/api/admin/team-spaces/paiements/api-rights')) return { status: 200, body: { space: 'paiements', apis: [], given: [], decisions: [] } };
  if (url.endsWith('/api/admin/team-spaces')) return { status: 200, body: administered };
  if (url.endsWith('/api/my-team-spaces')) return { status: 200, body: { spaces: mySpaces } };
  if (url.endsWith('/api/my-join-requests')) return { status: 200, body: { address: 'claire@acme.example', spaces: [{ space: 'paiements', displayName: null, request: { id: 'r1', standing: 'waiting' } }] } };
  if (url.endsWith('/api/team-space')) return teamSpace();
  if (method === 'GET' && url.endsWith('/api/team-space/setup')) return setup();
  if (method === 'PUT' && url.endsWith('/api/team-space/setup')) return { status: 200, body: { teamSpace: 'acme-payments', firstLaunch: false, withoutMicrocks: false, manageable: true, forge: 'github', repository: 'acme/contracts' } };
  if (/\/api\/microcks\/apis(\?events=true&graphql=true&grpc=true)?$/.test(url)) return { status: 200, body: [order] };
  if (url.includes('/api/portal/search?q=instalment')) {
    return { status: 200, body: { results: [{ kind: 'skill', api: 'acme-payments', version: '2.1.0', owner: { kind: 'team', teams: ['payments-team'] },
      operation: null, field: null, skill: 'Split a payment' }], total: 1 } };
  }
  if (url.endsWith('/api/portal/apis/acme-payments/agent-card')) {
    return { status: 200, body: { owner: { kind: 'team', teams: ['payments-team'] }, refused: null,
      card: { name: 'Payments agent', description: '', version: '1.0.0', skills: [], addresses: [], authentication: [], changedAt: null } } };
  }
  if (url.includes('/api/portal/search?q=refund')) {
    return { status: 200, body: { results: [{ kind: 'operation', api: 'acme-payments', version: '2.1.0', owner: { kind: 'team', teams: ['payments-team'] },
      operation: 'refunds.get', field: null }], total: 1 } };
  }
  if (url.endsWith('/api/portal/agents')) {
    return { status: 200, body: { address: 'https://foundry.acme.test/mcp/api-foundry/catalogue', teamContext: 'acme-payments', permissions: ['catalogue.read'], tools: [{ name: 'search_apis', use: 'read' }], alsoAvailable: ['llms.txt'] } };
  }
  if (url.includes('/api/portal/search')) return { status: 200, body: { results: [], total: 0 } };
  if (url.includes('/api/portal/scores')) {
    return { status: 200, body: { scores: [] } };
  }
  if (url.includes('/api/portal/catalogue')) {
    return { status: 200, body: { apis: [], verifiedAt: null, ageMinutes: null, stale: false, protocols: ['REST'],
      recentChanges: [{ api: 'acme-payments', currentVersion: '2.4.1', proposedVersion: '3.0.0', breaking: 1, comparedAt: '2026-12-09T09:50:00Z' }] } };
  }
  if (url.endsWith('/api/portal/client-generator')) {
    return { status: 200, body: { generator: 'Kiota', version: '1.40.0', languages: [{ language: 'csharp', maturity: 'stable', packages: [{ name: 'Microsoft.Kiota.Bundle', version: '2.2.0' }],
      commands: { client: 'foundry client generate {api} --lang csharp', operations: 'foundry client generate {api} --ops {operation} --lang csharp' } }] } };
  }
  if (url.endsWith('/api/portal/apis/acme-payments/operations/refunds.get')) {
    const operation = { operation: 'refunds.get', key: 'GET /refunds/{refundId}', group: null };
    return { status: 200, body: anApiPage({ operations: [operation], operation: { ...operation, fields: [] } }) };
  }
  if (url.endsWith('/api/microcks/apis/Order%20API/1.3')) return { status: 200, body: { apiName: 'Order API', apiVersion: '1.3', operations: [] } };
  if (method === 'POST' && url.endsWith('/api/proposals/microcks')) return generation();
  if (method === 'POST' && url.endsWith('/api/workflows/arazzo-examples')) {
    return { status: 201, body: { examples: { file: 'place.arazzo.yaml', submitted: true, unreadWorkflows: 0, workflows: [{ workflowId: 'place', steps: [
      { position: 1, stepId: 'createOrder', operation: 'POST /orders', example: 'created', reuse: 'designed', values: [], flag: '', detail: '' }] }] },
      proposal: aProposal({ proposalId: 'prop-9' }) } };
  }
  if (method === 'GET' && /\/api\/proposals\/prop-(9|0042)$/.test(url)) {
    return { status: 200, body: aProposal({ proposalId: url.split('/').pop()!, items: [anItem({ decision: decided ? 'accepted' : 'pending' }), anItem({ operation: 'GET /payments', itemName: '200 ok' })], pendingCount: 2 }) };
  }
  if (method === 'GET' && url.endsWith('/api/traffic')) {
    return { status: 200, body: { receiving: true, switchedOff: false, lastReceivedAt: null, exchanges: 12, ignoredSpans: 0, incomplete: 0, maskedToken: null,
      requestBodyAttributes: [], responseBodyAttributes: [], retentionDays: 7, endpoint: 'https://foundry.acme.test:4318', protocols: [] } };
  }
  if (method === 'GET' && url.endsWith('/api/traffic/candidates')) {
    return { status: 200, body: { unreached: [], apis: [{ apiName: 'Order API', apiVersion: '1.3', source: 'microcks', owners: ['payments-team'], common: false, changeable: true,
      candidates: 4, operations: 2, incomplete: 0, leftOut: 0, sameArguments: 0, unread: [] }] } };
  }
  if (method === 'POST' && url.endsWith('/api/traffic/candidates')) return { status: 201, body: aProposal({ proposalId: 'prop-9' }) };
  if (url.endsWith('/api/traffic/path-patterns')) return { status: 200, body: { algorithm: 'path.naming v2', patterns: [], hidden: 0, unreached: [], decisions: [] } };
  if (url.endsWith('/api/contracts/sources')) return { status: 200, body: { apis: [], unreached: [] } };
  if (url.endsWith('/api/traffic/bindings')) return { status: 200, body: { apis: [], unmatched: [], unlisted: 0, unreached: [] } };
  if (url.endsWith('/api/team-folder')) return teamFolder();
  if (url.endsWith('/api/team-folder/settings')) return { status: 200, body: { language: 'fr', languageValid: true, retentionDays: '30', retentionValid: true, retentionMinimum: 1, retentionMaximum: 90, manageable: true } };
  if (url.endsWith('/api/microcks/connection')) return { status: 200, body: { configured: true, url: 'https://microcks.acme.test', serviceAccount: 'foundry-reader', reachable: true } };
  if (url.endsWith('/api/traffic/divergences/follow-ups')) return { status: 200, body: aDivergenceFollowUps() };
  if (url.endsWith('/api/traffic/divergences')) return divergences();
  if (url.endsWith('/api/agent-findings')) return { status: 200, body: { findings: agentFindings } };
  if (url.endsWith('/api/algorithms')) return { status: 200, body: { algorithms: [{ algorithm: 'boundary.values', version: 1, state: 'ON' }], ignored: [] } };
  if (url.endsWith('/api/audits')) return method === 'POST' ? { status: 200, body: anAuditOverview({ contracts: [anAuditOverview().contracts[1]!] }) } : audits();
  if (method === 'GET' && url.includes('/api/audits/findings')) return { status: 200, body: aContractAudit() };
  if (method === 'GET' && url.includes('/api/audits/correction')) return { status: 200, body: aCorrection() };
  if (url.endsWith('/api/audits/rules')) return { status: 200, body: { ruleset: 'acme v2', rules: [] } };
  if (url.endsWith('/api/admin/ai-providers')) return administrator();
  if (url.endsWith('/api/admin/sdk-repositories')) {
    const answer = administrator();
    return answer.status === 200 ? { status: 200, body: { repositories: [] } } : answer;
  }
  if (url.endsWith('/api/admin/ai-usage')) return { status: 200, body: { days: 30, providers: [{ provider: 'openai', calls: 12 }], latest: [], unreadable: [], listed: true } };
  if (url.endsWith('/api/ai-engines')) return { status: 200, body: { engines: [], chosen: null } };
  if (url.endsWith('/api/my-agents/waiting')) return { status: 200, body: { agents: [], spaces: [], hasConnected: false } };
  if (url.endsWith('/api/team-memory')) return { status: 200, body: { proposed: [], promoted: [], threshold: 3 } };
  if (url.endsWith('/api/dictionary-proposals')) return { status: 200, body: { proposed: [], threshold: 5 } };
  if (url.endsWith('/api/skills')) return { status: 200, body: { skills: [], refused: [] } };
  if (method === 'GET' && url.endsWith('/preview')) return { status: 200, body: aPreview() };
  if (method === 'GET' && url.endsWith('/pull-request-description')) return { status: 200, body: { language: 'en', title: 'foundry: examples', body: 'Reviewed.', edited: false } };
  if (method === 'POST' && url.endsWith('/pull-request')) return { status: 201, body: { address: 'https://github.com/acme/payments/pull/7', branch: 'foundry/examples' } };
  if (method === 'GET' && /\/api\/proposals\/prop-9\/archive$/.test(url)) return { status: 200, body: {} };
  if (method === 'GET' && url.endsWith('/api/proposals/unknown')) return { status: 404, body: { title: 'Refused', status: 404, detail: 'Unknown proposal', reason: 'NotFound', parameters: [] } };
  if (url.endsWith('/api/proposals/open')) return { status: 200, body: { openProposals: 2, pendingItems: 7 } };
  if (url.endsWith('/coverage')) {
    return { status: 200, body: { operationCount: 1, withNominal: 1, withError: 0, techniques: [], operations: [], scenarios: { traced: 0, total: 0 } } };
  }
  // The page of an API without a change yet, its « Changes » tab included.
  if (/\/api\/portal\/apis\/[^/]+\//.test(url)) {
    return { status: 200, body: { comparisons: [], firstVersion: true, importedAt: null, verifiedAt: null, stale: false, operations: [], mine: [], guides: [],
      team: null, missingRightIn: null, newVersion: null, oldVersion: null } };
  }
  return { status: 200, body: { entries: [], changes: [] } };
}

beforeEach(() => {
  width = 1440;
  vi.stubGlobal('matchMedia', (query: string) => ({ matches: width <= Number(/\d+/.exec(query)?.[0]), addEventListener: vi.fn(), removeEventListener: vi.fn() }));
  // Most of these tests start on the first screen of the team; the catalogue, where everybody arrives, has its own.
  window.history.replaceState(null, '', '/#overview');
  asked = [];
  administered = NO_SPACE;
  mySpaces = [{ name: 'acme-payments', changeable: true, changeableApis: [] }];
  window.localStorage.clear();
  partner = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'Réservé', reason: 'NotAPartner', parameters: [] } });
  decided = false;
  audits = () => ({ status: 200, body: anAuditOverview() });
  auditsGate = null;
  divergences = () => ({ status: 200, body: aDivergenceList() });
  agentFindings = [];
  teamFolder = () => ({ status: 200, body: { dictionaries: [], confidenceThreshold: '0.80', confidenceThresholdValid: true, repositories: [{ forge: 'github', name: 'acme/payments' }] } });
  administrator = () => ({ status: 200, body: { providers: [] } });
  teamSpace = () => ({ status: 200, body: { teamSpace: 'acme-payments', seed: 'seed-1' } });
  setup = () => ({ status: 200, body: { teamSpace: 'acme-payments', firstLaunch: false, withoutMicrocks: false, manageable: true, forge: 'github', repository: 'acme/payments' } });
  generation = () => ({ status: 201, body: { proposalId: 'prop-9', items: [] } });
  vi.stubGlobal('fetch', async (url: string, init?: { method?: string; headers?: Record<string, string> }) => {
    asked.push({ url, method: init?.method ?? 'GET', headers: init?.headers });
    const { status, body } = answer(url, init?.method ?? 'GET');
    if (auditsGate && url.endsWith('/api/audits') && !init?.method) {
      const held = auditsGate;
      auditsGate = null;
      await held;
    }
    return { ok: status < 400, status, statusText: 'Refused', json: async () => body, blob: async () => new Blob(['zip']), headers: new Map() };
  });
});
afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
});

// The menu of the team, then the tabs of what an entry of it gathers; inside Microcks, one row holds every screen.
const GATHERED: Record<string, string> = { Generate: 'Examples', Review: 'Examples', General: 'Settings', Sources: 'Settings', Context: 'Settings', Rights: 'Settings', APIs: 'Catalogue', Changes: 'Catalogue' };
const menu = () => screen.getByRole('navigation', { name: 'Screens' });
const inNavigation = (of: string, name: string) => {
  const navigation = screen.queryByRole('navigation', { name: of });
  return navigation && within(navigation).queryByRole('button', { name: new RegExp(`^${name}\\d*$`) });
};
const tab = (name: string) => (inNavigation('Screens', name) ?? inNavigation(GATHERED[name] ?? '', name))!;
// The Administration is offered once Foundry said that the person administers the instance.
const openAdministration = async () => fireEvent.click(await within(menu()).findByRole('button', { name: 'Administration' }));
const open = (name: string) => {
  if (!tab(name)) fireEvent.click(tab(GATHERED[name]!));
  fireEvent.click(tab(name));
};

const account = { person: { name: 'Nadia Platform', signOut: vi.fn() }, languages: [{ code: 'en', name: 'English' }], dark: false, onLanguage: vi.fn(), onDark: vi.fn() };
// jsdom also calls « banner » the heading of a section; the bar comes first.
const topBar = () => screen.getAllByRole('banner')[0]!;
const bar = () => within(topBar());
const openAccount = () => fireEvent.click(bar().getByRole('button', { name: 'My account: Nadia Platform' }));
const openTutorial = () => {
  openAccount();
  fireEvent.click(screen.getByRole('button', { name: 'Tutorial' }));
};

const mount = async (host = '', session?: () => string) => {
  const view = render(
    <HostAccountContext value={host === 'microcks' ? null : account}><App base="http://foundry" host={host} language="en" session={session} /></HostAccountContext>
  );
  await act(async () => { await new Promise(resolve => setTimeout(resolve, 0)); });
  return view;
};

describe('App', () => {
  it('shows « Connecter un agent » alone at its address, and reads nothing of a team space (A6.5)', async () => {
    window.history.replaceState(null, '', '/?client_id=foundry-mcp&redirect_uri=https%3A%2F%2Fmcp%2Fback&state=7f#connect-agent');
    await mount();
    expect(await screen.findByRole('heading', { name: 'ui.connectAgent.nobody' })).toBeTruthy();
    expect(screen.queryByRole('navigation', { name: 'Screens' })).toBeNull();
    expect(asked.filter(call => /my-team-spaces|team-space$|audits/.test(call.url))).toEqual([]);
  });

  describe('the team space the person works in (A2.2)', () => {
    const picker = () => bar().getByRole('button', { name: /^Team: / });
    const teams = () => {
      fireEvent.click(picker());
      return within(screen.getByRole('group', { name: /^Team: / })).getAllByRole('button');
    };
    const choose = (name: string) => fireEvent.click(teams().find(team => team.textContent === name)!);
    const namedSpaces = () => new Set(asked.filter(call => call.url.endsWith('/api/team-space')).map(call => call.headers?.['Foundry-Team-Space']));
    const actions = async () => {
      window.history.replaceState(null, '', '/?proposal=prop-9');
      await mount();
      const all = await screen.findAllByRole('button', { name: /^(ui\.accept|ui\.edit|ui\.reject|ui\.approve)$/ });
      expect(all.length).toBeGreaterThan(3);
      return all;
    };

    it('is alone beside the way to join another for a person of one space, whose requests name it all the same', async () => {
      await mount();
      expect(teams().map(team => team.textContent)).toEqual(['acme-payments', 'Join another team']);
      expect([...namedSpaces()]).toEqual(['acme-payments']);
    });

    it('is the first of several, named in each request, then the one chosen, kept for the next visit', async () => {
      mySpaces = [{ name: 'acme-payments', changeable: true, changeableApis: [] }, { name: 'checkout-team', changeable: true, changeableApis: [] }];
      await mount();
      expect(picker().textContent).toBe('acme-payments');
      expect([...namedSpaces()]).toEqual(['acme-payments']);
      asked = [];
      choose('checkout-team');
      await waitFor(() => expect([...namedSpaces()]).toEqual(['checkout-team']));
      cleanup();
      asked = [];
      await mount();
      expect(picker().textContent).toBe('checkout-team');
      expect([...namedSpaces()]).toEqual(['checkout-team']);
    });

    it('AC-01: a person of none arrives on the catalogue without a menu, reads « Join a space » without the refusal of a team, and works in the space once accepted', async () => {
      mySpaces = [];
      teamSpace = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'Not yours', reason: 'NotYours', parameters: ['-'] } });
      window.history.replaceState(null, '', '/');
      const { container } = await mount();
      expect(screen.getByRole('heading', { name: 'API catalogue' })).not.toBeNull();
      expect(screen.queryByRole('navigation', { name: 'Screens' })).toBeNull();
      fireEvent.click(bar().getByRole('button', { name: 'Join a team' }));
      expect(await screen.findByRole('heading', { name: 'You belong to no space' })).not.toBeNull();
      expect(bar().getByRole('button', { name: 'Join a team' }).getAttribute('aria-current')).toBe('page');
      expect(await screen.findByText('Request pending')).not.toBeNull();
      expect(container.querySelector('#refusal')?.textContent).toBe('');
      expect(asked.some(call => /\/api\/(audits|proposals\/open|team-space\/setup)$/.test(call.url))).toBe(false);
      mySpaces = [{ name: 'paiements', changeable: true, changeableApis: [] }];
      teamSpace = () => ({ status: 200, body: { teamSpace: 'paiements', seed: 'seed-1' } });
      fireEvent.click(await screen.findByRole('button', { name: 'Was I answered' }));
      await waitFor(() => expect([...namedSpaces()]).toContain('paiements'));
      await waitFor(() => expect(tab('Overview')).not.toBeNull());
      open('Overview');
      expect(await screen.findByText('6 findings to handle')).not.toBeNull();
    });

    it('AC-02: keeps the screen open when the person chooses another team, read again for it', async () => {
      mySpaces = [{ name: 'acme-payments', changeable: true, changeableApis: [] }, { name: 'checkout-team', changeable: true, changeableApis: [] }];
      await mount();
      open('Quality');
      asked = [];
      choose('checkout-team');
      await waitFor(() => expect(asked.some(call => call.url.endsWith('/api/audits') && call.headers?.['Foundry-Team-Space'] === 'checkout-team')).toBe(true));
      expect(tab('Quality').getAttribute('aria-current')).toBe('page');
      expect(picker().textContent).toBe('checkout-team');
    });

    it('#916: a member joins another space from the top bar', async () => {
      await mount();
      choose('Join another team');
      expect(await screen.findByRole('region', { name: 'Join a space' })).not.toBeNull();
    });

    it('#916: an administrator of the instance of no space arrives on the Administration, and may still join one', async () => {
      mySpaces = [];
      administered = { ...NO_SPACE, manageable: true };
      window.history.replaceState(null, '', '/');
      await mount();
      expect(within(menu()).getAllByRole('button').map(entry => entry.textContent)).toEqual(['Administration']);
      expect(await screen.findByRole('heading', { name: 'Administration of the AI providers' })).not.toBeNull();
      expect(screen.queryByRole('heading', { name: 'You belong to no space' })).toBeNull();
      fireEvent.click(bar().getByRole('button', { name: 'Join a team' }));
      expect(await screen.findByRole('heading', { name: 'You belong to no space' })).not.toBeNull();
    });

    it.each([false, true])('#916: inside Microcks nobody joins a space: a person of none, administrator of the instance or not (%s), is sent to the page of Foundry', async manageable => {
      const { unmount } = await mount('microcks');
      expect(screen.queryByRole('button', { name: 'Join a space' })).toBeNull();
      unmount();
      mySpaces = [];
      administered = { ...NO_SPACE, manageable };
      asked = [];
      await mount('microcks');
      expect(screen.getByRole('region', { name: 'You belong to no space' }).textContent).toContain('Open the page of Foundry');
      expect(screen.queryByRole('button', { name: 'Join a space' })).toBeNull();
      expect(screen.queryByRole('button', { name: 'Tutorial' })).toBeNull();
      expect(asked.some(call => call.url.endsWith('/api/my-join-requests'))).toBe(false);
    });

    it('#916: a person of no space is offered no tour nor API that leads to the screens of a team', async () => {
      mySpaces = [];
      await mount();
      openTutorial();
      expect(screen.getByText('Discover an API')).not.toBeNull();
      expect(screen.queryByText('Deliver examples')).toBeNull();
      const search = within(screen.getByRole('search')).getByRole('combobox');
      fireEvent.focus(search);
      fireEvent.change(search, { target: { value: 'order' } });
      await act(async () => { await new Promise(resolve => setTimeout(resolve, 0)); });
      expect(asked.some(call => call.url.endsWith('/api/microcks/apis'))).toBe(true);
      expect(screen.queryByRole('option', { name: /Order API/ })).toBeNull();
    });

    it('#1163: a person of none is led from « Connect an agent » to the teams they may join', async () => {
      mySpaces = [];
      window.history.replaceState(null, '', '/#catalogue');
      await mount();
      fireEvent.click(bar().getByRole('button', { name: 'Connect an agent' }));
      const panel = within(screen.getByRole('group', { name: 'Connect an agent' }));
      expect(panel.getByText('An agent works for a team')).toBeTruthy();
      fireEvent.click(panel.getByRole('button', { name: 'Join a team' }));
      expect(screen.getByRole('heading', { name: 'You belong to no space' })).toBeTruthy();
      expect(screen.queryByRole('group', { name: 'Connect an agent' })).toBeNull();
    });

    it('#914: is read by its name with its identifier, and named by its identifier in each request', async () => {
      mySpaces = [{ name: 'acme-payments', displayName: 'Paiements Europe', changeable: false, changeableApis: [] }];
      await mount();
      expect(picker().textContent).toBe('Paiements Europe · acme-payments');
      expect(screen.getByText('Reader of Paiements Europe · acme-payments')).not.toBeNull();
      expect([...namedSpaces()]).toEqual(['acme-payments']);
      cleanup();
      mySpaces = [...mySpaces, { name: 'checkout-team', displayName: null, changeable: true, changeableApis: [] }];
      await mount();
      expect(teams().map(team => team.textContent)).toEqual(['Paiements Europe · acme-payments', 'checkout-team', 'Join another team']);
    });

    it('#914: is the one whose members are named, from the Administration and back', async () => {
      administered = { ...NO_SPACE, spaces: ['acme-payments', 'paiements'], manageable: true, names: [{ space: 'paiements', name: 'Équipe Paiements' }] };
      await mount();
      await openAdministration();
      fireEvent.click(await screen.findByRole('button', { name: 'Members', description: 'Équipe Paiements · paiements' }));
      expect(await screen.findByRole('combobox', { name: 'Space' })).toHaveProperty('value', 'paiements');
      fireEvent.click(screen.getByRole('link', { name: 'Back to the spaces' }));
      expect(await screen.findByRole('heading', { name: 'Administration of the AI providers' })).not.toBeNull();
    });

    it('names it in a download too, once there are several, and leaves the proposal of a link behind with its space', async () => {
      mySpaces = [{ name: 'acme-payments', changeable: true, changeableApis: [] }, { name: 'checkout-team', changeable: false, changeableApis: [] }];
      vi.stubGlobal('URL', Object.assign(URL, { createObjectURL: () => 'blob:zip', revokeObjectURL: () => {} }));
      window.history.replaceState(null, '', '/?proposal=prop-9');
      const { container } = await mount();
      await screen.findByRole('button', { name: 'ui.approve' });
      const link = document.createElement('a');
      link.href = 'http://foundry/api/proposals/prop-9/archive';
      link.dataset.download = '';
      container.querySelector('.foundry')!.append(link);
      fireEvent.click(link);
      await waitFor(() => expect(asked.find(call => call.url.endsWith('/archive'))?.headers?.['Foundry-Team-Space']).toBe('acme-payments'));
      choose('checkout-team');
      await waitFor(() => expect(namedSpaces().has('checkout-team')).toBe(true));
      expect(window.location.search).toBe('');
      expect(asked.some(call => call.url.endsWith('/prop-9') && call.headers?.['Foundry-Team-Space'] === 'checkout-team')).toBe(false);
    });

    it('tells a reader nothing on the Administration, which is not about their space', async () => {
      mySpaces = [{ name: 'acme-payments', changeable: false, changeableApis: [] }];
      administered = { ...NO_SPACE, manageable: true };
      await mount();
      expect(screen.getByText('Missing right: API: Modify')).not.toBeNull();
      await openAdministration();
      expect(screen.queryByText('Missing right: API: Modify')).toBeNull();
    });

    it('AC-02: a reader sees the proposal, its actions disabled and described by the right missing', async () => {
      mySpaces = [{ name: 'acme-payments', changeable: false, changeableApis: [] }];
      const disabled = await actions();
      const why = document.getElementById(disabled[0]!.getAttribute('aria-describedby')!);
      expect(why?.textContent).toBe('Reader of acme-payments Missing right: API: Modify');
      disabled.forEach(button => {
        expect(button).toHaveProperty('disabled', true);
        expect(button.getAttribute('aria-describedby')).toBe(why!.id);
      });
    });

    it('AC-02: a contributor keeps them, without any notice', async () => {
      (await actions()).forEach(button => expect(button).toHaveProperty('disabled', false));
      expect(screen.queryByText('Missing right: API: Modify')).toBeNull();
    });
  });

  describe('the account of the person', () => {
    it('AC-03: tells who they are, holds their screens and signs them out', async () => {
      await mount();
      openAccount();
      const own = () => within(screen.getByRole('group', { name: 'My account: Nadia Platform' }));
      expect(own().getByText('Member of acme-payments')).toBeTruthy();
      fireEvent.click(own().getByRole('button', { name: 'Sign out' }));
      expect(account.person.signOut).toHaveBeenCalledTimes(1);
      fireEvent.click(own().getByRole('button', { name: 'ui.tab.tokens' }));
      expect(screen.queryByRole('group', { name: 'My account: Nadia Platform' })).toBeNull();
      openAccount();
      expect(own().getByRole('button', { name: 'ui.tab.tokens' }).getAttribute('aria-current')).toBe('page');
    });

    it('AC-04: is the one of the host inside Microcks', async () => {
      await mount('microcks');
      expect(screen.queryByRole('button', { name: /^My account/ })).toBeNull();
      expect(screen.getByRole('button', { name: 'Tutorial' })).toBeTruthy();
    });

    it('comes after a link that leads past the bar and the menu', async () => {
      await mount();
      fireEvent.click(screen.getByRole('link', { name: 'Go to the content' }));
      expect(document.activeElement).toBe(screen.getByRole('main'));
      expect(window.location.hash).not.toBe('#content');
    });
  });

  describe('the menu of the team', () => {
    const entries = () => within(menu()).getAllByRole('button').map(entry => entry.textContent!.replace(/\d+$/, ''));

    it('AC-01: is beside the catalogue, where a member arrives, none of its entries current', async () => {
      window.history.replaceState(null, '', '/');
      await mount();
      expect(screen.getByRole('heading', { name: 'API catalogue' })).toBeTruthy();
      expect(entries()).toEqual(['Overview', 'Quality', 'Examples', 'Workflows', 'Settings']);
      expect(within(menu()).queryAllByRole('button', { current: 'page' })).toEqual([]);
    });

    it('AC-02: gathers the screens of a task in tabs, and offers the Administration to who administers the instance', async () => {
      administered = { ...NO_SPACE, manageable: true };
      await mount();
      await waitFor(() => expect(entries()).toEqual(['Overview', 'Quality', 'Examples', 'Workflows', 'Settings', 'Administration']));
      open('Settings');
      const tabs = within(screen.getByRole('navigation', { name: 'Settings' })).getAllByRole('button');
      expect(tabs.map(shown => shown.textContent)).toEqual(['General', 'Sources', 'Context', 'Rights']);
      open('Sources');
      expect(tab('Sources').getAttribute('aria-current')).toBe('page');
      expect(tab('Settings').getAttribute('aria-current')).toBe('page');
      expect(document.title).toBe('Sources · API Foundry');
    });

    it('AC-04: opens over the page on a narrow screen, with the catalogue and the agent above the entries of the team', async () => {
      width = 390;
      await mount();
      expect(screen.queryByRole('navigation', { name: 'Screens' })).toBeNull();
      fireEvent.click(bar().getByRole('button', { name: 'Menu' }));
      const opened = within(screen.getByRole('dialog', { name: 'Menu' }));
      expect(entries()).toEqual(['Catalogue', 'Connect an agent', 'Overview', 'Quality', 'Examples', 'Workflows', 'Settings']);
      fireEvent.click(opened.getByRole('button', { name: 'Workflows' }));
      expect(screen.queryByRole('dialog', { name: 'Menu' })).toBeNull();
      expect(screen.getByRole('heading', { name: 'Arazzo workflows' })).toBeTruthy();
    });
  });

  describe('page frame', () => {
    it('standalone, shows the API Foundry logo, the team space, its search and its connections', async () => {
      const { container } = await mount();
      expect(container.querySelector('h1.brand.logo svg[aria-label="API Foundry"]')).not.toBeNull();
      expect(bar().getByRole('button', { name: 'Team: acme-payments' })).toBeTruthy();
      expect(container.querySelector('#team-space')?.textContent).toContain('acme-payments');
      expect(screen.getByRole('search')).not.toBeNull();
      expect(container.querySelector('#connection-repository')?.textContent).toContain('acme/payments');
    });

    it('inside Microcks, names Foundry in text, without search nor connections, and reads no first launch', async () => {
      const { container } = await mount('microcks');
      expect(container.querySelector('h1.brand:not(.logo)')?.textContent).toBe('API Foundry');
      expect(screen.queryByRole('search')).toBeNull();
      expect(container.querySelector('#connections')).toBeNull();
      expect(asked.some(call => call.url.endsWith('/api/team-space/setup'))).toBe(false);
    });

    it('opens a team space without configuration on its first launch, without navigation across the page, and skipping it opens the Overview', async () => {
      setup = () => ({ status: 200, body: { teamSpace: 'acme-payments', firstLaunch: true, withoutMicrocks: false, manageable: true } });
      const { container } = await mount();
      expect(container.querySelector('section.onboarding')).not.toBeNull();
      expect(screen.queryByRole('navigation', { name: 'Screens' })).toBeNull();
      expect(container.querySelector('.foundry')?.classList.contains('without-navigation')).toBe(true);
      fireEvent.click(container.querySelector('section.onboarding button.secondary') as HTMLButtonElement);
      await waitFor(() => expect(container.querySelector('#waiting-title')).not.toBeNull());
      expect(container.querySelector('.foundry')?.classList.contains('without-navigation')).toBe(false);
    });

    it('records the first launch, then shows the Overview with the connections and the divergences read again', async () => {
      setup = () => ({ status: 200, body: { teamSpace: 'acme-payments', firstLaunch: true, withoutMicrocks: false, manageable: true } });
      const { container } = await mount();
      const reads = (path: string) => asked.filter(call => call.method === 'GET' && call.url.endsWith(path)).length;
      const before = { microcks: reads('/api/microcks/apis'), divergences: reads('/api/traffic/divergences') };
      fireEvent.click(container.querySelector('section.onboarding button.primary') as HTMLButtonElement);
      await waitFor(() => expect(container.querySelector('#waiting-title')).not.toBeNull());
      expect(asked.some(call => call.method === 'PUT' && call.url.endsWith('/api/team-space/setup'))).toBe(true);
      await waitFor(() => expect(reads('/api/microcks/apis')).toBeGreaterThan(before.microcks));
      expect(reads('/api/traffic/divergences')).toBe(before.divergences + 1);
      expect(container.querySelector('#connection-repository')?.textContent).toContain('acme/contracts');
    });

    it('opens the proposal of a review link even when the team space was never set up', async () => {
      setup = () => ({ status: 200, body: { teamSpace: 'acme-payments', firstLaunch: true, withoutMicrocks: false, manageable: true } });
      window.history.replaceState(null, '', '/?proposal=prop-0042');
      const { container } = await mount();
      await waitFor(() => expect(tab('Review').getAttribute('aria-current')).toBe('page'));
      expect(container.querySelector('section.onboarding')).toBeNull();
    });

    it('opens the « Changes » tab a changelog links to even when the team space was never set up', async () => {
      setup = () => ({ status: 200, body: { teamSpace: 'acme-payments', firstLaunch: true, withoutMicrocks: false, manageable: true } });
      window.history.replaceState(null, '', '/#changes/acme%20payments');
      await mount();
      expect((await screen.findByRole('tab', { name: /changes/i })).getAttribute('aria-selected')).toBe('true');
    });

    it('says the space works without Microcks, and its link opens the first launch', async () => {
      setup = () => ({ status: 200, body: { teamSpace: 'acme-payments', firstLaunch: false, withoutMicrocks: true, manageable: true } });
      const { container } = await mount();
      const banner = container.querySelector('#without-microcks');
      expect(banner).not.toBeNull();
      fireEvent.click(banner!.querySelector('a')!);
      expect(container.querySelector('section.onboarding')).not.toBeNull();
      expect(container.querySelector('#without-microcks')).toBeNull();
    });
  });

  it('opens the catalogue on the page of the operation the search found, standalone', async () => {
    const { container } = await mount();
    const field = screen.getByRole('combobox');
    fireEvent.focus(field);
    fireEvent.change(field, { target: { value: 'refund' } });
    const found = await screen.findByRole('option', { name: /refunds\.get/ });
    fireEvent.click(found);
    await waitFor(() => expect(asked.some(call => call.url.endsWith('/api/portal/apis/acme-payments/operations/refunds.get'))).toBe(true));
    await waitFor(() => expect(container.querySelector('#operations')).not.toBeNull());
    expect(field).toHaveProperty('value', '');
  });

  it('opens the page of the API on its agent when the search found a skill', async () => {
    await mount();
    const field = screen.getByRole('combobox');
    fireEvent.focus(field);
    fireEvent.change(field, { target: { value: 'instalment' } });
    fireEvent.click(await screen.findByRole('option', { name: /Split a payment/ }));
    expect(await screen.findByRole('article', { name: 'Payments agent' })).not.toBeNull();
  });

  // EP-001-S17: the pages of the portal, for the whole company, beside the menu of the team.
  describe('the pages of the portal', () => {
    const portal = () => within(screen.getByRole('navigation', { name: 'Catalogue' })).getAllByRole('button');
    const currentEntries = () => portal().map(entry => entry.getAttribute('aria-current'));

    it('open the catalogue under the top bar of every page: the logo, the team, the entries of the company, the search with « / », and the menu of the team', async () => {
      window.history.replaceState(null, '', '/#catalogue');
      const { container } = await mount();
      expect(topBar().querySelector('h1.brand.logo svg[aria-label="API Foundry"]')).not.toBeNull();
      expect(bar().getByRole('button', { name: 'Team: acme-payments' })).toBeTruthy();
      expect(within(bar().getByRole('navigation', { name: 'Company' })).getAllByRole('button').map(entry => entry.getAttribute('aria-current'))).toEqual(['page', null]);
      expect(portal().map(entry => entry.textContent)).toEqual(['APIs', 'Changes']);
      expect(currentEntries()).toEqual(['page', null]);
      expect(bar().getByRole('search')).not.toBeNull();
      expect(topBar().querySelector('.search kbd')?.textContent).toBe('/');
      expect(within(menu()).queryAllByRole('button', { current: 'page' })).toEqual([]);
      expect(container.querySelector('#team-space')).toBeNull();
      await waitFor(() => expect(container.querySelector('#catalogue')).not.toBeNull());
    });

    it('AC-05: open « Changes » from its tab, the recent changes current, then the catalogue again', async () => {
      window.history.replaceState(null, '', '/#catalogue');
      const { container } = await mount();
      open('Changes');
      expect(currentEntries()).toEqual([null, 'page']);
      expect(container.querySelector('#catalogue')).toBeNull();
      await waitFor(() => expect(container.querySelector('#recent-changes-page #recent-changes li button')?.textContent)
        .toBe('acme-payments v2.4.1 → v3.0.0 · 1 breaking · 2026-12-09'));
      open('APIs');
      expect(currentEntries()).toEqual(['page', null]);
      await waitFor(() => expect(container.querySelector('#catalogue')).not.toBeNull());
    });

    it('keep « Catalogue » current on the page of an operation, whose entry brings the catalogue back', async () => {
      const { container } = await mount();
      const field = screen.getByRole('combobox');
      fireEvent.focus(field);
      fireEvent.change(field, { target: { value: 'refund' } });
      fireEvent.click(await screen.findByRole('option', { name: /refunds\.get/ }));
      await waitFor(() => expect(container.querySelector('#operations')).not.toBeNull());
      expect(bar().getByRole('button', { name: 'Catalogue' }).getAttribute('aria-current')).toBe('page');
      expect(screen.queryByRole('navigation', { name: 'Catalogue' })).toBeNull();
      fireEvent.click(bar().getByRole('button', { name: 'Catalogue' }));
      await waitFor(() => expect(container.querySelector('#catalogue')).not.toBeNull());
      expect(container.querySelector('#operations')).toBeNull();
    });

    it('keep the tutorial in the bar of the portal: the tour of the page of an API while one is open, then the tour of the catalogue', async () => {
      const { container } = await mount();
      const field = screen.getByRole('combobox');
      fireEvent.focus(field);
      fireEvent.change(field, { target: { value: 'refund' } });
      fireEvent.click(await screen.findByRole('option', { name: /refunds\.get/ }));
      await waitFor(() => expect(container.querySelector('#operations')).not.toBeNull());
      openTutorial();
      fireEvent.click(screen.getByRole('button', { name: /Tour of the page of an API/ }));
      expect(screen.getByRole('dialog')).toBeTruthy();
      expect(container.querySelector('#operations')).not.toBeNull();
      fireEvent.click(screen.getByRole('button', { name: 'Close' }));
      fireEvent.click(bar().getByRole('button', { name: 'Catalogue' }));
      await waitFor(() => expect(container.querySelector('#catalogue')).not.toBeNull());
      openTutorial();
      expect(screen.getByRole('button', { name: /Tour of the Catalogue/ })).toBeTruthy();
    });

    it('ask, on the journey of the portal, to open an API of the catalogue for a step of its page', async () => {
      window.history.replaceState(null, '', '/#catalogue');
      const { container } = await mount();
      openTutorial();
      fireEvent.click(screen.getByRole('button', { name: /Discover an API/ }));
      expect(screen.getByRole('dialog', { name: 'The catalogue' })).toBeTruthy();
      for (let step = 0; step < 4; step += 1) fireEvent.click(screen.getByRole('button', { name: /^(Next|Skip)$/ }));
      expect(screen.getByText('Open an API of the catalogue')).toBeTruthy();
      await waitFor(() => expect(container.querySelector('#catalogue')).not.toBeNull());
    });

    it('bring the catalogue back from the page of an API for a step of the catalogue', async () => {
      const { container } = await mount();
      const field = screen.getByRole('combobox');
      fireEvent.focus(field);
      fireEvent.change(field, { target: { value: 'refund' } });
      fireEvent.click(await screen.findByRole('option', { name: /refunds\.get/ }));
      await waitFor(() => expect(container.querySelector('#operations')).not.toBeNull());
      openTutorial();
      fireEvent.click(screen.getByRole('button', { name: /Discover an API/ }));
      expect(screen.getByRole('dialog', { name: 'The catalogue' })).toBeTruthy();
      await waitFor(() => expect(container.querySelector('#catalogue')).not.toBeNull());
      expect(container.querySelector('#operations')).toBeNull();
    });

    it('open « Connect an agent » from what it shows in the bar (EP-002-S03): the page of the address of API Foundry MCP', async () => {
      window.history.replaceState(null, '', '/#catalogue');
      const { container } = await mount();
      await waitFor(() => expect(container.querySelector('#catalogue')).not.toBeNull());
      fireEvent.click(bar().getByRole('button', { name: 'Connect an agent' }));
      expect(container.querySelector('#catalogue')).not.toBeNull();
      fireEvent.click(await bar().findByRole('button', { name: 'See what the agent can do' }));
      expect(bar().getByRole('button', { name: 'Connect an agent' }).getAttribute('aria-current')).toBe('page');
      expect(screen.queryByRole('navigation', { name: 'Catalogue' })).toBeNull();
      const agents = screen.getByRole('region', { name: 'Connect an AI agent' });
      expect(within(agents).getByRole('heading', { level: 2, name: 'Connect an AI agent' })).toBeTruthy();
      expect(await within(agents).findByText('https://foundry.acme.test/mcp/api-foundry/catalogue')).toBeTruthy();
    });

    it('open « Changes » from its link', async () => {
      window.history.replaceState(null, '', '/#changes');
      const { container } = await mount();
      expect(currentEntries()).toEqual([null, 'page']);
      await waitFor(() => expect(container.querySelector('#recent-changes-page')).not.toBeNull());
    });

    it('open the « Changes » tab of the API a changelog links to', async () => {
      window.history.replaceState(null, '', '/#changes/acme%20payments');
      await mount();
      expect(bar().getByRole('button', { name: 'Catalogue' }).getAttribute('aria-current')).toBe('page');
      const changes = await screen.findByRole('tab', { name: /changes/i });
      expect(changes.getAttribute('aria-selected')).toBe('true');
      expect(screen.getAllByRole('heading', { level: 2, name: /acme payments/ }).length).toBeGreaterThan(0);
    });
  });

  it('shows the Overview its link names, with the menu of the team', async () => {
    const { container } = await mount();
    expect(container.querySelector('.foundry')?.classList.contains('standalone')).toBe(true);
    expect(tab('Overview').getAttribute('aria-current')).toBe('page');
    await waitFor(() => expect(container.querySelector('#waiting-title')?.textContent).toBe('6 findings to handle'));
    expect((container.querySelector('#generate-heading')?.closest('div[hidden]'))).not.toBeNull();
  });

  it('opens Generate from the navigation, keeping what was typed there when coming back', async () => {
    const { container } = await mount();
    open('Generate');
    expect(container.querySelector('#generate-heading')?.closest('div[hidden]')).toBeNull();
    expect(tab('Generate').getAttribute('aria-current')).toBe('page');
    expect(container.querySelector('#waiting-title')).toBeNull();
    await waitFor(() => expect((container.querySelector('#microcks-api') as HTMLSelectElement).options).toHaveLength(2));
    fireEvent.change(container.querySelector('#microcks-api') as HTMLElement, { target: { value: '0' } });
    open('Overview');
    expect(container.querySelector('#waiting-title')).not.toBeNull();
    open('Generate');
    expect((container.querySelector('#microcks-api') as HTMLSelectElement).value).toBe('0');
    expect(container.querySelector('.seed')?.textContent).toBe('seed-1');
  });

  it('opens « Quality » from the main action of the Overview, or filtered on the type chosen, standalone and inside Microcks (#1165 AC-02)', async () => {
    const pressed = async () => (await within(await screen.findByRole('group', { name: 'Type of finding' })).findByRole('button', { pressed: true })).textContent;
    for (const host of ['', 'microcks']) {
      const { container, unmount } = await mount(host);
      fireEvent.click(await screen.findByRole('button', { name: 'Traffic 3' }));
      expect(screen.getByRole('heading', { level: 2, name: 'Quality' })).toBeTruthy();
      expect(container.querySelector('#waiting-title')).toBeNull();
      expect(await pressed()).toBe('Traffic 3');
      open('Overview');
      fireEvent.click(await screen.findByRole('button', { name: 'See the findings' }));
      expect(await pressed()).toBe('ui.audit.type.all 6');
      unmount();
    }
  });

  it('returns to the catalogue when the logo is clicked, standalone', async () => {
    const { container } = await mount();
    open('Context');
    expect(tab('Context').getAttribute('aria-current')).toBe('page');
    fireEvent.click(container.querySelector('.brand .home') as HTMLElement);
    expect(tab('APIs').getAttribute('aria-current')).toBe('page');
  });

  it('offers the tour of the page or a main journey, and walks the journey across its screens', async () => {
    await mount();
    expect(screen.queryByRole('dialog')).toBeNull();
    openTutorial();
    expect(screen.getByRole('button', { name: /Tour of the Overview/ })).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: /Discover Foundry/ }));
    expect(screen.getByRole('dialog', { name: 'The catalogue' })).toBeTruthy();
    expect(screen.getByText(/^Step 1 of 10$/)).toBeTruthy();
    for (let step = 1; step < 5; step += 1) fireEvent.click(screen.getByRole('button', { name: /^(Next|Skip)$/ }));
    expect(screen.getByRole('dialog', { name: 'Generate step' })).toBeTruthy();
    expect(tab('Generate').getAttribute('aria-current')).toBe('page');
    fireEvent.click(screen.getByRole('button', { name: 'Previous' }));
    expect(screen.getByText(/^Step 4 of 10$/)).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: 'Close' }));
    expect(screen.queryByRole('dialog')).toBeNull();
  });

  it('waits on the Generate screen for a proposal before a step of the Review', async () => {
    await mount();
    openTutorial();
    fireEvent.click(screen.getByRole('button', { name: /Deliver examples/ }));
    for (let step = 0; step < 7; step += 1) fireEvent.click(screen.getByRole('button', { name: /^(Next|Skip)$/ }));
    expect(screen.getByText('Generate first')).toBeTruthy();
    expect(tab('Generate').getAttribute('aria-current')).toBe('page');
  });

  it('opens on the screen the link names standalone', async () => {
    window.history.replaceState(null, '', '/#generate');
    const { container } = await mount();
    expect(container.querySelector('#generate-heading')?.closest('div[hidden]')).toBeNull();
    expect(container.querySelector('#waiting-title')).toBeNull();
  });

  it('opens the Context from the navigation, reads its zones and leaves them when another screen opens', async () => {
    teamFolder = () => ({ status: 200, body: { dictionaries: [{ name: 'order-status.csv', field: 'order.status', values: 2, text: 'A\nB' }], confidenceThreshold: '0.80', confidenceThresholdValid: true, repositories: [] } });
    const { container } = await mount();
    expect(tab('Settings').getAttribute('aria-current')).toBeNull();
    open('Context');
    expect(tab('Context').getAttribute('aria-current')).toBe('page');
    expect(container.querySelector('#context-heading')?.textContent).toBe('Team context');
    await waitFor(() => expect(container.querySelector('#dictionaries tbody tr code')?.textContent).toBe('order-status.csv'));
    expect(container.querySelector('#algorithms-heading')?.textContent).toBe('Algorithms');
    expect(container.querySelector('#waiting-title')).toBeNull();
    open('Overview');
    expect(container.querySelector('#context')).toBeNull();
  });

  it('opens on the Context when the link names it standalone, and inside Microcks keeps it one tab of the row', async () => {
    window.history.replaceState(null, '', '/#context');
    const standalone = await mount();
    expect(standalone.container.querySelector('#context-heading')).not.toBeNull();
    expect(tab('Context').getAttribute('aria-current')).toBe('page');
    cleanup();
    const hosted = await mount('microcks');
    expect(hosted.container.querySelector('#context-heading')).toBeNull();
    expect(tab('Context')).not.toBeNull();
  });

  it('shows a refusal of a zone of the Context in the shell, in the language of the labels', async () => {
    teamFolder = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'Not yours', reason: 'NotYours', parameters: ['acme'] } });
    const { container } = await mount();
    open('Context');
    await waitFor(() => expect(container.querySelector('#refusal')?.textContent).toBe('Not yours: acme'));
    expect(container.querySelector('#context-heading')).not.toBeNull();
    expect(container.querySelector('.columns')).toBeNull();
  });

  it('opens the Administration from its entry, names the team space it links back to and leaves it when another screen opens', async () => {
    administered = { ...NO_SPACE, manageable: true };
    const { container } = await mount();
    await openAdministration();
    expect(tab('Administration').getAttribute('aria-current')).toBe('page');
    expect(container.querySelector('#admin-heading')?.textContent).toBe('Administration of the AI providers');
    await waitFor(() => expect(container.querySelector('#ai-usage thead th:last-child')?.textContent).toBe('Calls over 30 days'));
    expect(container.querySelectorAll('#ai-providers tbody tr')).toHaveLength(2);
    expect(container.querySelector('.crumbs a')?.textContent).toBe('Back to acme-payments');
    expect(container.querySelector('#waiting-title')).toBeNull();
    open('Overview');
    expect(container.querySelector('#administration')).toBeNull();
  });

  it('opens the Administration from the link of the Context, which the link back returns to, without leaving the address', async () => {
    const { container } = await mount();
    open('Context');
    await waitFor(() => expect(container.querySelector('a[href="#admin"]')).not.toBeNull());
    fireEvent.click(container.querySelector('a[href="#admin"]') as HTMLElement);
    expect(container.querySelector('#admin-heading')).not.toBeNull();
    expect(container.querySelector('#context-heading')).toBeNull();
    expect(window.location.hash).toBe('#overview');
    await waitFor(() => expect(container.querySelector('.crumbs a')).not.toBeNull());
    fireEvent.click(container.querySelector('.crumbs a') as HTMLElement);
    expect(container.querySelector('#context-heading')).not.toBeNull();
    expect(container.querySelector('#administration')).toBeNull();
  });

  it('opens « #admin » on the Administration, alone inside Microcks: across the page, without navigation nor reading what it counts', async () => {
    window.history.replaceState(null, '', '/#admin');
    for (const host of ['', 'microcks']) {
      asked = [];
      const { container } = await mount(host);
      expect(container.querySelector('#admin-heading')).not.toBeNull();
      const alone = host === 'microcks';
      expect(screen.queryByRole('navigation', { name: 'Screens' }) === null).toBe(alone);
      expect(container.querySelector('.foundry')?.classList.contains('without-navigation')).toBe(alone);
      await waitFor(() => expect(container.querySelector('.crumbs a')?.textContent).toBe('Back to acme-payments'));
      const urls = asked.map(call => call.url);
      expect(urls.some(url => url.endsWith('/api/admin/ai-providers'))).toBe(true);
      expect(urls.some(url => /\/api\/(audits|proposals\/open|traffic\/divergences)$/.test(url))).toBe(!alone);
      const identity = within(await screen.findByRole('region', { name: 'ui.admin.identity.title' }));
      expect(identity.queryByText('ui.admin.identity.microcks') !== null).toBe(alone);
      cleanup();
    }
  });

  it('opens « #rights » on the rights of a team space, a tab of the Settings', async () => {
    window.history.replaceState(null, '', '/#rights');
    await mount();
    expect(await screen.findByRole('region', { name: 'ui.rights.title' })).not.toBeNull();
    expect(tab('Settings').getAttribute('aria-current')).toBe('page');
    expect(tab('Rights').getAttribute('aria-current')).toBe('page');
    await waitFor(() => expect(asked.some(call => call.url.endsWith('/api/admin/team-spaces'))).toBe(true));
  });

  it('opens « #admin » for an administrator who belongs to no team space without showing that refusal, nor reading the team folder of a linked proposal', async () => {
    window.history.replaceState(null, '', '/?proposal=prop-9#admin');
    mySpaces = [];
    administered = { ...NO_SPACE, manageable: true };
    teamSpace = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'No team space', reason: 'NoTeamSpace', parameters: [] } });
    asked = [];
    const { container } = await mount();
    await waitFor(() => expect(asked.some(call => call.url.endsWith('/api/admin/ai-providers'))).toBe(true));
    expect(container.querySelector('#admin-heading')).not.toBeNull();
    expect(container.querySelector('#refusal')?.textContent ?? '').toBe('');
    expect(asked.some(call => call.url.endsWith('/api/team-folder'))).toBe(false);
  });

  it('shows the refusal of a non administrator in the shell, in the language of the labels, with the usage still shown', async () => {
    administrator = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'Not yours', reason: 'NotYours', parameters: ['administrators'] } });
    window.history.replaceState(null, '', '/#admin');
    const { container } = await mount();
    await waitFor(() => expect(container.querySelector('#refusal')?.textContent).toBe('Not yours: administrators'));
    expect(container.querySelector('#ai-providers')).toBeNull();
    await waitFor(() => expect(container.querySelector('#ai-usage')).not.toBeNull());
  });

  it('opens the Settings from the navigation, names the team space and reads its zones, and leaves them when another screen opens', async () => {
    const { container } = await mount();
    expect(tab('Settings').getAttribute('aria-current')).toBeNull();
    open('Settings');
    expect(tab('Settings').getAttribute('aria-current')).toBe('page');
    expect(container.querySelector('#settings-title')?.textContent).toBe('Settings');
    await waitFor(() => expect((container.querySelector('#retention-days') as HTMLInputElement).value).toBe('30'));
    expect(container.querySelector('.heading p')?.textContent).toBe('Settings of acme-payments');
    expect((container.querySelector('#microcks-url') as HTMLInputElement).value).toBe('https://microcks.acme.test');
    expect(container.querySelector('#waiting-title')).toBeNull();
    open('Overview');
    expect(container.querySelector('#settings')).toBeNull();
  });

  describe('with a new session', () => {
    const committed: string[] = [];
    const app = (session: () => string) => (
      <Profiler id="app" onRender={() => committed.push(document.querySelector('#refusal')?.textContent ?? '')}>
        <App base="http://foundry" host="" language="en" session={session} />
      </Profiler>
    );
    const shown = async () => {
      committed.length = 0;
      const view = render(app(() => 'first'));
      await act(async () => { await new Promise(resolve => setTimeout(resolve, 0)); });
      return view;
    };
    const renewed = (view: ReturnType<typeof render>) => {
      const before = committed.length;
      view.rerender(app(() => 'second'));
      return committed[before];
    };

    it('drops a refusal of the shell in the very render that uses it', async () => {
      teamFolder = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'Not yours', reason: 'NotYours', parameters: ['acme'] } });
      const view = await shown();
      open('Settings');
      await waitFor(() => expect(view.container.querySelector('#refusal')?.textContent).toBe('Not yours: acme'));
      expect(renewed(view)).toBe('');
    });

    it('drops why a proposal could not be read in the very render that uses it', async () => {
      window.history.replaceState(null, '', '/?proposal=unknown');
      const view = await shown();
      await waitFor(() => expect(view.container.querySelector('#refusal')?.textContent).toBe('Unknown proposal'));
      expect(renewed(view)).toBe('');
    });
  });

  it('opens on the Settings when the link names it standalone, and inside Microcks keeps it one tab of the row', async () => {
    window.history.replaceState(null, '', '/#settings');
    const standalone = await mount();
    expect(standalone.container.querySelector('#settings-title')).not.toBeNull();
    expect(tab('Settings').getAttribute('aria-current')).toBe('page');
    cleanup();
    const hosted = await mount('microcks');
    expect(hosted.container.querySelector('#settings-title')).toBeNull();
    expect(tab('Settings')).not.toBeNull();
  });

  it('shows a refusal of the Settings in the shell, in the language of the labels', async () => {
    teamFolder = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'Not yours', reason: 'NotYours', parameters: ['acme'] } });
    const { container } = await mount();
    open('Settings');
    await waitFor(() => expect(container.querySelector('#refusal')?.textContent).toBe('Not yours: acme'));
    expect(container.querySelector('#settings-title')).not.toBeNull();
  });

  it('opens « Quality » from the navigation, with what it lists counted beside its entry, and leaves them when another screen opens', async () => {
    agentFindings = [{ apiName: 'Payments API', apiVersion: '1.0.0', criterion: 'dry-run', count: 1, places: [] }];
    const { container } = await mount();
    await waitFor(() => expect(tab('Quality').querySelector('.count')?.textContent).toBe('7'));
    expect(tab('Quality').getAttribute('aria-current')).toBeNull();
    open('Quality');
    expect(tab('Quality').getAttribute('aria-current')).toBe('page');
    expect(screen.getByRole('heading', { level: 2, name: 'Quality' })).toBeTruthy();
    await waitFor(() => expect(container.querySelectorAll('#audited-contracts li')).toHaveLength(2));
    await waitFor(() => expect(screen.getByRole('region', { name: 'Payments API 1.0.0' })).toBeTruthy());
    expect(container.querySelector('#waiting-title')).toBeNull();
    open('Overview');
    expect(container.querySelector('#audit')).toBeNull();
  });

  it('leads to « Quality » from the link of the screen it took over', async () => {
    window.history.replaceState(null, '', '/#divergences');
    await mount();
    expect(tab('Quality').getAttribute('aria-current')).toBe('page');
  });

  it('shows no figure beside « Quality » without audit nor divergence, nor when neither can be read', async () => {
    divergences = () => ({ status: 200, body: aDivergenceList({ apis: [] }) });
    audits = () => ({ status: 200, body: anAuditOverview({ ruleset: '', contracts: [] }) });
    await mount();
    expect(tab('Quality').querySelector('.count')).toBeNull();
    cleanup();
    audits = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'Not yours', reason: 'NotYours', parameters: [] } });
    divergences = audits;
    await mount();
    expect(tab('Quality').querySelector('.count')).toBeNull();
  });

  it('opens on « Quality » when the link names it standalone, and inside Microcks keeps it one tab of the row', async () => {
    window.history.replaceState(null, '', '/#audit');
    const standalone = await mount();
    expect(standalone.container.querySelector('#audit')).not.toBeNull();
    expect(tab('Quality').getAttribute('aria-current')).toBe('page');
    cleanup();
    const hosted = await mount('microcks');
    expect(hosted.container.querySelector('#audit')).toBeNull();
    expect(tab('Quality')).not.toBeNull();
  });

  it('updates the figure beside « Quality » when the audit is run again', async () => {
    const { container } = await mount();
    await waitFor(() => expect(tab('Quality').querySelector('.count')?.textContent).toBe('6'));
    open('Quality');
    await waitFor(() => expect(container.querySelectorAll('#audited-contracts li')).toHaveLength(2));
    fireEvent.click(screen.getByRole('button', { name: 'ui.audit.run' }));
    await waitFor(() => expect(tab('Quality').querySelector('.count')?.textContent).toBe('3'));
    expect(asked.some(call => call.method === 'POST' && call.url.endsWith('/api/audits'))).toBe(true);
  });

  it('drops the first reading of the audits when « Quality » read them since', async () => {
    let release!: () => void;
    auditsGate = new Promise<void>(resolve => { release = resolve; });
    let reads = 0;
    audits = () => {
      reads += 1;
      return { status: 200, body: anAuditOverview({ contracts: [{ ...anAuditOverview().contracts[0]!, errors: reads === 1 ? 9 : 1, warnings: 0, types: [{ type: 'design', errors: reads === 1 ? 9 : 1, warnings: 0 }] }] }) };
    };
    const { container } = await mount();
    open('Quality');
    await waitFor(() => expect(tab('Quality').querySelector('.count')?.textContent).toBe('4'));
    await act(async () => { release(); await new Promise(resolve => setTimeout(resolve, 20)); });
    expect(reads).toBe(2);
    expect(container.querySelectorAll('#audited-contracts li')).toHaveLength(1);
    expect(tab('Quality').querySelector('.count')?.textContent).toBe('4');
  });

  it('shows a refusal of « Quality » in the shell, in the language of the labels', async () => {
    audits = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'Not yours', reason: 'NotYours', parameters: ['acme'] } });
    const { container } = await mount();
    open('Quality');
    await waitFor(() => expect(container.querySelector('#refusal')?.textContent).toBe('Not yours: acme'));
    expect(screen.getByRole('heading', { level: 2, name: 'Quality' })).toBeTruthy();
    expect(container.querySelector('#audit')?.getAttribute('aria-busy')).toBeNull();
  });

  it('opens the Sources from the navigation, and the candidates of an API on the Review of the proposal they give', async () => {
    const { container } = await mount();
    open('Sources');
    expect(tab('Sources').getAttribute('aria-current')).toBe('page');
    expect(container.querySelector('#sources h2')?.textContent).toBe('Sources of traffic');
    await waitFor(() => expect(container.querySelector('#traffic-candidates .candidate .count')?.textContent).toBe('4 candidates on 2 operations'));
    expect(container.querySelector('#waiting-title')).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Open the candidates of Order API 1.3' }));
    await waitFor(() => expect(tab('Review').getAttribute('aria-current')).toBe('page'));
    expect(container.querySelector('#sources')).toBeNull();
    expect(asked.find(call => call.method === 'POST' && call.url.endsWith('/api/traffic/candidates'))).toBeDefined();
    await waitFor(() => expect(container.querySelector('#review-heading, .review')).not.toBeNull());
  });

  it('opens the Workflows from the navigation, and the new examples of an Arazzo on the Review of the proposal they give', async () => {
    const { container } = await mount();
    open('Workflows');
    expect(tab('Workflows').getAttribute('aria-current')).toBe('page');
    expect(container.querySelector('#workflows h2')?.textContent).toBe('Arazzo workflows');
    expect(container.querySelector('#waiting-title')).toBeNull();
    fireEvent.click(container.querySelector('#complete-arazzo')!);
    fireEvent.change(container.querySelector('#arazzo-contract')!, { target: { files: [new File(['openapi: 3.0.3'], 'order-api-1.3.yaml')] } });
    fireEvent.change(container.querySelector('#arazzo-document')!, { target: { files: [new File(['arazzo: 1.0.1'], 'place.arazzo.yaml')] } });
    fireEvent.click(container.querySelector('#complete-examples')!);
    await waitFor(() => expect(container.querySelector('#review-arazzo-examples')).not.toBeNull());
    expect(container.querySelector('#workflow-documents tr[data-workflow="place"] .built-from')?.textContent).toBe('Arazzo · place.arazzo.yaml');
    fireEvent.click(container.querySelector('#review-arazzo-examples')!);
    await waitFor(() => expect(tab('Review').getAttribute('aria-current')).toBe('page'));
    expect(container.querySelector('#workflows')).toBeNull();
    await waitFor(() => expect(container.querySelector('#review-heading, .review')).not.toBeNull());
  });

  it('opens on the Workflows when the link names it standalone, and leaves the address alone inside Microcks', async () => {
    window.history.replaceState(null, '', '/#workflows');
    const standalone = await mount();
    expect(standalone.container.querySelector('#workflows')).not.toBeNull();
    expect(tab('Workflows').getAttribute('aria-current')).toBe('page');
    cleanup();
    const hosted = await mount('microcks');
    expect(hosted.container.querySelector('#workflows')).toBeNull();
    expect(tab('Workflows')).not.toBeNull();
  });

  it('opens on the Sources when the link names it standalone, and leaves the address alone inside Microcks', async () => {
    window.history.replaceState(null, '', '/#sources');
    const standalone = await mount();
    expect(standalone.container.querySelector('#sources')).not.toBeNull();
    expect(tab('Sources').getAttribute('aria-current')).toBe('page');
    cleanup();
    const hosted = await mount('microcks');
    expect(hosted.container.querySelector('#sources')).toBeNull();
    expect(window.location.hash).toBe('#sources');
  });

  it('opens on the Overview inside Microcks, its entries one row of tabs', async () => {
    window.history.replaceState(null, '', '/#generate');
    const { container } = await mount('microcks');
    expect(container.querySelector('.foundry')?.classList.contains('standalone')).toBe(false);
    expect(screen.getByRole('navigation', { name: 'Screens' }).classList.contains('grouped')).toBe(false);
    expect(container.querySelector('#waiting-title')).not.toBeNull();
  });

  it('opens the proposal Generate created on the Review, then its coverage on the Overview', async () => {
    const { container } = await mount();
    open('Generate');
    await waitFor(() => expect((container.querySelector('#microcks-api') as HTMLSelectElement).options).toHaveLength(2));
    fireEvent.change(container.querySelector('#microcks-api') as HTMLElement, { target: { value: '0' } });
    await waitFor(() => expect((container.querySelector('#generate') as HTMLButtonElement).disabled).toBe(false));
    fireEvent.click(container.querySelector('#generate') as HTMLElement);
    await waitFor(() => expect(container.querySelector('#review-heading')?.textContent).toBe('Review of the examples'));
    expect(tab('Review').getAttribute('aria-current')).toBe('page');
    expect(container.querySelector('#waiting-title')).toBeNull();
    // The heading can show before the proposal is fetched: wait for that call.
    await waitFor(() => expect(asked.some(call => call.url.endsWith('/api/proposals/prop-9'))).toBe(true));
    expect(asked.filter(call => call.method === 'POST').map(call => call.url)).toEqual(['http://foundry/api/proposals/microcks']);
    open('Overview');
    await waitFor(() => expect(asked.some(call => call.url.endsWith('/api/proposals/prop-9/coverage'))).toBe(true));
  });

  it('opens a review link, ?proposal=<id>#<operation item>, on the Review with that item selected, its coverage on the Overview', async () => {
    window.history.replaceState(null, '', '/?proposal=prop-0042#POST%20%2Fpayments%20201%20created');
    const { container } = await mount();
    expect(container.querySelector('#review-heading')?.textContent).toBe('Review of the examples');
    await waitFor(() => expect(container.querySelector('li.selected')?.id).toBe('POST /payments 201 created'));
    expect(container.querySelectorAll('li.selected')).toHaveLength(1);
    open('Overview');
    await waitFor(() => expect(asked.some(call => call.url.endsWith('/api/proposals/prop-0042/coverage'))).toBe(true));
  });

  it('cannot open the Review without a proposal, and counts what waits for a decision beside it once there is one', async () => {
    await mount();
    open('Generate');
    expect((tab('Review') as HTMLButtonElement).disabled).toBe(true);
    window.history.replaceState(null, '', '/?proposal=prop-0042');
    cleanup();
    const { container: linked } = await mount();
    await waitFor(() => expect(tab('Review').querySelector('.count')?.textContent).toBe('7'));
    expect((tab('Review') as HTMLButtonElement).disabled).toBe(false);
    expect(linked.querySelector('#review-heading')?.textContent).toBe('Review of the examples');
  });

  it('counts what waits for a decision beside the Review as soon as the team space has open proposals', async () => {
    await mount();
    await waitFor(() => expect(tab('Examples').querySelector('.count')?.textContent).toBe('7'));
    open('Generate');
    expect(tab('Review').querySelector('.count')?.textContent).toBe('7');
  });

  it('opens a review link with an undecodable item on the Review, without a chosen item', async () => {
    window.history.replaceState(null, '', '/?proposal=prop-0042#%E0');
    const { container } = await mount();
    expect(container.querySelector('#review-heading')?.textContent).toBe('Review of the examples');
  });

  it('goes back to the Overview, with the refusal visible, when the proposal of a review link is unknown', async () => {
    window.history.replaceState(null, '', '/?proposal=unknown');
    const { container } = await mount();
    await waitFor(() => expect(container.querySelector('#waiting-title')).not.toBeNull());
    expect(container.querySelector('#review-heading')).toBeNull();
    expect(container.querySelector('#refusal')?.textContent).toBe('Unknown proposal');
    open('Generate');
    expect((tab('Review') as HTMLButtonElement).disabled).toBe(true);
  });

  describe('a download link', () => {
    const clickLink = async (container: HTMLElement) => {
      const link = document.createElement('a');
      link.href = 'http://foundry/api/proposals/prop-9/archive';
      link.setAttribute('data-download', '');
      container.querySelector('.foundry')?.appendChild(link);
      const event = new MouseEvent('click', { bubbles: true, cancelable: true });
      await act(async () => {
        link.dispatchEvent(event);
        await new Promise(resolve => setTimeout(resolve, 0));
      });
      return event;
    };
    beforeEach(() => {
      URL.createObjectURL = () => 'blob:zip';
      URL.revokeObjectURL = () => undefined;
    });

    it('is fetched with the bearer of the session instead of navigated to', async () => {
      const { container } = await mount('', () => 'token-of-claire');
      const event = await clickLink(container);
      expect(event.defaultPrevented).toBe(true);
      expect(asked.find(call => call.url.endsWith('/archive'))?.headers).toEqual({ Authorization: 'Bearer token-of-claire' });
    });

    it('is fetched with the session of Microcks inside Microcks', async () => {
      (globalThis as { keycloak?: unknown }).keycloak = { token: 'microcks-token', updateToken: async () => true };
      try {
        const { container } = await mount('microcks');
        const event = await clickLink(container);
        expect(event.defaultPrevented).toBe(true);
        expect(asked.find(call => call.url.endsWith('/archive'))?.headers).toEqual({ Authorization: 'Bearer microcks-token' });
      } finally {
        delete (globalThis as { keycloak?: unknown }).keycloak;
      }
    });

    it('navigates normally without a session', async () => {
      const { container } = await mount();
      const event = await clickLink(container);
      expect(event.defaultPrevented).toBe(false);
      expect(asked.some(call => call.url.endsWith('/archive'))).toBe(false);
    });
  });

  describe('the Preview', () => {
    const review = async () => {
      window.history.replaceState(null, '', '/?proposal=prop-0042');
      return mount();
    };

    it('opens from « Open preview » of the Review, which stays the current entry, and goes back to the Review', async () => {
      const { container } = await review();
      await waitFor(() => expect(container.querySelector('#preview-open')).not.toBeNull());
      fireEvent.click(container.querySelector('#preview-open') as HTMLElement);
      await waitFor(() => expect(container.querySelector('#preview-heading')?.textContent).toBe('Preview before delivery'));
      expect(container.querySelector('#review-heading')).toBeNull();
      expect(tab('Review').getAttribute('aria-current')).toBe('page');
      await waitFor(() => expect(container.querySelector('#preview-files')).not.toBeNull());
      fireEvent.click(container.querySelector('.crumbs .link') as HTMLElement);
      await waitFor(() => expect(container.querySelector('#review-heading')?.textContent).toBe('Review of the examples'));
      expect(container.querySelector('#preview-heading')).toBeNull();
    });

    it('opens from « Open PR » once an example is accepted and the team space reaches a repository, read once', async () => {
      decided = true;
      const { container } = await review();
      await waitFor(() => expect((container.querySelector('#pull-request-open') as HTMLButtonElement).disabled).toBe(false));
      expect(container.querySelector('#pull-request-open')?.textContent).toBe('Open PR on GitHub');
      fireEvent.click(container.querySelector('#pull-request-open') as HTMLElement);
      await waitFor(() => expect(container.querySelector('#preview-heading')).not.toBeNull());
      await waitFor(() => expect((container.querySelector('#preview-pull-request') as HTMLButtonElement).disabled).toBe(false));
      expect(asked.filter(call => call.url.endsWith('/api/team-folder'))).toHaveLength(1);
    });

    it('keeps « Open PR » closed, and says why, while no example is accepted', async () => {
      const { container } = await review();
      await waitFor(() => expect(container.querySelector('#pull-request-unavailable')?.textContent).toBe('Accept an example first'));
      expect((container.querySelector('#pull-request-open') as HTMLButtonElement).disabled).toBe(true);
    });

    it('shows the refusal of the team folder next to « Open PR », in the language of the page', async () => {
      teamFolder = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'Pas à vous', reason: 'NotYours', parameters: ['acme'] } });
      decided = true;
      const { container } = await review();
      await waitFor(() => expect(container.querySelector('#pull-request-unavailable')?.textContent).toBe('Not yours: acme'));
      expect((container.querySelector('#pull-request-open') as HTMLButtonElement).disabled).toBe(true);
    });

    it('opens the pull request of the proposal under review and shows its link', async () => {
      decided = true;
      const { container } = await review();
      await waitFor(() => expect((container.querySelector('#pull-request-open') as HTMLButtonElement).disabled).toBe(false));
      fireEvent.click(container.querySelector('#pull-request-open') as HTMLElement);
      await waitFor(() => expect((container.querySelector('#preview-pull-request') as HTMLButtonElement).disabled).toBe(false));
      fireEvent.click(container.querySelector('#preview-pull-request') as HTMLElement);
      await waitFor(() => expect(container.querySelector('#pull-request-opened a')?.getAttribute('href')).toBe('https://github.com/acme/payments/pull/7'));
      const post = asked.find(call => call.method === 'POST' && call.url.endsWith('/api/proposals/prop-0042/pull-request'));
      expect(post).toBeDefined();
    });
  });

  it('writes the refusal of a generation in the language of the page, on the refusal line', async () => {
    generation = () => ({ status: 403, body: { title: 'Refused', status: 403, detail: 'Pas à vous', reason: 'NotYours', parameters: ['Order API 1.3'] } });
    const { container } = await mount();
    open('Generate');
    await waitFor(() => expect((container.querySelector('#microcks-api') as HTMLSelectElement).options).toHaveLength(2));
    fireEvent.change(container.querySelector('#microcks-api') as HTMLElement, { target: { value: '0' } });
    await waitFor(() => expect((container.querySelector('#generate') as HTMLButtonElement).disabled).toBe(false));
    fireEvent.click(container.querySelector('#generate') as HTMLElement);
    await waitFor(() => expect(container.querySelector('#refusal')?.textContent).toBe('Not yours: Order API 1.3'));
    expect(container.querySelector('#generate-heading')?.closest('div[hidden]')).toBeNull();
  });

  // FR-601, principle 7: a person of a partner company sees their portal alone, and never asks what the workspace reads.
  describe('a person of a partner company', () => {
    const catalogue = { company: 'lumen-bank', name: 'Lumen Bank', apis: [{ name: 'acme-payments', version: '2.3.0', verifiedAt: '2026-12-10T09:00:00Z' }] };
    Object.assign(labels, {
      'ui.partnerPortal.search': 'Search an API, an operation or a field',
      'ui.partnerPortal.title': 'Partner portal', 'ui.partnerPortal.badge': 'Partner · {0}', 'ui.partnerPortal.apis': 'APIs open to {0}',
      'ui.partnerPortal.notFound': 'Page not found', 'ui.partnerPortal.back': 'Back to the partner portal', 'ui.partnerPortal.backToApi': 'Back to {0}'
    });

    it('sees the portal of their company in the top bar and the APIs open to it, nothing of the workspace', async () => {
      partner = () => ({ status: 200, body: catalogue });
      await mount();
      const bar = screen.getByRole('banner');
      expect(within(bar).getByText('Partner portal')).not.toBeNull();
      expect(within(bar).getByText('Partner · Lumen Bank')).not.toBeNull();
      expect(within(screen.getByRole('list', { name: 'APIs open to Lumen Bank' })).getByRole('link', { name: 'acme-payments' })).not.toBeNull();
      expect(screen.queryByRole('navigation', { name: 'Screens' })).toBeNull();
      // The search of the partner's portal is on its page, never that of the workspace in the bar.
      expect(within(bar).queryByRole('search')).toBeNull();
      expect(screen.getByRole('searchbox', { name: 'Search an API, an operation or a field' })).not.toBeNull();
      expect(asked.map(call => new URL(call.url).pathname).sort()).toEqual(['/api/messages', '/api/partner/catalogue']);
    });

    it('opens the page of an API and of one of its operations from their links, says « Page not found » for one not open, and comes back with the logo', async () => {
      partner = () => ({ status: 200, body: catalogue });
      window.history.replaceState(null, '', '/#partners/acme-orders');
      await mount();
      expect(await screen.findByRole('heading', { name: 'Page not found' })).not.toBeNull();
      await act(async () => {
        window.location.hash = '#partners/acme-payments';
        window.dispatchEvent(new HashChangeEvent('hashchange'));
      });
      expect(await screen.findByRole('heading', { name: 'acme-payments' })).not.toBeNull();
      await act(async () => {
        window.location.hash = screen.getByRole('link', { name: 'refunds.create' }).getAttribute('href') ?? '';
        window.dispatchEvent(new HashChangeEvent('hashchange'));
      });
      expect(await screen.findByRole('heading', { name: 'refunds.create' })).not.toBeNull();
      expect(screen.getByRole('link', { name: 'Back to acme-payments' }).getAttribute('href')).toBe('#partners/acme-payments');
      await act(async () => {
        fireEvent.click(screen.getByRole('button', { name: 'API Foundry' }));
        window.dispatchEvent(new HashChangeEvent('hashchange'));
      });
      expect(await screen.findByRole('list', { name: 'APIs open to Lumen Bank' })).not.toBeNull();
    });

    // FR-603, NFR-07: the address of the portal of a company, « #portal/<company> ».
    describe('at the address of a portal', () => {
      Object.assign(labels, {
        'ui.partnerPortal.signIn': 'Sign in with {0}', 'ui.partnerPortal.signIn.refused': 'The sign-in with {0} did not complete. Try again.',
        'ui.partnerPortal.role.administrator': 'role: administrator', 'ui.refusal.NotYours': 'Not yours: {0}'
      });
      const followed = (hash: string) => act(async () => {
        window.location.hash = hash;
        window.dispatchEvent(new HashChangeEvent('hashchange'));
      });

      it('AC-02: a person signed out is offered « Sign in with Lumen Bank », told when it did not complete, and asked for nothing else', async () => {
        portal = company => ({ status: 200, body: { company, name: 'Lumen Bank', signIn: '/bff/partners/lumen-bank/login' } });
        window.history.replaceState(null, '', '/#portal/lumen-bank');
        await mount();
        expect((await screen.findByRole('link', { name: 'Sign in with Lumen Bank' })).getAttribute('href')).toBe('/bff/partners/lumen-bank/login');
        expect(screen.queryByRole('alert')).toBeNull();
        expect(asked.map(call => new URL(call.url).pathname).sort()).toEqual(['/api/messages', '/api/partner/portals/lumen-bank']);
        cleanup();
        window.history.replaceState(null, '', '/?login_error=access_denied#portal/lumen-bank');
        await mount();
        expect((await screen.findByRole('alert')).textContent).toBe('The sign-in with Lumen Bank did not complete. Try again.');
      });

      it('AC-02: Marc, signed in, sees the portal of Lumen Bank with « role: administrator »', async () => {
        portal = company => ({ status: 200, body: { company, name: 'Lumen Bank', signIn: null } });
        partner = () => ({ status: 200, body: { ...catalogue, administrator: true } });
        window.history.replaceState(null, '', '/#portal/lumen-bank');
        await mount();
        expect(await screen.findByRole('list', { name: 'APIs open to Lumen Bank' })).not.toBeNull();
        expect(within(screen.getByRole('banner')).getByText('role: administrator')).not.toBeNull();
      });

      it('AC-03: the address of another company shows the page of one that does not exist, without any name, and « Back to the partner portal » or the logo leads home', async () => {
        partner = () => ({ status: 200, body: { ...catalogue, company: 'norda-bank', name: 'Norda Bank' } });
        portal = () => ({ status: 404, body: { title: 'Refused', status: 404, detail: 'Page introuvable', reason: 'PageNotFound', parameters: [] } });
        await mount();
        await followed('#portal/entreprise-inexistante');
        await screen.findByRole('heading', { name: 'Page not found' });
        const nowhere = document.body.textContent;
        await followed('#portal/lumen-bank');
        await screen.findByRole('heading', { name: 'Page not found' });
        expect(document.body.textContent).toBe(nowhere);
        expect(nowhere).not.toMatch(/lumen|norda/i);
        const card = screen.getByRole('region', { name: 'Page not found' });
        expect(within(card).getByRole('link', { name: 'Back to the partner portal' }).getAttribute('href')).toBe('#partners');
        await act(async () => {
          fireEvent.click(screen.getByRole('button', { name: 'API Foundry' }));
          window.dispatchEvent(new HashChangeEvent('hashchange'));
        });
        expect(await screen.findByRole('list', { name: 'APIs open to Norda Bank' })).not.toBeNull();
        expect(screen.queryByText('role: administrator')).toBeNull();
      });

      it('writes any other refusal as Foundry words it', async () => {
        portal = () => ({ status: 503, body: { title: 'Refused', status: 503, detail: 'Later', reason: 'NotYours', parameters: ['now'] } });
        window.history.replaceState(null, '', '/#portal/lumen-bank');
        await mount();
        expect((await screen.findByRole('alert')).textContent).toBe('Not yours: now');
        expect(screen.queryByRole('heading', { name: 'Page not found' })).toBeNull();
      });
    });

    it('is never asked for inside Microcks nor for the Administration, and shows nothing until Foundry answers', async () => {
      await mount('microcks');
      expect(asked.some(call => call.url.includes('/api/partner/'))).toBe(false);
      window.history.replaceState(null, '', '/#admin');
      cleanup();
      asked = [];
      await mount();
      expect(asked.some(call => call.url.includes('/api/partner/'))).toBe(false);
      cleanup();
      window.history.replaceState(null, '', '/');
      asked = [];
      partner = () => ({ status: 200, body: catalogue });
      const view = render(<App base="http://foundry" host="" language="en" />);
      expect(view.container.childElementCount).toBe(0);
      await act(async () => { await new Promise(resolve => setTimeout(resolve, 0)); });
      expect(view.container.childElementCount).toBe(1);
    });
  });
});
