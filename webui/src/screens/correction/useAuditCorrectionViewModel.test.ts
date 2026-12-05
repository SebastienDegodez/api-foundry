import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type CorrectionPreview, type OpenedPullRequest } from '../../ports/FoundryApi';
import { aCorrection, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useAuditCorrectionViewModel, type AuditCorrectionViewModelInput } from './useAuditCorrectionViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.tab.audit': 'Audit',
  'ui.correction.open': 'Open PR on {0}',
  'ui.correction.line': 'line {0}',
  'ui.correction.change.audit.references': 'now {0}',
  'ui.correction.reason.rule-not-corrected': 'not fixed',
  'ui.correction.microcksOnly': 'Microcks only',
  'ui.correction.notDeliverable': 'Not deliverable',
  'ui.correction.check.openapi-valid': 'OpenAPI still valid',
  'ui.preview.outcome.passed': 'Passed',
  'ui.preview.outcome.failed': 'Failed',
  'ui.audit.rule.audit.references': 'Unresolved reference {0}',
  'ui.audit.rule.audit.examples': 'Missing examples',
  'ui.compatibility.verdict.breaking': 'Breaking',
  'ui.compatibility.verdict.risky': 'Risky',
  'ui.compatibility.verdict.compatible': 'Compatible',
  'ui.compatibility.verdict.unavailable': 'Not classified',
  'ui.compatibility.alert.breaking': 'Breaks consumers.',
  'ui.compatibility.alert.risky': 'Check clients.',
  'ui.compatibility.version': 'version {0} → {1}',
  'ui.compatibility.unavailable': 'Cannot compare',
  'ui.compatibility.change.enum-value.removed': '{0} removed from {1}',
  'ui.compatibility.response': 'response {0}',
  'ui.refusal.ContractCorrectionOutdated': 'Outdated: {0}',
  'ui.refusal.Other': 'Autre : {0}'
};

const opened: OpenedPullRequest = { address: 'https://github.com/acme/payments/pull/21', branch: 'foundry/fix' };
const paid = { operation: 'GET /payments/{id}', part: '200', location: ['body', 'status'], kind: 'enum-value', value: 'PAID', sign: 'removed', verdict: 'breaking' };

// A promise the test settles when it wants.
function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(preview: CorrectionPreview = aCorrection(), overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<AuditCorrectionViewModelInput> = {}) {
  const onBack = vi.fn();
  const saveFile = vi.fn();
  const api = fakeFoundryApi(overrides);
  const hook = renderHook((props: Partial<AuditCorrectionViewModelInput>) =>
    useAuditCorrectionViewModel({ api, labels, preview, onBack, saveFile, ...input, ...props }), { initialProps: {} });
  return { ...hook, api, onBack, saveFile };
}

describe('useAuditCorrectionViewModel', () => {
  it('writes the corrected contract as the pull request it would open, zone by zone', () => {
    const vm = setup(aCorrection({
      corrections: [
        { rule: 'audit.references', citation: 'audit.references v1', arguments: ['#/a'], site: 'POST /payments', line: 24, places: 1, outcome: 'corrected', correction: '#/b' },
        { rule: 'audit.examples', citation: 'audit.examples v1', arguments: [], site: 'GET /refunds', line: 0, places: 1, outcome: 'rule-not-corrected', correction: '' }],
      compatibility: { algorithm: 'diff.classifier v1', compatibility: 'risky', currentVersion: '1.0.0', suggestedVersion: '1.1.0', changes: [paid] }
    })).result.current;
    expect(vm.crumb).toBe('Audit');
    expect(vm.deliverable).toBe(true);
    expect(vm.pullRequest).toEqual({ text: 'Open PR on GitHub', disabled: false, open: expect.any(Function) });
    expect(vm.chips).toEqual({ proposedBy: 'audit.references v1 · diff.classifier v1',
      target: { repository: 'acme/payments', base: 'main', branch: 'foundry/fix-payments-api' } });
    expect(vm.alert).toEqual({ className: 'alert risky', role: 'status', strong: '! Risky · version 1.0.0 → 1.1.0', text: 'Check clients.' });
    expect(vm.notDeliverable).toBeNull();
    expect(vm.file).toEqual({ path: 'contracts/payments.yaml', added: '+1', removed: '−1', verdict: 'risky', verdictText: 'Risky · version 1.0.0 → 1.1.0', differencesLink: true });
    expect(vm.diff).toEqual({ path: 'contracts/payments.yaml', hunks: [{ key: '0', header: '@@ -1,2 +1,2 @@', lines: [
      { key: '0', kind: 'unchanged', text: '  paths:' },
      { key: '1', kind: 'removed', text: "-     $ref: '#/components/schemas/Paymant'" },
      { key: '2', kind: 'added', text: "+     $ref: '#/components/schemas/Payment'" }] }] });
    expect(vm.reasons).toEqual([
      { key: '0', left: false, message: 'Unresolved reference #/a', where: '· POST /payments · line 24', outcome: '✓ now #/b' },
      { key: '1', left: true, message: 'Missing examples', where: '· GET /refunds', outcome: '! not fixed' }]);
    expect(vm.compatibility).toEqual({ algorithm: 'diff.classifier v1', verdict: 'risky', text: 'Risky · version 1.0.0 → 1.1.0', none: false,
      changes: [{ key: '0', verdict: 'breaking', message: 'PAID removed from status', where: '· GET /payments/{id} · response 200', outcome: '✕ Breaking' }] });
    expect(vm.text).toEqual({ title: 'foundry: fix the findings of Payments API 1.0.0', body: 'Fixes one finding.' });
    expect(vm.checks).toEqual([{ check: 'openapi-valid', outcome: 'passed', name: 'OpenAPI still valid', findings: [], outcomeText: '✓ Passed' }]);
  });

  it('says nothing changes for the consumers of a compatible correction, and nothing when it could not compare', () => {
    expect(setup().result.current.compatibility).toMatchObject({ verdict: 'compatible', changes: [], none: true });
    expect(setup().result.current.alert).toBeNull();
    expect(setup().result.current.file.differencesLink).toBe(false);
    const unavailable = setup(aCorrection({ compatibility: { algorithm: 'diff.classifier v1', compatibility: 'unavailable', currentVersion: '', suggestedVersion: '', changes: [] } })).result.current;
    expect(unavailable.compatibility.none).toBe(false);
    expect(unavailable.alert).toEqual({ className: 'alert risky', role: 'status', strong: '! Not classified', text: 'Cannot compare' });
    const breaking = setup(aCorrection({ compatibility: { algorithm: 'diff.classifier v1', compatibility: 'breaking', currentVersion: '1.0.0', suggestedVersion: '2.0.0', changes: [paid] } })).result.current;
    expect(breaking.alert).toEqual({ className: 'alert breaking', role: 'alert', strong: '✕ Breaking · version 1.0.0 → 2.0.0', text: 'Breaks consumers.' });
  });

  it('offers a contract read in Microcks for download only, with no repository to open onto', () => {
    const vm = setup(aCorrection({ source: 'microcks', deliverable: false, target: { forge: '', repository: '', base: '' }, branch: '' })).result.current;
    expect(vm.pullRequest).toBeNull();
    expect(vm.deliverable).toBe(false);
    expect(vm.chips.target).toBeNull();
    expect(vm.notDeliverable).toBe('Microcks only');
    expect(setup(aCorrection({ deliverable: false })).result.current.notDeliverable).toBe('Not deliverable');
    expect(setup(aCorrection({ target: { forge: '', repository: '', base: '' }, branch: '', deliverable: false })).result.current.chips.target).toBeNull();
  });

  it('leaves out the branch before there is one, names a crumb of another screen and the forge of the repository', () => {
    const vm = setup(aCorrection({ branch: '', target: { forge: 'azure-devops', repository: 'contoso/Payments/order-api', base: 'develop' } }), {}, { crumb: 'Traffic' }).result.current;
    expect(vm.chips.target).toEqual({ repository: 'contoso/Payments/order-api', base: 'develop', branch: null });
    expect(vm.crumb).toBe('Traffic');
    expect(vm.pullRequest?.text).toBe('Open PR on Azure DevOps');
  });

  it('shows what each check found, and does not offer the pull request while a check fails', () => {
    const vm = setup(aCorrection({ checks: { deliverable: false, checks: [
      { check: 'openapi-valid', outcome: 'failed', findings: [{ reason: 'Invalid', path: 'a.yaml', detail: 'bad' }] }] } })).result.current;
    expect(vm.checks).toEqual([{ check: 'openapi-valid', outcome: 'failed', name: 'OpenAPI still valid', findings: ['a.yaml · bad'], outcomeText: '✕ Failed' }]);
    expect(vm.pullRequest?.disabled).toBe(true);
  });

  it('opens the pull request of the patch previewed, shows its link and offers it only once', async () => {
    const asked = deferred<OpenedPullRequest>();
    const openContractCorrection = vi.fn(() => asked.promise);
    const hook = setup(aCorrection({ contract: 'git:contracts/payments.yaml', digest: '3bf0' }), { openContractCorrection });
    act(() => { hook.result.current.pullRequest?.open(); hook.result.current.pullRequest?.open(); });
    expect(openContractCorrection).toHaveBeenCalledTimes(1);
    expect(openContractCorrection).toHaveBeenCalledWith('git:contracts/payments.yaml', '3bf0');
    expect(hook.result.current.pullRequest?.disabled).toBe(true);
    expect(hook.result.current.opened).toBeNull();
    await act(async () => asked.resolve(opened));
    expect(hook.result.current.opened).toEqual({ address: opened.address });
    expect(hook.result.current.pullRequest?.disabled).toBe(true);
    act(() => hook.result.current.pullRequest?.open());
    expect(openContractCorrection).toHaveBeenCalledTimes(1);
    expect(hook.result.current.refused).toBeNull();
  });

  it('keeps Back and the differences out of reach while the pull request opens, and always shows its answer', async () => {
    const asked = deferred<OpenedPullRequest>();
    const preview = aCorrection({ compatibility: { algorithm: 'diff.classifier v1', compatibility: 'breaking', currentVersion: '1', suggestedVersion: '2', changes: [paid] } });
    const hook = setup(preview, { openContractCorrection: () => asked.promise });
    act(() => hook.result.current.pullRequest?.open());
    expect(hook.result.current.leaving.disabled).toBe(true);
    act(() => { hook.result.current.back(); hook.result.current.showDifferences(); });
    expect(hook.onBack).not.toHaveBeenCalled();
    expect(hook.result.current.differences).toBe(false);
    await act(async () => asked.resolve(opened));
    expect(hook.result.current.opened).toEqual({ address: opened.address });
    expect(hook.result.current.leaving.disabled).toBe(false);
    act(() => hook.result.current.back());
    expect(hook.onBack).toHaveBeenCalledTimes(1);
  });

  it('shows the refusal of the pull request in the language of the person and lets it be opened again', async () => {
    const hook = setup(aCorrection(), { openContractCorrection: async () => { throw new FoundryRefusal('Outdated', 'ContractCorrectionOutdated', ['payments.yaml']); } });
    act(() => hook.result.current.pullRequest?.open());
    await waitFor(() => expect(hook.result.current.refused).toBe('Outdated: payments.yaml'));
    expect(hook.result.current.pullRequest?.disabled).toBe(false);
    expect(hook.result.current.opened).toBeNull();
    expect(hook.result.current.leaving.disabled).toBe(false);
    hook.api.openContractCorrection = async () => opened;
    act(() => hook.result.current.pullRequest?.open());
    await waitFor(() => expect(hook.result.current.opened).not.toBeNull());
    expect(hook.result.current.refused).toBeNull();
  });

  it('opens the pull request the screen that reuses it asks for, with the preview it shows', async () => {
    const preview = aCorrection({ contract: 'traffic:payments', digest: 'abcd' });
    const openPullRequest = vi.fn(async () => opened);
    const openContractCorrection = vi.fn(async () => opened);
    const hook = setup(preview, { openContractCorrection }, { openPullRequest });
    act(() => hook.result.current.pullRequest?.open());
    await waitFor(() => expect(hook.result.current.opened).not.toBeNull());
    expect(openPullRequest).toHaveBeenCalledWith(preview);
    expect(openContractCorrection).not.toHaveBeenCalled();
  });

  it('does not open anything for a contract read in Microcks', () => {
    const openContractCorrection = vi.fn(async () => opened);
    const hook = setup(aCorrection({ deliverable: false }), { openContractCorrection });
    expect(hook.result.current.pullRequest).toBeNull();
    expect(openContractCorrection).not.toHaveBeenCalled();
  });

  it('ignores the answer of a pull request once the screen is gone', async () => {
    const asked = deferred<OpenedPullRequest>();
    const hook = setup(aCorrection(), { openContractCorrection: () => asked.promise });
    act(() => hook.result.current.pullRequest?.open());
    hook.unmount();
    await act(async () => asked.resolve(opened));
    const refused = setup(aCorrection(), { openContractCorrection: () => asked.promise });
    act(() => refused.result.current.pullRequest?.open());
    refused.unmount();
    await act(async () => asked.reject(new Error('late')));
  });

  it('downloads the corrected contract under its own file name', () => {
    const hook = setup(aCorrection({ revised: 'openapi: 3.0.3\n', path: 'contracts/order/openapi.yaml' }));
    hook.result.current.download();
    expect(hook.saveFile).toHaveBeenCalledWith('openapi: 3.0.3\n', 'openapi.yaml', 'application/yaml');
  });

  it('opens the field-level differences and comes back to the preview', () => {
    const preview = aCorrection({ compatibility: { algorithm: 'diff.classifier v1', compatibility: 'breaking', currentVersion: '1', suggestedVersion: '2', changes: [paid] } });
    const hook = setup(preview);
    act(() => hook.result.current.showDifferences());
    expect(hook.result.current.differences).toBe(true);
    act(() => hook.result.current.closeDifferences());
    expect(hook.result.current.differences).toBe(false);
  });

  it('goes back to the screen it came from', () => {
    const hook = setup();
    hook.result.current.back();
    expect(hook.onBack).toHaveBeenCalledTimes(1);
  });
});
