import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ContractSources, type FieldDivergenceList, type TrafficBindings } from '../../shared/kernel/foundry';
import { aCorrection, aDivergenceFollowUps, aDivergenceList, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useDivergencesViewModel, type DivergencesViewModelInput } from './useDivergencesViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.divergences.title': 'Contract vs traffic',
  'ui.divergences.fields.intro': 'Classified by {0}',
  'ui.divergences.filter.all': 'All',
  'ui.divergences.filter.breaking': 'Breaking',
  'ui.divergences.filter.non-breaking': 'Non-breaking',
  'ui.divergences.reviewOf': 'Review {0} of {1}',
  'ui.divergences.review': 'Review',
  'ui.divergences.unreached': '{0} did not answer',
  'ui.divergences.against': 'against {0}',
  'ui.divergences.compare': 'Run comparison now',
  'ui.divergences.secondary.operations.many': '{0} operations',
  'ui.divergences.unlisted': '{0} flows not listed',
  'ui.divergences.unnamed': '{0} exchanges without service.name',
  'ui.divergences.unknownApi': 'API {0} unknown',
  'ui.divergences.addMapping': 'Add mapping',
  'ui.divergences.addMappingOf': 'Add the mapping of {0}',
  'ui.divergences.mappingFor': 'API of {0}',
  'ui.divergences.mappingHint': 'Add it to mappings.yaml for {0}',
  'ui.divergence.unread': '{0} calls not read',
  'ui.divergence.calls': '{0} calls',
  'ui.divergence.finding.required-field-absent': '{0} absent in {1} of {2} calls',
  'ui.divergence.finding.header-not-declared': 'header {0} not declared',
  'ui.divergence.finding.status-not-declared': 'status {0} not declared',
  'ui.divergence.impact.breaking': '✕ Breaking',
  'ui.divergence.impact.breaking-clients': '✕ Breaking for clients',
  'ui.divergence.impact.non-breaking': '! Non-breaking',
  'ui.divergence.level.error': 'Error',
  'ui.divergence.level.info': 'Info',
  'ui.divergence.declared.none': 'not declared',
  'ui.divergence.declared.required': 'required',
  'ui.divergence.observed.required-field-absent': 'absent in {0} of {1} calls',
  'ui.divergence.observed.header-not-declared': 'present in {0} of {1} calls',
  'ui.divergence.evidence.none': 'No trace kept',
  'ui.divergence.evidence.more': '{0} more traces',
  'ui.followUp.state.alert': 'Alert · {0}',
  'ui.followUp.pr.on-demand': 'PR on demand',
  'ui.followUp.state.ignored': 'Ignored',
  'ui.coverage.traffic.intro': 'Over {0}',
  'ui.coverage.traffic.window.days': '{0} days',
  'ui.counts.intro': 'Counted over {0}, summed on {1}',
  'ui.counts.notSummed': 'Not summed yet',
  'ui.counts.none': 'No contract to count',
  'ui.counts.calls.many': '{0} calls',
  'ui.counts.noTraffic': 'No traffic observed',
  'ui.ref.sources.source.microcks': 'Microcks'
};

const emptySources: ContractSources = { apis: [], unreached: [] };
const oneSource = (comparison: string): ContractSources => ({
  unreached: [],
  apis: [{
    apiName: 'Payments API', apiVersion: '1.0.0', primary: { source: 'git', artifact: 'contracts/payments.yaml', key: 'git:contracts/payments.yaml' },
    secondary: { source: 'microcks', artifact: 'Payments API-1.0.0.yaml', key: 'microcks:Payments API-1.0.0.yaml' }, comparison, operations: 3
  }]
});
const unmatched = (extra: Partial<TrafficBindings> = {}): TrafficBindings => ({
  apis: [{ apiName: 'Payments API', apiVersion: '1.0.0', correspondences: [], flows: [], unlisted: 0 },
    { apiName: 'Refunds API', apiVersion: '2.0.0', correspondences: [], flows: [], unlisted: 0 }],
  unmatched: [{ service: 'ledger-svc', host: 'ledger.acme.test', exchanges: 14, unknownApi: null }, { service: 'mail-svc', exchanges: 2, unknownApi: 'Mail API' }],
  unlisted: 3, unreached: [], ...extra
});

// A promise the test settles when it wants, to make an answer arrive late or out of order.
function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<DivergencesViewModelInput> = {}) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({
    fieldDivergences: async () => aDivergenceList(), divergenceFollowUps: async () => aDivergenceFollowUps(), ...overrides
  });
  const hook = renderHook((props: Partial<DivergencesViewModelInput>) => useDivergencesViewModel({ api, labels, onRefusal, ...input, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal };
}

const ready = (hook: ReturnType<typeof setup>) => waitFor(() => expect(hook.result.current.divergences.rows.length).toBeGreaterThan(0));
const review = (hook: ReturnType<typeof setup>, operation: string) => act(() => hook.result.current.divergences.rows.find(row => row.operation === operation)!.review.run());

describe('useDivergencesViewModel', () => {
  it('lists each divergence with its finding, impact, level and follow-up, and counts the filters', async () => {
    const hook = setup();
    await ready(hook);
    const { divergences } = hook.result.current;
    expect(divergences.intro).toBe('Classified by diff.classifier v1');
    expect(divergences.filters.map(filter => [filter.text, filter.count, filter.pressed])).toEqual([['All', 3, true], ['Breaking', 1, false], ['Non-breaking', 2, false]]);
    expect(divergences.rows.map(row => [row.key, row.impact.kind, row.api, row.operation, row.unread, row.finding])).toEqual([
      ['Payments API 1.0.0 POST /payments 0', 'breaking', 'Payments API 1.0.0', 'POST /payments', '2 calls not read', 'customer.email absent in 37 of 40 calls'],
      ['Payments API 1.0.0 POST /payments 1', 'non-breaking', 'Payments API 1.0.0', 'POST /payments', '2 calls not read', 'header x-request-id not declared'],
      ['Payments API 1.0.0 GET /payments/{id} 0', 'non-breaking', 'Payments API 1.0.0', 'GET /payments/{id}', null, 'status 202 not declared']]);
    expect(divergences.rows[0]).toMatchObject({ impact: { kind: 'breaking', text: '✕ Breaking' }, level: { kind: 'error', text: 'Error' }, followUp: 'Alert · PR on demand' });
    expect(divergences.rows[0]?.review).toMatchObject({ ariaLabel: 'Review POST /payments of Payments API 1.0.0', text: 'Review' });
    expect(divergences.none).toBe(false);
  });

  it('shows only the divergences of the filter chosen, and says so when none is left', async () => {
    const hook = setup();
    await ready(hook);
    act(() => hook.result.current.divergences.filters[1]!.select());
    expect(hook.result.current.divergences.filters.map(filter => filter.pressed)).toEqual([false, true, false]);
    expect(hook.result.current.divergences.rows.map(row => row.operation)).toEqual(['POST /payments']);
    const empty = setup({ fieldDivergences: async () => aDivergenceList({ apis: [], unreached: ['microcks'] }) });
    await waitFor(() => expect(empty.result.current.divergences.none).toBe(true));
    expect(empty.result.current.divergences.unreached).toEqual([{ key: 'microcks', text: 'microcks did not answer' }]);
  });

  it('shows neither the list nor its empty sentence before the divergences are read', () => {
    const hook = setup({ fieldDivergences: () => new Promise(() => undefined) });
    expect(hook.result.current.divergences.rows).toEqual([]);
    expect(hook.result.current.divergences.none).toBe(false);
    expect(hook.result.current.coverage).toEqual({ data: null, intro: null });
    expect(hook.result.current.secondaries.none).toBe(false);
    expect(hook.result.current.unmatched.none).toBe(false);
  });

  it('reads each zone alone: one that is refused says so and leaves the others shown', async () => {
    const hook = setup({
      fieldDivergences: async () => { throw new FoundryRefusal('Divergences refused', 'NotYours'); },
      trafficCoverage: async () => ({ windowDays: 7, windowHours: 168, apis: [], unreached: [] })
    });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Divergences refused', reason: 'NotYours', parameters: [] }));
    await waitFor(() => expect(hook.result.current.coverage.intro).toBe('Over 7 days'));
    expect(hook.result.current.divergences.rows).toEqual([]);
  });

  it('shows the counts of each operation every replica kept, summed, and « no traffic observed » for one nobody called', async () => {
    const hook = setup({
      trafficCounts: async () => ({
        countedAt: '2026-12-09T10:28:00+00:00', windowDays: 7, windowHours: 168,
        apis: [{ apiName: 'acme-payments', apiVersion: '2.3.0', operations: [
          { operation: 'POST /refunds', traffic: 'observed', impact: 'none', calls: 1240, fields: [], divergences: [], breaking: 0, nonBreaking: 0 },
          { operation: 'POST /payments/{paymentId}/capture', traffic: 'no-traffic-observed', impact: 'not-reported', calls: null, fields: [],
            divergences: [], breaking: null, nonBreaking: null }] }]
      })
    });
    await waitFor(() => expect(hook.result.current.counts.rows).toHaveLength(2));
    expect(hook.result.current.counts.intro).toBe('Counted over 7 days, summed on 2026-12-09 10:28 UTC');
    expect(hook.result.current.counts.rows.map(row => [row.operation, row.calls, row.observed])).toEqual([
      ['POST /refunds', '1240 calls', true], ['POST /payments/{paymentId}/capture', 'No traffic observed', false]]);
    expect(hook.result.current.counts.none).toBeNull();
  });

  it('says when no count was summed yet, and when no contract is counted', async () => {
    const hook = setup();
    await waitFor(() => expect(hook.result.current.counts.intro).toBe('Not summed yet'));
    expect(hook.result.current.counts.none).toBe('No contract to count');
    expect(setup({ trafficCounts: () => new Promise(() => undefined) }).result.current.counts).toEqual({ intro: null, rows: [], none: null });
  });

  it('opens the detail of an operation with its differences, what the contract declares and what the traffic shows with its traces', async () => {
    const hook = setup();
    await ready(hook);
    review(hook, 'POST /payments');
    const detail = hook.result.current.detail!;
    expect([detail.api, detail.operation, detail.impact]).toEqual(['Payments API 1.0.0', 'POST /payments', { kind: 'breaking', text: '✕ Breaking' }]);
    // The crumb back to the list names the screen, like the crumbs of the contract update.
    expect(detail.back.text).toBe('Contract vs traffic');
    expect(detail.chips.map(chip => chip.text)).toEqual(['microcks', '40 calls', '2 calls not read']);
    expect(detail.differences.map(difference => [difference.impact.kind, difference.place, difference.declared, difference.observed, difference.rule, difference.followUp])).toEqual([
      ['breaking', 'request · customer.email', 'required, string (email)', 'absent in 37 of 40 calls', 'required-field-absent', 'Alert · PR on demand'],
      ['non-breaking', '201 · header x-request-id', 'not declared', 'present in 40 of 40 calls', 'header-not-declared', 'PR on demand']]);
    expect(detail.declared.map(declared => [declared.place, declared.text])).toEqual([['request · customer.email', 'required, string (email)'], ['201 · header x-request-id', 'not declared']]);
    expect(detail.observed.map(observed => [observed.field, observed.traces.map(trace => trace.text), observed.none, observed.more])).toEqual([
      ['customer.email', ['4bf92f35…0e4736'], null, '36 more traces'], ['x-request-id', [], 'No trace kept', null]]);
    expect(hook.result.current.divergences.rows.length).toBe(3);
  });

  it('goes back to the list, unless a choice of « Who is right? » is being sent', async () => {
    const hook = setup();
    await ready(hook);
    review(hook, 'GET /payments/{id}');
    expect(hook.result.current.detail?.operation).toBe('GET /payments/{id}');
    act(() => hook.result.current.detail!.followUp.onBusy(true));
    expect(hook.result.current.detail?.back.disabled).toBe(true);
    act(() => hook.result.current.detail!.back.run());
    expect(hook.result.current.detail).not.toBeNull();
    act(() => hook.result.current.detail!.followUp.onBusy(false));
    act(() => hook.result.current.detail!.back.run());
    expect(hook.result.current.detail).toBeNull();
  });

  it('writes the answer of a decision into the follow-ups of the list and of the detail, and not into the others', async () => {
    const hook = setup();
    await ready(hook);
    review(hook, 'POST /payments');
    const answered = { ...aDivergenceFollowUps().followUps[0]!, treatment: 'ignore', alert: false };
    act(() => hook.result.current.detail!.followUp.onAnswered(answered));
    expect(hook.result.current.detail?.differences.map(difference => difference.followUp)).toEqual(['Ignored', 'PR on demand']);
    expect(hook.result.current.detail?.followUp.followUps?.alerts).toBe(0);
    act(() => hook.result.current.detail!.back.run());
    expect(hook.result.current.divergences.rows.map(row => row.followUp)).toEqual(['Ignored', 'PR on demand', 'PR on demand']);
  });

  it('replaces the zones with the preview of the update of the contract until its Back, the operation still under review', async () => {
    const hook = setup();
    await ready(hook);
    review(hook, 'POST /payments');
    const preview = aCorrection({ apiName: 'Payments API', apiVersion: '1.0.0' });
    act(() => hook.result.current.detail!.followUp.onPreview(preview));
    expect(hook.result.current.correcting).toBe(preview);
    act(() => hook.result.current.closeCorrection());
    expect(hook.result.current.correcting).toBeNull();
    expect(hook.result.current.detail?.operation).toBe('POST /payments');
  });

  it('runs the comparison again on every zone, keeping them shown until the new answers come, busy until then', async () => {
    const later = deferred<FieldDivergenceList>();
    const fieldDivergences = vi.fn<() => Promise<FieldDivergenceList>>().mockResolvedValueOnce(aDivergenceList()).mockReturnValueOnce(later.promise);
    const contractSources = vi.fn(async () => oneSource('differs'));
    const hook = setup({ fieldDivergences, contractSources });
    expect(hook.result.current.compare).toMatchObject({ text: 'Run comparison now', disabled: true });
    await waitFor(() => expect(hook.result.current.compare?.disabled).toBe(false));
    act(() => hook.result.current.compare!.run());
    expect(hook.result.current.compare?.disabled).toBe(true);
    expect(hook.result.current.divergences.rows).toHaveLength(3);
    await waitFor(() => expect(contractSources).toHaveBeenCalledTimes(2));
    act(() => hook.result.current.compare!.run());
    expect(fieldDivergences).toHaveBeenCalledTimes(2);
    await act(async () => later.resolve({ ...aDivergenceList(), apis: [] }));
    await waitFor(() => expect(hook.result.current.compare?.disabled).toBe(false));
    expect(hook.result.current.divergences.rows).toHaveLength(0);
  });

  it('offers no comparison while an operation is under review', async () => {
    const hook = setup();
    await ready(hook);
    review(hook, 'POST /payments');
    expect(hook.result.current.compare).toBeNull();
  });

  it('lists the contracts with a secondary source against their primary, and says when none has one', async () => {
    const hook = setup({ contractSources: async () => oneSource('differs') });
    await waitFor(() => expect(hook.result.current.secondaries.rows).toHaveLength(1));
    expect(hook.result.current.secondaries.rows[0]).toMatchObject({ key: 'Payments API 1.0.0', secondary: 'Microcks · Payments API-1.0.0.yaml', against: 'against git · contracts/payments.yaml', comparison: { kind: 'differs', text: '3 operations' } });
    expect(hook.result.current.secondaries.none).toBe(false);
    const none = setup({ contractSources: async () => emptySources });
    await waitFor(() => expect(none.result.current.secondaries.none).toBe(true));
  });

  it('lists the traffic no contract claims, each flow with its host, and the flows not listed', async () => {
    const hook = setup({ trafficBindings: async () => unmatched() });
    await waitFor(() => expect(hook.result.current.unmatched.flows).toHaveLength(2));
    const { flows, unlisted } = hook.result.current.unmatched;
    expect(flows.map(flow => [flow.service, flow.host, flow.exchanges, flow.unknownApi])).toEqual([['ledger-svc', 'ledger.acme.test', 14, null], ['mail-svc', '—', 2, 'API Mail API unknown']]);
    expect(flows[0]?.mapping).toMatchObject({ expanded: false, ariaLabel: 'Add the mapping of ledger-svc', disabled: false, text: 'Add mapping' });
    expect(unlisted).toBe('3 flows not listed');
    const none = setup({ trafficBindings: async () => unmatched({ unmatched: [], unlisted: 0 }) });
    await waitFor(() => expect(none.result.current.unmatched.none).toBe(true));
    expect(none.result.current.unmatched.unlisted).toBeNull();
    expect(none.result.current.unmatched.unnamed).toBeNull();
  });

  it('counts the exchanges exported without service.name, which wait for a binding too', async () => {
    const hook = setup({ trafficBindings: async () => unmatched({ unmatched: [], unlisted: 0, unnamed: 5 }) });
    await waitFor(() => expect(hook.result.current.unmatched.unnamed).toBe('5 exchanges without service.name'));
    expect(hook.result.current.unmatched.none).toBe(false);
  });

  it('adds a mapping: shows the line to add for the API chosen, one flow at a time, and closes it again', async () => {
    const hook = setup({ trafficBindings: async () => unmatched() });
    await waitFor(() => expect(hook.result.current.unmatched.flows).toHaveLength(2));
    act(() => hook.result.current.unmatched.flows[0]!.mapping.toggle());
    let panel = hook.result.current.unmatched.flows[0]!.panel!;
    expect(panel.label).toBe('API of ledger-svc');
    expect(panel.options.map(option => option.text)).toEqual(['Payments API 1.0.0', 'Refunds API 2.0.0']);
    expect(panel.snippet).toBe('traffic:\n  - service: "ledger-svc"\n    api: "Payments API"\n    version: "1.0.0"');
    act(() => panel.choose(1));
    panel = hook.result.current.unmatched.flows[0]!.panel!;
    expect([panel.value, panel.snippet]).toEqual([1, 'traffic:\n  - service: "ledger-svc"\n    api: "Refunds API"\n    version: "2.0.0"']);
    // Another flow takes the place, and starts with the first API again.
    act(() => hook.result.current.unmatched.flows[1]!.mapping.toggle());
    expect(hook.result.current.unmatched.flows[0]?.panel).toBeNull();
    expect(hook.result.current.unmatched.flows[1]?.panel?.value).toBe(0);
    act(() => hook.result.current.unmatched.flows[1]!.mapping.toggle());
    expect(hook.result.current.unmatched.flows.map(flow => flow.panel)).toEqual([null, null]);
  });

  it('lists each host of one service on its own row, and opens the mapping of that row alone', async () => {
    const hook = setup({ trafficBindings: async () => unmatched({ unmatched: [
      { service: 'gateway', host: 'orders.acme.test', exchanges: 2 }, { service: 'gateway', host: 'pay.acme.test', exchanges: 1 }, { service: 'gateway', exchanges: 1 }] }) });
    await waitFor(() => expect(hook.result.current.unmatched.flows).toHaveLength(3));
    expect(new Set(hook.result.current.unmatched.flows.map(flow => flow.key)).size).toBe(3);
    act(() => hook.result.current.unmatched.flows[1]!.mapping.toggle());
    expect(hook.result.current.unmatched.flows.map(flow => [flow.mapping.expanded, flow.panel !== null])).toEqual([[false, false], [true, true], [false, false]]);
    act(() => hook.result.current.unmatched.flows[1]!.mapping.toggle());
    expect(hook.result.current.unmatched.flows[1]?.panel).toBeNull();
  });

  it('cannot add a mapping when no API is bound', async () => {
    const hook = setup({ trafficBindings: async () => unmatched({ apis: [] }) });
    await waitFor(() => expect(hook.result.current.unmatched.flows).toHaveLength(2));
    expect(hook.result.current.unmatched.flows[0]?.mapping.disabled).toBe(true);
  });

  it('drops an answer that comes after the API changed, and starts the new API without the old one\'s operation under review', async () => {
    const late = deferred<FieldDivergenceList>();
    const first = fakeFoundryApi({ fieldDivergences: () => late.promise, divergenceFollowUps: async () => aDivergenceFollowUps() });
    const second = fakeFoundryApi({ fieldDivergences: async () => aDivergenceList({ apis: [{ ...aDivergenceList().apis[0]!, apiName: 'Refunds API' }] }) });
    const hook = setup({}, { api: first });
    hook.rerender({ api: second });
    await waitFor(() => expect(hook.result.current.divergences.rows[0]?.api).toBe('Refunds API 1.0.0'));
    await act(async () => late.resolve(aDivergenceList()));
    expect(hook.result.current.divergences.rows[0]?.api).toBe('Refunds API 1.0.0');
    expect(hook.result.current.divergences.rows).toHaveLength(3);
  });

  it('closes the operation under review, the mapping and the preview when the API changes', async () => {
    const hook = setup({ trafficBindings: async () => unmatched() });
    await ready(hook);
    await waitFor(() => expect(hook.result.current.unmatched.flows).toHaveLength(2));
    review(hook, 'POST /payments');
    act(() => hook.result.current.detail!.followUp.onPreview(aCorrection()));
    act(() => hook.result.current.detail!.followUp.onBusy(true));
    hook.rerender({ api: fakeFoundryApi({ fieldDivergences: async () => aDivergenceList() }) });
    expect(hook.result.current.detail).toBeNull();
    expect(hook.result.current.correcting).toBeNull();
    await ready(hook);
    expect(hook.result.current.detail).toBeNull();
    review(hook, 'POST /payments');
    expect(hook.result.current.detail?.back.disabled).toBe(false);
  });

  it('drops the answers when the screen ends', async () => {
    const late = deferred<FieldDivergenceList>();
    const hook = setup({ fieldDivergences: () => late.promise, trafficCoverage: async () => { throw new Error('late'); } });
    hook.unmount();
    await act(async () => late.resolve(aDivergenceList()));
    expect(hook.onRefusal).not.toHaveBeenCalled();
  });
});
