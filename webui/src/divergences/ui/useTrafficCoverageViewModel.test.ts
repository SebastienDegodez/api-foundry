import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ContractSources, type TrafficBindings, type TrafficCoverage } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useTrafficCoverageViewModel, type TrafficCoverageViewModelInput } from './useTrafficCoverageViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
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

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<TrafficCoverageViewModelInput> = {}) {
  const onRefusal = vi.fn();
  const onCompare = vi.fn();
  const api = fakeFoundryApi(overrides);
  const hook = renderHook((props: Partial<TrafficCoverageViewModelInput>) => useTrafficCoverageViewModel({ api, labels, onRefusal, onCompare, ...input, ...props }), { initialProps: {} });
  return { ...hook, api, onRefusal, onCompare };
}

const coverageOf = (windowDays: number): TrafficCoverage => ({ windowDays, windowHours: windowDays * 24, apis: [], unreached: [] });

describe('useTrafficCoverageViewModel', () => {
  it('shows no zone and no empty sentence before they are read', () => {
    const hook = setup({ trafficCoverage: () => new Promise(() => undefined) });
    expect(hook.result.current.coverage).toEqual({ data: null, intro: null });
    expect(hook.result.current.secondaries.none).toBe(false);
    expect(hook.result.current.unmatched.none).toBe(false);
  });

  it('reads each zone alone: one that is refused says so and leaves the others shown', async () => {
    const hook = setup({
      trafficBindings: async () => { throw new FoundryRefusal('Bindings refused', 'NotYours'); },
      trafficCoverage: async () => coverageOf(7)
    });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'Bindings refused', reason: 'NotYours', parameters: [] }));
    await waitFor(() => expect(hook.result.current.coverage.intro).toBe('Over 7 days'));
    expect(hook.result.current.unmatched.flows).toEqual([]);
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

  it('runs the comparison again on every zone and on the divergences, keeping them shown until the new answers come, busy until then', async () => {
    const later = deferred<TrafficCoverage>();
    const trafficCoverage = vi.fn<() => Promise<TrafficCoverage>>().mockResolvedValueOnce(coverageOf(7)).mockReturnValueOnce(later.promise);
    const hook = setup({ trafficCoverage });
    expect(hook.result.current.compare).toMatchObject({ text: 'Run comparison now', disabled: true });
    await waitFor(() => expect(hook.result.current.compare.disabled).toBe(false));
    act(() => hook.result.current.compare.run());
    expect(hook.result.current.compare.disabled).toBe(true);
    expect(hook.result.current.coverage.intro).toBe('Over 7 days');
    act(() => hook.result.current.compare.run());
    expect(trafficCoverage).toHaveBeenCalledTimes(2);
    expect(hook.onCompare).toHaveBeenCalledTimes(1);
    await act(async () => later.resolve(coverageOf(2)));
    await waitFor(() => expect(hook.result.current.compare.disabled).toBe(false));
    expect(hook.result.current.coverage.intro).toBe('Over 2 days');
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

  it('drops an answer that comes after the API changed', async () => {
    const late = deferred<TrafficCoverage>();
    const hook = setup({ trafficCoverage: () => late.promise });
    hook.rerender({ api: fakeFoundryApi({ trafficCoverage: async () => coverageOf(2) }) });
    await waitFor(() => expect(hook.result.current.coverage.intro).toBe('Over 2 days'));
    await act(async () => late.resolve(coverageOf(7)));
    expect(hook.result.current.coverage.intro).toBe('Over 2 days');
  });

  it('drops the answers when the screen ends', async () => {
    const late = deferred<TrafficCoverage>();
    const hook = setup({ trafficCoverage: () => late.promise });
    hook.unmount();
    await act(async () => late.reject(new Error('late')));
    expect(hook.onRefusal).not.toHaveBeenCalled();
  });
});
