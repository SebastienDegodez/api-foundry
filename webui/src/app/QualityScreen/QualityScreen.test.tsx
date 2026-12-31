import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { useAgentFindings } from '../../contractScore/ui/useAgentFindings/useAgentFindings';
import { useDivergences } from '../../divergences/ui/useDivergences';
import type { FollowUp } from '../../shared/kernel/foundry';
import { aCorrection, aDivergenceFollowUps, aDivergenceList, anAuditOverview, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { QualityScreen } from './QualityScreen';

const labels = {
  'ui.tab.audit': 'Quality', 'ui.quality.tabs': 'Parts of Quality', 'ui.quality.tab.findings': 'Findings', 'ui.quality.tab.coverage': 'Traffic coverage',
  'ui.quality.traffic.why': '{0}: {1}. {2}', 'ui.quality.traffic.followUp': 'Follow-up: {0}', 'ui.quality.traffic.rule': 'Rule {0} of {1}',
  'ui.quality.traffic.failed': 'The traffic did not answer', 'ui.divergences.unreached': 'Not reached: {0}',
  'ui.divergences.unmatched': 'Unmatched traffic', 'ui.divergences.compare': 'Run comparison now', 'ui.divergence.unread': '{0} calls not read',
  'ui.divergence.finding.required-field-absent': '{0} absent in {1} of {2} calls', 'ui.divergence.finding.header-not-declared': 'header {0} not declared',
  'ui.divergence.finding.status-not-declared': 'status {0} not declared', 'ui.divergence.observed.header-not-declared': 'present in {0} of {1} calls',
  'ui.divergence.impact.non-breaking': '! Non-breaking', 'ui.followUp.pr.on-demand': 'PR on demand', 'ui.followUp.createPr': 'Create the pull request',
  'ui.followUp.ignoreRule': 'Ignore this rule', 'ui.audit.findings': 'Findings', 'ui.audit.contracts': 'Contracts', 'ui.audit.ruleset': 'Ruleset: {0}',
  'ui.audit.type': 'Type', 'ui.audit.type.all': 'All', 'ui.audit.type.security': 'Security', 'ui.audit.type.design': 'Design', 'ui.audit.type.traffic': 'Traffic',
  'ui.audit.type.count': '{0} {1}', 'ui.audit.examine': 'Examine', 'ui.audit.actionOf': '{0}: {1}', 'ui.audit.settled': 'Ignored', 'ui.audit.fix.one': 'Fix 1 finding',
  'ui.audit.type.agents': 'Agents', 'ui.audit.places': 'Where:', 'ui.quality.agents.score': 'See the points', 'ui.quality.agents.criterion': 'Criterion: {0}',
  'ui.quality.agents.failed': 'The agents part could not be read', 'ui.score.improve.more': 'and {0} more', 'ui.score.criterion.described-fields': 'Fields described',
  'ui.score.improve.described-fields.many': 'Describe {0} fields', 'ui.score.why.described-fields': 'The agent knows what to send.',
  'ui.score.criterion.standard-schemas': 'OpenAPI 3.1 or later', 'ui.score.improve.standard-schemas.one': 'Move to OpenAPI 3.1', 'ui.score.why.standard-schemas': 'One dialect.',
  'ui.audit.run': 'Run audit', 'ui.correction.heading': 'Review the changes', 'ui.correction.open': 'Open PR on {0}', 'ui.correction.differencesLink': 'Field-level differences',
  'ui.compatibility.verdict.breaking': 'Breaking', 'ui.back': 'Back', 'ui.preview.crumbs': 'Breadcrumb', 'ui.preview.proposed': 'Proposed'
};

afterEach(cleanup);

function open(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, onScore?: (name: string) => void) {
  const api = fakeFoundryApi({ fieldDivergences: async () => aDivergenceList(), divergenceFollowUps: async () => aDivergenceFollowUps(), ...overrides });
  // As the app does: it reads the divergences for the figure of the navigation, and hands them to the screen.
  const App = () => <QualityScreen api={api} saveFile={() => {}} labels={labels} divergences={useDivergences(api, true, 0)}
    agents={useAgentFindings(api, true)} onScore={onScore} onAudited={() => {}} onRefusal={() => {}} />;
  render(<App />);
  return api;
}

const types = () => screen.findByRole('group', { name: 'Type' });
const line = (name: RegExp) => screen.findByRole('button', { name });
const crumb = (name: string) => within(screen.getByRole('navigation', { name: 'Breadcrumb' })).getByRole('button', { name });
const headerNotDeclared = /^header x-request-id not declared/;

async function examineTheHeader() {
  fireEvent.click(await line(headerNotDeclared));
  fireEvent.click(screen.getByRole('button', { name: 'Examine: header x-request-id not declared' }));
}

describe('QualityScreen', () => {
  it('counts the findings of the audit and the divergences of the traffic together, each type with its own', async () => {
    open();
    await waitFor(async () => expect((await types()).textContent).toBe('All 6Security 1Design 2Traffic 3'));
    expect(screen.getByRole('heading', { level: 2 }).textContent).toBe('Quality');
    const opened = await line(headerNotDeclared);
    fireEvent.click(opened);
    const explanation = within(document.getElementById(opened.getAttribute('aria-controls')!)!);
    for (const text of ['201 · header x-request-id: present in 40 of 40 calls. ! Non-breaking', 'Follow-up: PR on demand', 'Rule header-not-declared of diff.classifier v1']) {
      expect(explanation.getByText(text)).toBeTruthy();
    }
  });

  it('decides about a divergence where it always was, then comes back to its line', async () => {
    const decideDivergence = vi.fn(async (divergence, choice): Promise<FollowUp> => ({
      divergence, choice, treatment: 'ignore', alert: false, pullRequest: 'none', awaitsDecision: false
    }));
    open({ decideDivergence });
    await examineTheHeader();
    expect((screen.getByRole('combobox') as HTMLSelectElement).selectedOptions[0]?.textContent).toBe('201 · header x-request-id');
    fireEvent.click(screen.getByRole('button', { name: 'Ignore this rule' }));
    await waitFor(() => expect(crumb('Quality')).toHaveProperty('disabled', false));
    expect(decideDivergence).toHaveBeenCalledWith(expect.objectContaining({ field: 'x-request-id' }), 'rule-ignored');
    fireEvent.click(crumb('Quality'));
    expect(within(screen.getByRole('region', { name: 'Ignored 1' })).getByRole('button', { name: headerNotDeclared })).toBe(document.activeElement);
    expect((await types()).textContent).toBe('All 5Security 1Design 2Traffic 2');
  });

  it('previews the update of the contract from a divergence, opens its pull request and comes back to the divergence', async () => {
    const openDivergenceContractUpdate = vi.fn(async () => ({ address: 'https://github.com/acme/payments/pull/31', branch: 'foundry/update' }));
    open({ openDivergenceContractUpdate, divergenceContractUpdate: async () => aCorrection({ digest: 'ab12' }) });
    await examineTheHeader();
    fireEvent.click(screen.getByRole('button', { name: 'Create the pull request' }));
    fireEvent.click(await screen.findByRole('button', { name: 'Open PR on GitHub' }));
    await waitFor(() => expect(openDivergenceContractUpdate).toHaveBeenCalledWith(expect.objectContaining({ digest: 'ab12' })));
    fireEvent.click(crumb('Quality'));
    expect(document.activeElement).toBe(screen.getByRole('heading', { name: /POST \/payments/ }));
  });

  it('previews the correction of a contract in place of the screen, and comes back to the contract selected', async () => {
    const openContractCorrection = vi.fn(async () => ({ address: 'https://github.com/acme/payments/pull/21', branch: 'foundry/fix' }));
    open({ openContractCorrection, contractCorrection: async () => aCorrection(), auditOverview: async () => anAuditOverview({ ruleset: 'team v9' }) });
    fireEvent.click(await line(/^Fix 1 finding$/));
    expect(screen.queryByRole('tablist')).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Open PR on GitHub' }));
    await waitFor(() => expect(openContractCorrection).toHaveBeenCalledWith('git:contracts/payments.yaml', '3bf0'));
    fireEvent.click(crumb('Quality'));
    expect(screen.getByText(/Ruleset: team v9$/)).toBeTruthy();
    expect(screen.getByRole('button', { current: true }).textContent).toContain('Payments API 1.0.0');
  });

  it('gives the coverage of the traffic its tab, and finds the filter again on return', async () => {
    const fieldDivergences = vi.fn(async () => aDivergenceList());
    open({ fieldDivergences });
    fireEvent.click(await screen.findByRole('button', { name: 'Traffic 3' }));
    fireEvent.keyDown(screen.getByRole('tab', { name: 'Findings' }), { key: 'ArrowRight' });
    const coverage = within(screen.getByRole('tabpanel', { name: 'Traffic coverage' }));
    expect(coverage.getByRole('region', { name: 'Unmatched traffic' })).toBeTruthy();
    const compare = coverage.getByRole('button', { name: 'Run comparison now' });
    await waitFor(() => expect(compare).toHaveProperty('disabled', false));
    const before = fieldDivergences.mock.calls.length;
    fireEvent.click(compare);
    expect(fieldDivergences).toHaveBeenCalledTimes(before + 1);
    fireEvent.click(screen.getByRole('tab', { name: 'Findings' }));
    expect(within(await types()).getByRole('button', { pressed: true }).textContent).toBe('Traffic 3');
  });

  it('shows the audit when the traffic does not answer, and says so', async () => {
    open({ fieldDivergences: async () => { throw new Error('No answer'); } });
    expect(await screen.findByText('The traffic did not answer')).toBeTruthy();
    expect((await types()).textContent).toBe('All 3Security 1Design 2');
  });

  describe('for the agents', () => {
    const payments = { apiName: 'Payments API', apiVersion: '1.0.0' };
    const agentFindings = async () => [
      { ...payments, criterion: 'described-fields', count: 3, places: ['Payment › status', 'Refund › reason'] },
      { ...payments, criterion: 'standard-schemas', count: 1, places: [] }
    ];

    it('lists what the contracts lack under a type of its own, with why, the places and no points, and leads to the score', async () => {
      const onScore = vi.fn();
      open({ agentFindings }, onScore);
      await waitFor(async () => expect((await types()).textContent).toBe('All 8Security 1Design 2Agents 2Traffic 3'));
      const opened = await line(/^Describe 3 fields/);
      fireEvent.click(opened);
      const explanation = within(document.getElementById(opened.getAttribute('aria-controls')!)!);
      expect(explanation.getAllByRole('listitem').map(place => place.textContent)).toEqual(['Payment › status', 'Refund › reason']);
      for (const text of ['The agent knows what to send.', 'and 1 more', 'Criterion: Fields described']) {
        expect(explanation.getByText(text)).toBeTruthy();
      }
      fireEvent.click(explanation.getByRole('button', { name: 'See the points: Describe 3 fields' }));
      expect(onScore).toHaveBeenCalledWith('Payments API');
    });

    it('offers no score where the page of the API does not exist', async () => {
      open({ agentFindings });
      fireEvent.click(await line(/^Move to OpenAPI 3.1/));
      expect(screen.queryByRole('button', { name: /^See the points/ })).toBeNull();
    });

    it('reads them again once an audit ran, since it may now tell some of them', async () => {
      const reading = vi.fn(agentFindings);
      open({ agentFindings: reading });
      await line(/^Describe 3 fields/);
      const before = reading.mock.calls.length;
      fireEvent.click(screen.getByRole('button', { name: 'Run audit' }));
      await waitFor(() => expect(reading.mock.calls.length).toBeGreaterThan(before));
    });

    it('shows the rest when they cannot be read, and says so', async () => {
      open({ agentFindings: async () => { throw new Error('No answer'); } });
      expect(await screen.findByText('The agents part could not be read')).toBeTruthy();
      expect((await types()).textContent).toBe('All 6Security 1Design 2Traffic 3');
    });
  });

  it('names the sources whose contracts the traffic was not compared with', async () => {
    open({ fieldDivergences: async () => aDivergenceList({ unreached: ['git'] }) });
    expect(await screen.findByText('Not reached: git')).toBeTruthy();
  });
});
