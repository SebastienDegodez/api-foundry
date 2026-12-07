import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { aCorrection, anAuditOverview, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { AuditWithCorrection } from './AuditWithCorrection';

const labels = {
  'ui.tab.audit': 'Audit',
  'ui.audit.title': 'Audit contracts',
  'ui.audit.ruleset': 'Ruleset: {0}',
  'ui.audit.open': 'Open',
  'ui.correction.preview': 'Preview diff and open PR',
  'ui.correction.heading': 'Review the changes',
  'ui.correction.open': 'Open PR on {0}',
  'ui.correction.opened': 'Pull request opened:',
  'ui.back': 'Back',
  'ui.compatibility.verdict.breaking': 'Breaking',
  'ui.correction.differencesLink': 'Field-level differences',
  'ui.differences.heading': 'Differences'
};

afterEach(cleanup);

describe('AuditWithCorrection', () => {
  it('previews the correction in place of the list, opens its pull request and comes back to the contract selected', async () => {
    const openContractCorrection = vi.fn(async () => ({ address: 'https://github.com/acme/payments/pull/21', branch: 'foundry/fix' }));
    const correction = aCorrection({
      compatibility: { algorithm: 'diff.classifier v1', compatibility: 'breaking', currentVersion: '1', suggestedVersion: '2',
        changes: [{ operation: 'POST /payments', part: 'request', location: ['body', 'email'], kind: 'required', value: '', sign: 'added', verdict: 'breaking' }] }
    });
    const api = fakeFoundryApi({ openContractCorrection, contractCorrection: async () => correction });
    const { container } = render(<AuditWithCorrection api={api} saveFile={() => {}} labels={labels} onAudited={() => {}} onRefusal={() => {}} />);
    await waitFor(() => expect((screen.getByText('Preview diff and open PR') as HTMLButtonElement).disabled).toBe(false));
    fireEvent.click(screen.getByText('Preview diff and open PR'));
    expect(container.querySelector('#audit')).toBeNull();
    expect(container.querySelector('#correction')).not.toBeNull();
    fireEvent.click(screen.getByText('Open PR on GitHub'));
    await waitFor(() => expect(container.querySelector('.opened a')?.getAttribute('href')).toBe('https://github.com/acme/payments/pull/21'));
    expect(openContractCorrection).toHaveBeenCalledWith('git:contracts/payments.yaml', '3bf0');
    fireEvent.click(container.querySelector('#differences-link')!);
    expect(container.querySelector('#differences')).not.toBeNull();
    expect(container.querySelector('#correction')).toBeNull();
    fireEvent.click(container.querySelector('#differences nav.crumbs button:nth-child(2)')!);
    expect(container.querySelector('#correction')).not.toBeNull();
    fireEvent.click(container.querySelector('#differences-link')!);
    fireEvent.click(container.querySelector('#differences nav.crumbs button:first-child')!);
    expect(container.querySelector('#audit')).not.toBeNull();
    expect(container.querySelector('#audited-contracts tr.selected')?.textContent).toContain('Payments API 1.0.0');
    expect(container.querySelector('#audited-contracts tr:not(.selected) .action a')?.textContent).toBe('Open');
  });

  it('keeps the audit as it was read when the correction is previewed and Back is pressed', async () => {
    const api = fakeFoundryApi({ auditOverview: async () => anAuditOverview({ ruleset: 'team v9' }) });
    const { container } = render(<AuditWithCorrection api={api} saveFile={() => {}} labels={labels} onAudited={() => {}} onRefusal={() => {}} />);
    await waitFor(() => expect((screen.getByText('Preview diff and open PR') as HTMLButtonElement).disabled).toBe(false));
    fireEvent.click(screen.getByText('Preview diff and open PR'));
    fireEvent.click(screen.getAllByText('Back')[0]!);
    expect(container.querySelector('#ruleset')?.textContent).toBe('Ruleset: team v9');
    expect(container.querySelectorAll('#audited-contracts tbody tr')).toHaveLength(2);
    expect((screen.getByText('Preview diff and open PR') as HTMLButtonElement).disabled).toBe(false);
  });
});
