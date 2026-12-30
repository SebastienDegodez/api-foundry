import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type AuditFinding } from '../../shared/kernel/foundry';
import { aContractAudit, aCorrection, anAuditOverview, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import type { OtherFinding } from '../application/otherFindings';
import { AuditScreen, type AuditScreenProps } from './AuditScreen';

const labels = {
  'ui.audit.findings': 'Findings', 'ui.audit.type.traffic': 'Traffic', 'ui.audit.infos.one': '1 info', 'ui.audit.level.info': 'Info',
  'ui.audit.examine': 'Examine', 'ui.audit.examineOf': 'Examine: {0}', 'ui.audit.settled': 'Ignored', 'ui.audit.unaudited': 'Not audited yet',
  'ui.audit.sarif.auditOnly': 'The audit only', 'ui.audit.run': 'Run audit', 'ui.audit.running': 'Auditing…',
  'ui.audit.ruleset': 'Ruleset: {0}', 'ui.audit.disabledList': 'Disabled: {0}', 'ui.audit.contracts': 'Audited contracts',
  'ui.audit.none': 'No contract audited yet', 'ui.audit.unreached.git': 'The repository did not answer', 'ui.audit.unreadable': 'Not readable: {0}',
  'ui.audit.type': 'Type of finding', 'ui.audit.type.all': 'All', 'ui.audit.type.security': 'Security', 'ui.audit.type.design': 'Design',
  'ui.audit.type.count': '{0} {1}', 'ui.audit.shown': '{0}, {1}', 'ui.audit.contracts.one': '1 contract', 'ui.audit.contracts.many': '{0} contracts',
  'ui.audit.found.none': 'No finding', 'ui.audit.found.one': '1 finding', 'ui.audit.found.many': '{0} findings',
  'ui.audit.errors.one': '1 error', 'ui.audit.errors.many': '{0} errors', 'ui.audit.warnings.one': '1 warning', 'ui.audit.warnings.many': '{0} warnings',
  'ui.audit.level.error': 'Error', 'ui.audit.level.warning': 'Warning', 'ui.audit.back': 'All audited contracts', 'ui.audit.places': 'Where:',
  'ui.audit.citation': 'Rule {0}', 'ui.audit.fix.one': 'Fix 1 finding', 'ui.audit.sarif': 'Download SARIF', 'ui.audit.where.operations': '{0} operations',
  'ui.audit.clean': 'This contract follows every rule', 'ui.audit.rule.audit.references': 'Unresolved reference {0}',
  'ui.audit.why.audit.references': 'The schema does not exist.', 'ui.audit.rule.security.rate-limits': 'No 429 response',
  'ui.audit.why.security.rate-limits': 'It should say how it throttles.', 'ui.refusal.NotYours': 'Not yours: {0}'
};

const rateLimits: AuditFinding = {
  rule: 'security.rate-limits', version: 1, citation: 'security.rate-limits v1', family: 'security', type: 'security', level: 'warning', arguments: [],
  places: [{ site: 'POST /payments', kind: 'operation', line: 24 }, { site: 'POST /refunds', kind: 'operation', line: 63 }]
};
const both = async (key: string) => aContractAudit(key.startsWith('git') ? { key, apiName: 'Refunds API', apiVersion: '2.0.0', findings: [] }
  : { key, findings: [...aContractAudit().findings, rateLimits] });

function open(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<AuditScreenProps> = {}) {
  render(<AuditScreen api={fakeFoundryApi({ contractAudit: both, ...overrides })} labels={labels} onAudited={() => {}} onRefusal={() => {}}
    renderCorrection={(_preview, onBack) => <button type="button" onClick={onBack}>Back from the correction</button>}
    renderExamination={(key, onBack) => <button type="button" onClick={onBack}>{`Back from ${key}`}</button>} renderFrame={findings => findings} {...input} />);
}

const contracts = () => screen.getByRole('region', { name: 'Audited contracts' });
const contract = (name = 'Payments API 1.0.0') => screen.findByRole('region', { name });
const finding = (name: RegExp) => screen.getByRole('button', { name });

afterEach(cleanup);

describe('AuditScreen', () => {
  it('reads the findings of a contract under a heading for each type, with their number', async () => {
    open();
    const shown = within(await contract());
    expect(shown.getAllByRole('heading').map(heading => [heading.tagName, heading.textContent])).toEqual([
      ['H3', 'Payments API 1.0.0'], ['H4', 'Security 1'], ['H4', 'Design 1']]);
    expect(within(shown.getByRole('region', { name: 'Security 1' })).getByRole('button', { name: /No 429 response.*2 operations.*Warning/ })).toBeTruthy();
    expect(within(shown.getByRole('region', { name: 'Design 1' })).getByRole('button', { name: /Unresolved reference.*POST \/payments.*Error/ })).toBeTruthy();
  });

  it('keeps one type: a pressed button that names its number, the contracts that have some, and what is left, announced', async () => {
    open();
    await contract();
    const types = within(screen.getByRole('group', { name: 'Type of finding' }));
    expect(types.getAllByRole('button').map(type => [type.textContent, type.getAttribute('aria-pressed')])).toEqual([
      ['All 3', 'true'], ['Security 1', 'false'], ['Design 2', 'false']]);
    expect(within(contracts()).getAllByRole('button')).toHaveLength(2);
    fireEvent.click(types.getByRole('button', { name: 'Security 1' }));
    expect(types.getByRole('button', { pressed: true }).textContent).toBe('Security 1');
    expect(within(contracts()).getAllByRole('button').map(button => button.textContent)).toEqual(['Payments API 1.0.01 warningSecurity 1']);
    expect(screen.getAllByRole('status').map(status => status.textContent)).toContain('1 contract, 1 finding');
    expect(screen.queryByRole('heading', { name: 'Design 1' })).toBeNull();
  });

  it('opens a finding in place: why it matters, each of its places, the rule with its version', async () => {
    open();
    await contract();
    const line = finding(/No 429 response/);
    expect(line.getAttribute('aria-expanded')).toBe('false');
    fireEvent.click(line);
    expect(line.getAttribute('aria-expanded')).toBe('true');
    const explanation = document.getElementById(line.getAttribute('aria-controls')!)!;
    expect(explanation.hidden).toBe(false);
    expect(within(explanation).getByText('It should say how it throttles.')).toBeTruthy();
    expect(within(explanation).getAllByRole('listitem').map(place => place.textContent)).toEqual(['POST /payments', 'POST /refunds']);
    expect(within(explanation).getByText('Rule security.rate-limits v1')).toBeTruthy();
    fireEvent.click(line);
    expect(explanation.hidden).toBe(true);
  });

  it('offers the fix Foundry knows, previews it, and gives the focus back to it on return', async () => {
    open();
    fireEvent.click(await screen.findByRole('button', { name: 'Fix 1 finding' }));
    fireEvent.click(screen.getByRole('button', { name: 'Back from the correction' }));
    expect(document.activeElement).toBe(screen.getByRole('button', { name: 'Fix 1 finding' }));
  });

  it('shows no button when nothing can be fixed, and says why when the contract is not to be changed', async () => {
    open({ contractCorrection: async () => aCorrection({ corrected: 0 }) });
    await contract();
    expect(screen.queryByRole('button', { name: /^Fix/ })).toBeNull();
    cleanup();
    open({ contractCorrection: async () => { throw new FoundryRefusal('No', 'NotYours', ['Payments']); } });
    expect(await screen.findByText('Not yours: Payments')).toBeTruthy();
    expect(screen.queryByRole('button', { name: /^Fix/ })).toBeNull();
  });

  it('downloads the report of the whole contract, whatever the filter', async () => {
    open();
    await contract();
    const address = screen.getByRole('link', { name: 'Download SARIF' }).getAttribute('href');
    fireEvent.click(screen.getByRole('button', { name: 'Security 1' }));
    expect(screen.getByRole('link', { name: 'Download SARIF' }).getAttribute('href')).toBe(address);
    expect(address).toMatch(/\/api\/audits\/sarif\?contract=/);
  });

  it('moves the focus to the contract opened, and back to its line', async () => {
    open();
    await contract();
    fireEvent.click(within(contracts()).getByRole('button', { name: /Refunds API/ }));
    const shown = within(await contract('Refunds API 2.0.0'));
    await waitFor(() => expect(document.activeElement).toBe(shown.getByRole('heading', { name: 'Refunds API 2.0.0' })));
    expect(shown.getByText('This contract follows every rule')).toBeTruthy();
    const line = within(contracts()).getByRole('button', { current: true });
    expect(line.textContent).toContain('Refunds API 2.0.0No finding');
    fireEvent.click(shown.getByRole('button', { name: 'All audited contracts' }));
    expect(document.activeElement).toBe(line);
  });

  describe('with the findings of the traffic', () => {
    const email: OtherFinding = {
      key: 'd-email', apiName: 'Payments API', apiVersion: '1.0.0', level: 'error', message: 'email absent in 37 calls', where: 'POST /payments',
      why: 'The contract requires it.', notes: ['Follow-up: alert'], rule: 'Rule required-field-absent', settled: false
    };
    const header: OtherFinding = { ...email, key: 'd-header', level: 'info', message: 'header not declared' };
    const traffic = (...findings: OtherFinding[]) => ({ others: [{ type: 'traffic', findings }] });

    it('reads them as one more type of the contract, counted with the others, and says the report leaves them out', async () => {
      open({}, traffic(email, header));
      const shown = within(await contract());
      expect(screen.getByRole('group', { name: 'Type of finding' }).textContent).toBe('All 5Security 1Design 2Traffic 2');
      expect(within(contracts()).getByRole('button', { name: /Payments/ }).textContent).toBe('Payments API 1.0.02 errors · 2 warnings · 1 infoSecurity 1 · Design 2 · Traffic 2');
      expect(within(shown.getByRole('region', { name: 'Traffic 2' })).getAllByRole('button', { expanded: false })).toHaveLength(2);
      expect(shown.getByText('The audit only')).toBeTruthy();
      const line = finding(/^email absent.*POST \/payments.*Error$/);
      fireEvent.click(line);
      const explanation = within(document.getElementById(line.getAttribute('aria-controls')!)!);
      for (const text of ['The contract requires it.', 'Follow-up: alert', 'Rule required-field-absent']) {
        expect(explanation.getByText(text)).toBeTruthy();
      }
    });

    it('opens the screen that decides about one, and gives the focus back to its line', async () => {
      open({}, traffic(email, header));
      await contract();
      fireEvent.click(finding(/^header not declared/));
      fireEvent.click(screen.getByRole('button', { name: 'Examine: header not declared' }));
      expect(screen.queryByRole('region', { name: 'Findings' })).toBeNull();
      fireEvent.click(screen.getByRole('button', { name: 'Back from d-header' }));
      expect(document.activeElement).toBe(finding(/^header not declared/));
    });

    it('keeps the ones the team ignores apart, uncounted, still to be examined', async () => {
      open({}, traffic(email, { ...header, settled: true }));
      const shown = within(await contract());
      expect(screen.getByRole('group', { name: 'Type of finding' }).textContent).toBe('All 4Security 1Design 2Traffic 1');
      expect(within(shown.getByRole('region', { name: 'Ignored 1' })).getByRole('button', { name: /^header not declared/ })).toBeTruthy();
      fireEvent.click(screen.getByRole('button', { name: 'Security 1' }));
      expect(shown.queryByRole('region', { name: 'Ignored 1' })).toBeNull();
    });

    it('shows them without any audit, with no report to download, and the audit that failed leaves them', async () => {
      const failing = { auditOverview: async () => { throw new FoundryRefusal('No answer', undefined); } };
      open(failing, traffic(email));
      const shown = within(await contract());
      expect(shown.getByText('Not audited yet')).toBeTruthy();
      expect(shown.getByRole('region', { name: 'Traffic 1' })).toBeTruthy();
      expect(shown.queryByRole('link')).toBeNull();
    });

    it('says what could not be read of them, the audit still shown', async () => {
      open({}, { others: [], notices: ['The traffic did not answer'] });
      expect(within(await contract()).getByRole('region', { name: 'Security 1' })).toBeTruthy();
      expect(screen.getByText('The traffic did not answer')).toBeTruthy();
    });
  });

  it('runs the audit, and says what it could not reach or read', async () => {
    const runAudit = vi.fn(async () => anAuditOverview({ unreached: ['git'], unreadable: ['bad.yaml'], disabledRules: ['audit.naming v1'] }));
    open({ runAudit });
    await contract();
    fireEvent.click(screen.getByRole('button', { name: 'Run audit' }));
    expect(await screen.findByText('The repository did not answer')).toBeTruthy();
    expect(screen.getByText('Not readable: bad.yaml')).toBeTruthy();
    expect(screen.getByText('Disabled: audit.naming v1')).toBeTruthy();
    expect(runAudit).toHaveBeenCalledTimes(1);
  });

  it('is busy while it reads, then says no contract was audited, without a filter', async () => {
    open({ auditOverview: async () => anAuditOverview({ ruleset: '', contracts: [], types: [] }) });
    expect(screen.getByRole('region', { name: 'Findings' }).getAttribute('aria-busy')).toBe('true');
    expect(screen.queryByText('No contract audited yet')).toBeNull();
    expect(await screen.findByText('No contract audited yet')).toBeTruthy();
    expect(screen.getByRole('region', { name: 'Findings' }).getAttribute('aria-busy')).toBeNull();
    expect(screen.queryByRole('group', { name: 'Type of finding' })).toBeNull();
  });
});
