import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type AuditOverview, type ContractAudit, type CorrectionPreview } from '../../shared/kernel/foundry';
import { aContractAudit, aCorrection, anAuditOverview, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useAuditViewModel, type AuditViewModelInput } from './useAuditViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.audit.ruleset': 'Ruleset: {0}',
  'ui.audit.run': 'Run audit',
  'ui.audit.running': 'Auditing…',
  'ui.audit.disabledList': 'Disabled: {0}',
  'ui.audit.unreached.microcks': 'Microcks did not answer',
  'ui.audit.unreadable': 'Not audited: {0}',
  'ui.audit.source.kind.microcks': 'Microcks',
  'ui.audit.source.kind.git': 'git',
  'ui.audit.role.primary': 'primary',
  'ui.audit.lastAudit': 'Last audit: {0}',
  'ui.audit.citation': 'Rule {0}',
  'ui.audit.type.all': 'All',
  'ui.audit.type.security': 'Security',
  'ui.audit.type.design': 'Design',
  'ui.audit.type.count': '{0} {1}',
  'ui.audit.errors.one': '1 error',
  'ui.audit.warnings.many': '{0} warnings',
  'ui.audit.warnings.one': '1 warning',
  'ui.audit.found.many': '{0} findings',
  'ui.audit.found.one': '1 finding',
  'ui.audit.contracts.one': '1 contract',
  'ui.audit.contracts.many': '{0} contracts',
  'ui.audit.shown': '{0}, {1}',
  'ui.audit.fix.one': 'Fix 1 finding',
  'ui.audit.fix.many': 'Fix {0} findings',
  'ui.audit.where.operations': '{0} operations',
  'ui.audit.clean': 'No finding: {0}',
  'ui.audit.level.error': 'Error',
  'ui.audit.rule.audit.references': 'Unresolved reference {0}',
  'ui.audit.why.audit.references': 'The schema does not exist.',
  'ui.audit.today': 'today {0}',
  'ui.refusal.NotYours': 'Not yours: {0}'
};

const payments = 'microcks:Payments API-1.0.0.yaml';
const refunds = 'git:contracts/refunds.yaml';

// A promise the test settles when it wants, to make an answer arrive late or out of order.
function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<AuditViewModelInput> = {}) {
  const onAudited = vi.fn();
  const onRefusal = vi.fn();
  const api = fakeFoundryApi(overrides);
  const hook = renderHook((props: Partial<AuditViewModelInput>) => useAuditViewModel({ api, labels, onAudited, onRefusal, ...input, ...props }), { initialProps: {} });
  return { ...hook, api, onAudited, onRefusal };
}

const ready = (hook: ReturnType<typeof setup>) => waitFor(() => expect(hook.result.current.contract?.fix).toBeTruthy());
const row = (hook: ReturnType<typeof setup>, key: string) => hook.result.current.contracts.find(contract => contract.key === key)!;

describe('useAuditViewModel', () => {
  it('reads the audits, then the findings and the correction of the first contract', async () => {
    const hook = setup({
      auditOverview: async () => anAuditOverview({
        disabledRules: ['audit.naming v1'], unreached: ['microcks'], unreadable: ['bad.yaml', 'worse.yaml'],
        contracts: [{ ...anAuditOverview().contracts[0]!, auditedAt: new Date().toISOString() }, anAuditOverview().contracts[1]!]
      })
    });
    expect(hook.result.current.status).toBe('loading');
    expect(hook.result.current.run.disabled).toBe(true);
    await ready(hook);
    const vm = hook.result.current;
    expect(vm.status).toBe('ready');
    expect(vm.ruleset).toBe('Ruleset: acme-payments v2');
    expect(vm.disabled).toBe('Disabled: audit.naming v1');
    expect(vm.lastAudit).toMatch(/^Last audit: today \d\d:\d\d$/);
    expect(vm.unreached).toEqual([{ key: 'microcks', text: 'Microcks did not answer' }]);
    expect(vm.unreadable).toBe('Not audited: bad.yaml, worse.yaml');
    expect(vm.run).toMatchObject({ text: 'Run audit', disabled: false });
    expect(vm.types.map(type => [type.text, type.chosen])).toEqual([['All 3', true], ['Security 1', false], ['Design 2', false]]);
    expect(vm.shown).toBe('2 contracts, 3 findings');
    expect(vm.contracts).toMatchObject([
      { key: payments, selected: true, api: 'Payments API 1.0.0', source: null, types: 'Security 1 · Design 2',
        levels: [{ kind: 'error', text: '1 error' }, { kind: 'warning', text: '2 warnings' }] },
      { key: refunds, selected: false, api: 'Refunds API 2.0.0', source: null, types: '', levels: [] }]);
    expect(vm.contract).toMatchObject({
      title: 'Payments API 1.0.0', sarif: { address: `http://foundry/api/audits/sarif?contract=${encodeURIComponent(payments)}`, note: null }, clean: null, uncorrectable: null,
      levels: [{ text: '1 error' }, { text: '2 warnings' }], fix: { text: 'Fix 1 finding', disabled: false },
      groups: [{ key: 'design', title: 'Design', count: 1, findings: [{
        key: '0', why: 'The schema does not exist.', rule: 'Rule audit.references v1', where: { text: 'POST /payments', code: true }, places: [],
        level: { kind: 'error', text: 'Error' },
        message: [{ key: '0', text: 'Unresolved reference ', code: false }, { key: '1', text: '#/components/schemas/Paymant', code: true }] }] }]
    });
    expect(vm.contract?.origin).toMatch(/^Microcks · primary · Last audit: today \d\d:\d\d$/);
    expect(vm.reading).toBe(false);
    expect(hook.onAudited).toHaveBeenCalledWith(expect.objectContaining({ ruleset: 'acme-payments v2' }));
  });

  it('shows the screen without the audits, not busy, and the refusal, when the first reading fails', async () => {
    const hook = setup({ auditOverview: async () => { throw new FoundryRefusal('Not yours', 'NotYours', ['x']); } });
    await waitFor(() => expect(hook.result.current.status).toBe('failed'));
    expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Not yours', reason: 'NotYours', parameters: ['x'] });
    expect(hook.result.current.contracts).toEqual([]);
    expect(hook.result.current.contract).toBeNull();
    expect(hook.result.current.run.disabled).toBe(false);
    expect(hook.onAudited).not.toHaveBeenCalled();
  });

  it('shows the ruleset the team chose before any audit, and a dash when it cannot be read', async () => {
    const none = anAuditOverview({ ruleset: '', contracts: [] });
    const chosen = setup({ auditOverview: async () => none, auditRules: async () => ({ ruleset: 'team v3', rules: [] }) });
    await waitFor(() => expect(chosen.result.current.ruleset).toBe('Ruleset: team v3'));
    expect(chosen.result.current.contracts).toEqual([]);
    expect(chosen.result.current.contract).toBeNull();
    const unknown = setup({ auditOverview: async () => none, auditRules: async () => { throw new Error('down'); } });
    await waitFor(() => expect(unknown.result.current.status).toBe('ready'));
    expect(unknown.result.current.ruleset).toBe('Ruleset: —');
    expect(unknown.onRefusal).not.toHaveBeenCalled();
  });

  it('reads the contract opened, with nothing to fix when it is clean, and clears the refusal', async () => {
    const hook = setup({
      contractAudit: async key => aContractAudit({ key, apiName: 'Refunds API', apiVersion: '2.0.0', findings: [] }),
      contractCorrection: async key => aCorrection({ contract: key, corrected: 0, corrections: [] })
    });
    await waitFor(() => expect(hook.result.current.contract).not.toBeNull());
    act(() => row(hook, refunds).open());
    await waitFor(() => expect(row(hook, refunds).selected).toBe(true));
    expect(hook.result.current.contract).toMatchObject({ title: 'Refunds API 2.0.0', origin: expect.stringContaining('git · primary · contracts/refunds.yaml'),
      groups: [], clean: 'No finding: acme-payments v2', fix: null });
    expect(hook.result.current.reading).toBe(true);
    expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
  });

  it('keeps the contract shown and says why when the findings of another cannot be read', async () => {
    const hook = setup();
    await ready(hook);
    hook.api.contractAudit = async () => { throw new FoundryRefusal('Gone', 'NotYours', ['r']); };
    act(() => row(hook, refunds).open());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Gone', reason: 'NotYours', parameters: ['r'] }));
    expect(row(hook, payments).selected).toBe(true);
    expect(hook.result.current.contract?.fix?.disabled).toBe(false);
  });

  it('drops the findings of a contract read late once another was chosen since', async () => {
    const slow = deferred<ContractAudit>();
    const hook = setup();
    await ready(hook);
    hook.api.contractAudit = key => (key === refunds ? slow.promise : Promise.resolve(aContractAudit({ key, apiName: 'Other API' })));
    act(() => row(hook, refunds).open());
    expect(hook.result.current.contract?.fix?.disabled).toBe(true);
    hook.api.contractAudit = async key => aContractAudit({ key, apiName: 'Third API', apiVersion: '3' });
    act(() => row(hook, refunds).open());
    await waitFor(() => expect(hook.result.current.contract?.title).toBe('Third API 3'));
    await act(async () => slow.resolve(aContractAudit({ key: refunds, apiName: 'Slow API', apiVersion: '9' })));
    expect(hook.result.current.contract?.title).toBe('Third API 3');
    expect(hook.result.current.contract?.fix?.disabled).toBe(false);
  });

  it('drops the late failure of a contract that is no longer the one asked for', async () => {
    const slow = deferred<ContractAudit>();
    const hook = setup();
    await ready(hook);
    hook.onRefusal.mockClear();
    hook.api.contractAudit = key => (key === refunds ? slow.promise : Promise.resolve(aContractAudit({ key })));
    act(() => row(hook, refunds).open());
    hook.api.contractAudit = async key => aContractAudit({ key, apiName: 'Third API', apiVersion: '3' });
    act(() => row(hook, refunds).open());
    await waitFor(() => expect(hook.result.current.contract?.title).toBe('Third API 3'));
    await act(async () => slow.reject(new Error('late')));
    expect(hook.onRefusal).toHaveBeenCalledTimes(1);
    expect(hook.onRefusal).toHaveBeenCalledWith(null);
    expect(hook.result.current.contract?.fix?.disabled).toBe(false);
  });

  it('drops the correction read late for a contract that is no longer shown', async () => {
    const slow = deferred<CorrectionPreview>();
    const hook = setup({ contractCorrection: key => (key === payments ? slow.promise : Promise.resolve(aCorrection({ contract: key, corrected: 3 }))) });
    await waitFor(() => expect(hook.result.current.contract).not.toBeNull());
    expect(hook.result.current.contract?.fix).toBeNull();
    act(() => row(hook, refunds).open());
    await waitFor(() => expect(hook.result.current.contract?.fix?.text).toBe('Fix 3 findings'));
    await act(async () => slow.resolve(aCorrection({ corrected: 1 })));
    expect(hook.result.current.contract?.fix?.text).toBe('Fix 3 findings');
  });

  it('drops the refusal of a correction read late for a contract that is no longer shown', async () => {
    const slow = deferred<CorrectionPreview>();
    const hook = setup({ contractCorrection: key => (key === payments ? slow.promise : Promise.resolve(aCorrection({ contract: key }))) });
    await waitFor(() => expect(hook.result.current.contract).not.toBeNull());
    act(() => row(hook, refunds).open());
    await waitFor(() => expect(hook.result.current.contract?.fix?.text).toBe('Fix 1 finding'));
    await act(async () => slow.reject(new FoundryRefusal('No', 'NotYours', ['p'])));
    expect(hook.result.current.contract?.uncorrectable).toBeNull();
  });

  it('says why a contract cannot be corrected, in the language of the person', async () => {
    const hook = setup({ contractCorrection: async () => { throw new FoundryRefusal('Not yours', 'NotYours', ['Payments']); } });
    await waitFor(() => expect(hook.result.current.contract?.uncorrectable).toBe('Not yours: Payments'));
    expect(hook.result.current.contract?.fix).toBeNull();
  });

  it('offers no fix when the correction fixes no finding', async () => {
    const contractCorrection = vi.fn(async () => aCorrection({ corrected: 0 }));
    const hook = setup({ contractCorrection });
    await waitFor(() => expect(contractCorrection).toHaveBeenCalled());
    await act(async () => {});
    expect(hook.result.current.contract).toMatchObject({ fix: null, uncorrectable: null });
  });

  it('filters by type: the contracts, what is counted of them and the findings, on the first one that has some', async () => {
    const [first, second] = anAuditOverview().contracts;
    const security = { type: 'security', errors: 0, warnings: 1 };
    const hook = setup({
      auditOverview: async () => anAuditOverview({ contracts: [second!, { ...first!, types: [security] }], types: [security, { type: 'design', errors: 1, warnings: 1 }] }),
      contractAudit: async key => aContractAudit({ key, findings: key === refunds ? [] : [
        ...aContractAudit().findings, { ...aContractAudit().findings[0]!, type: 'security', level: 'warning' }] })
    });
    await waitFor(() => expect(hook.result.current.contract?.key).toBe(refunds));
    act(() => hook.result.current.types.find(type => type.key === 'security')!.choose());
    await waitFor(() => expect(hook.result.current.contract?.key).toBe(payments));
    expect(hook.result.current.types.map(type => type.chosen)).toEqual([false, true, false]);
    expect(hook.result.current.contracts).toMatchObject([{ key: payments, selected: true, types: 'Security 1', levels: [{ text: '1 warning' }] }]);
    expect(hook.result.current.shown).toBe('1 contract, 1 finding');
    expect(hook.result.current.contract?.groups.map(group => group.title)).toEqual(['Security']);
    expect(hook.result.current.reading).toBe(false);
    act(() => hook.result.current.types.find(type => type.key === 'all')!.choose());
    expect(hook.result.current.contracts).toHaveLength(2);
    expect(hook.result.current.contract?.groups.map(group => group.title)).toEqual(['Security', 'Design']);
  });

  it('shows every type again when the audit left no finding of the one chosen', async () => {
    const hook = setup({ runAudit: async () => anAuditOverview({ types: [{ type: 'design', errors: 1, warnings: 0 }] }) });
    await ready(hook);
    act(() => hook.result.current.types.find(type => type.key === 'security')!.choose());
    expect(hook.result.current.contracts).toHaveLength(1);
    act(() => hook.result.current.run.run());
    await waitFor(() => expect(hook.result.current.types.map(type => [type.key, type.chosen])).toEqual([['all', true], ['design', false]]));
    expect(hook.result.current.contracts).toHaveLength(2);
  });

  it('says where a contract was read when its name and version alone leave a doubt', async () => {
    const [first] = anAuditOverview().contracts;
    const hook = setup({ auditOverview: async () => anAuditOverview({ contracts: [first!, { ...first!, key: 'git:payments.yaml', source: 'git' }] }) });
    await ready(hook);
    expect(hook.result.current.contracts.map(contract => contract.source)).toEqual(['Microcks · primary', 'git · primary']);
  });

  it('lists the places of a finding that has several', async () => {
    const places = [{ site: 'GET /a', kind: 'operation', line: 3 }, { site: 'GET /b', kind: 'operation', line: 9 }];
    const hook = setup({ contractAudit: async key => aContractAudit({ key, findings: [{ ...aContractAudit().findings[0]!, places }] }) });
    await ready(hook);
    expect(hook.result.current.contract?.groups[0]?.findings[0]).toMatchObject({
      where: { text: '2 operations', code: false }, places: [{ key: '0', site: 'GET /a' }, { key: '1', site: 'GET /b' }] });
  });

  it('previews the correction read for the contract shown, and comes back to it', async () => {
    const hook = setup({ contractCorrection: async key => aCorrection({ contract: key, digest: `digest-of-${key}` }) });
    await waitFor(() => expect(hook.result.current.contract?.fix?.disabled).toBe(false));
    act(() => hook.result.current.contract?.fix?.open());
    expect(hook.result.current.correcting).toMatchObject({ contract: payments, digest: `digest-of-${payments}` });
    act(() => hook.result.current.closeCorrection());
    expect(hook.result.current.correcting).toBeNull();
    expect(row(hook, payments).selected).toBe(true);
  });

  it('does not preview while another contract is being read', async () => {
    const slow = deferred<ContractAudit>();
    const hook = setup();
    await ready(hook);
    hook.api.contractAudit = () => slow.promise;
    act(() => row(hook, refunds).open());
    expect(hook.result.current.contract?.fix?.disabled).toBe(true);
    act(() => hook.result.current.contract?.fix?.open());
    expect(hook.result.current.correcting).toBeNull();
  });

  it('runs the audit, shows it, keeps the contract selected and clears the refusal', async () => {
    const answered = anAuditOverview({ ruleset: 'acme-payments v3' });
    const run = deferred<AuditOverview>();
    const hook = setup({ runAudit: () => run.promise });
    await ready(hook);
    act(() => row(hook, refunds).open());
    await waitFor(() => expect(row(hook, refunds).selected).toBe(true));
    hook.onAudited.mockClear();
    act(() => hook.result.current.run.run());
    expect(hook.result.current.run).toMatchObject({ text: 'Auditing…', disabled: true });
    expect(hook.result.current.contract?.fix?.disabled).toBe(true);
    await act(async () => run.resolve(answered));
    await waitFor(() => expect(hook.result.current.run.disabled).toBe(false));
    expect(hook.result.current.ruleset).toBe('Ruleset: acme-payments v3');
    expect(hook.onAudited).toHaveBeenCalledWith(answered);
    expect(row(hook, refunds).selected).toBe(true);
    expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
  });

  it('selects the first contract when the one selected is not in the new audit, and none when there is none', async () => {
    const hook = setup();
    await ready(hook);
    hook.api.runAudit = async () => anAuditOverview({ contracts: [anAuditOverview().contracts[1]!] });
    act(() => hook.result.current.run.run());
    await waitFor(() => expect(hook.result.current.contracts.map(contract => contract.key)).toEqual([refunds]));
    await waitFor(() => expect(row(hook, refunds).selected).toBe(true));
    hook.api.runAudit = async () => anAuditOverview({ contracts: [] });
    act(() => hook.result.current.run.run());
    await waitFor(() => expect(hook.result.current.contracts).toEqual([]));
    expect(hook.result.current.contract).toBeNull();
  });

  it('refuses the audit it cannot run, keeps the contracts shown and can run again', async () => {
    const hook = setup({ runAudit: async () => { throw new FoundryRefusal('Rules', 'NotYours', ['audit.yaml']); } });
    await ready(hook);
    act(() => hook.result.current.run.run());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Rules', reason: 'NotYours', parameters: ['audit.yaml'] }));
    await waitFor(() => expect(hook.result.current.run).toMatchObject({ text: 'Run audit', disabled: false }));
    expect(hook.result.current.contracts).toHaveLength(2);
  });

  it('shows the audit it ran but no findings, and says why, when the findings cannot be read afterwards', async () => {
    const hook = setup();
    await ready(hook);
    hook.api.contractAudit = async () => { throw new FoundryRefusal('Gone', 'NotYours', ['x']); };
    hook.api.runAudit = async () => anAuditOverview({ ruleset: 'acme-payments v3' });
    act(() => hook.result.current.run.run());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Gone', reason: 'NotYours', parameters: ['x'] }));
    await waitFor(() => expect(hook.result.current.run.disabled).toBe(false));
    expect(hook.result.current.ruleset).toBe('Ruleset: acme-payments v3');
    expect(hook.result.current.contract).toBeNull();
    expect(hook.result.current.contracts.map(contract => contract.selected)).toEqual([false, false]);
  });

  it('runs one audit at a time, and not before the first reading ended', async () => {
    const first = deferred<AuditOverview>();
    const run = deferred<AuditOverview>();
    const runAudit = vi.fn(() => run.promise);
    const hook = setup({ auditOverview: () => first.promise, runAudit });
    act(() => hook.result.current.run.run());
    expect(runAudit).not.toHaveBeenCalled();
    await act(async () => first.resolve(anAuditOverview()));
    await ready(hook);
    act(() => { hook.result.current.run.run(); hook.result.current.run.run(); });
    expect(runAudit).toHaveBeenCalledTimes(1);
    await act(async () => run.resolve(anAuditOverview()));
    await waitFor(() => expect(hook.result.current.run.disabled).toBe(false));
  });

  it('does not open a contract while the audit runs', async () => {
    const run = deferred<AuditOverview>();
    const contractAudit = vi.fn(async (key: string) => aContractAudit({ key }));
    const hook = setup({ runAudit: () => run.promise, contractAudit });
    await ready(hook);
    contractAudit.mockClear();
    act(() => hook.result.current.run.run());
    act(() => row(hook, refunds).open());
    expect(contractAudit).not.toHaveBeenCalled();
    await act(async () => run.resolve(anAuditOverview()));
    await waitFor(() => expect(hook.result.current.run.disabled).toBe(false));
  });

  it('always shows the audit the person ran, over a contract opened just before', async () => {
    const slow = deferred<ContractAudit>();
    const hook = setup();
    await ready(hook);
    hook.api.contractAudit = key => (key === refunds ? slow.promise : Promise.resolve(aContractAudit({ key, apiName: 'After run', apiVersion: '4' })));
    act(() => row(hook, refunds).open());
    hook.api.runAudit = async () => anAuditOverview({ ruleset: 'acme-payments v4' });
    act(() => hook.result.current.run.run());
    await waitFor(() => expect(hook.result.current.contract?.title).toBe('After run 4'));
    await act(async () => slow.resolve(aContractAudit({ key: refunds, apiName: 'Slow API', apiVersion: '9' })));
    expect(hook.result.current.contract?.title).toBe('After run 4');
    expect(hook.result.current.ruleset).toBe('Ruleset: acme-payments v4');
  });

  it('drops every answer once the screen is gone, and starts again for another API', async () => {
    const first = deferred<AuditOverview>();
    const hook = setup({ auditOverview: () => first.promise });
    hook.unmount();
    await act(async () => first.resolve(anAuditOverview()));
    expect(hook.onAudited).not.toHaveBeenCalled();

    const late = deferred<AuditOverview>();
    const onAudited = vi.fn();
    const again = renderHook((props: { api: ReturnType<typeof fakeFoundryApi> }) =>
      useAuditViewModel({ api: props.api, labels, onAudited, onRefusal: hook.onRefusal }), { initialProps: { api: fakeFoundryApi({ auditOverview: () => late.promise }) } });
    again.rerender({ api: fakeFoundryApi() });
    await waitFor(() => expect(again.result.current.contract?.fix).toBeTruthy());
    await act(async () => late.resolve(anAuditOverview({ ruleset: 'old api' })));
    expect(again.result.current.ruleset).toBe('Ruleset: acme-payments v2');
    expect(onAudited).toHaveBeenCalledTimes(1);
  });

  it('writes the texts again in the language the person has now', async () => {
    const hook = setup();
    await ready(hook);
    hook.rerender({ labels: { ...labels, 'ui.audit.ruleset': 'Jeu de règles : {0}', 'ui.audit.run': 'Lancer' } });
    expect(hook.result.current.ruleset).toBe('Jeu de règles : acme-payments v2');
    expect(hook.result.current.run.text).toBe('Lancer');
  });

  it('opens on the contract another screen leads here for, and says so when the audit does not have it', async () => {
    const second = anAuditOverview().contracts[1]!;
    const hook = setup({}, { opening: { name: second.apiName, version: second.apiVersion } });
    await ready(hook);
    expect(row(hook, second.key).selected).toBe(true);
    expect(hook.result.current.reading).toBe(true);
    expect(hook.result.current.missing).toBeNull();
    hook.unmount();
    const other = setup({}, { opening: { name: second.apiName, version: '0.0' } });
    await waitFor(() => expect(other.result.current.missing).toBe('ui.audit.notAudited'));
    expect(other.result.current.contracts.some(contract => contract.selected)).toBe(false);
    expect(other.result.current.contract).toBeNull();
    expect(other.result.current.reading).toBe(false);
  });

  it('opens on the type of finding another screen leads here for, and on every type when it has none (#1165 AC-02)', async () => {
    const hook = setup({}, { openingType: 'security' });
    await ready(hook);
    expect(hook.result.current.types.map(type => type.chosen)).toEqual([false, true, false]);
    expect(hook.result.current.contracts.map(contract => contract.api)).toEqual(['Payments API 1.0.0']);
    hook.unmount();
    const gone = setup({}, { openingType: 'traffic' });
    await ready(gone);
    expect(gone.result.current.types.map(type => type.chosen)).toEqual([true, false, false]);
    expect(gone.result.current.contracts).toHaveLength(2);
  });
});
