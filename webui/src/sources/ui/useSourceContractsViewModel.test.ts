import { renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ContractSources, type TrafficBindings } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useSourceContractsViewModel } from './useSourceContractsViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.flows.unreached': '{0} did not answer',
  'ui.flows.differs.one': 'Differs from primary on 1 operation',
  'ui.flows.differs.many': 'Differs from primary on {0} operations',
  'ui.flows.comparison.in-sync': 'In sync',
  'ui.flows.rule.service.name': 'service.name = {0}',
  'ui.flows.boundFlow.one': '{0} · 1 exchange',
  'ui.flows.boundFlow.many': '{0} · {1} exchanges',
  'ui.flows.unlisted': '{0} more flows not listed'
};

const sources = (overrides: Partial<ContractSources> = {}): ContractSources => ({
  apis: [
    {
      apiName: 'Acme Payments API', apiVersion: '1.0.0', comparison: 'differs', operations: 2,
      primary: { source: 'microcks', artifact: 'Acme Payments API-1.0.0.yaml', key: 'microcks:acme-payments' },
      secondary: { source: 'git', artifact: 'openapi.yaml', key: 'git:openapi' }
    },
    {
      apiName: 'Acme Refunds API', apiVersion: '2.1.0', comparison: 'not-compared', operations: 0,
      primary: { source: 'git', artifact: 'refunds.yaml', key: 'git:refunds' }, secondary: null
    }
  ],
  unreached: [],
  ...overrides
});
const bindings = (): TrafficBindings => ({
  apis: [{
    apiName: 'Acme Payments API', apiVersion: '1.0.0', unlisted: 3,
    correspondences: [{ rule: 'service.name', name: 'payments-svc' }, { rule: 'service.name', name: 'payments-svc' }],
    flows: [{ service: 'payments-svc', rule: 'service.name', exchanges: 12 }]
  }],
  unmatched: [], unlisted: 0, unreached: []
});

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ contractSources: async () => sources(), trafficBindings: async () => bindings(), ...overrides });
  const hook = renderHook((props: { api: typeof api }) => useSourceContractsViewModel({ api: props.api, labels, onRefusal }), {
    initialProps: { api }
  });
  return { ...hook, api, onRefusal };
}

describe('useSourceContractsViewModel', () => {
  it('writes one row per contract: its sources, its comparison, its names and the flows bound', async () => {
    const hook = setup();
    expect(hook.result.current.rows).toEqual([]);
    expect(hook.result.current.noContract).toBe(false);
    await waitFor(() => expect(hook.result.current.rows).toHaveLength(2));
    expect(hook.result.current.rows).toEqual([
      {
        key: 'microcks:acme-payments', api: 'Acme Payments API 1.0.0', primary: 'Microcks · Acme Payments API-1.0.0.yaml',
        secondary: { text: 'git · openapi.yaml', comparison: 'differs', comparisonText: 'Differs from primary on 2 operations' },
        correspondences: [{ key: 'service.name payments-svc', text: 'service.name = payments-svc' }],
        flows: [{ key: 'service.name payments-svc', text: 'payments-svc · 12 exchanges' }],
        unlisted: '3 more flows not listed'
      },
      {
        key: 'git:refunds', api: 'Acme Refunds API 2.1.0', primary: 'git · refunds.yaml', secondary: null,
        correspondences: [], flows: [], unlisted: null
      }
    ]);
  });

  it('names the contract sources that did not answer, and says when there is no contract', async () => {
    const hook = setup({ contractSources: async () => ({ apis: [], unreached: ['git'] }) });
    await waitFor(() => expect(hook.result.current.noContract).toBe(true));
    expect(hook.result.current.unreached).toEqual([{ key: 'git', text: 'git did not answer' }]);
    expect(hook.result.current.rows).toEqual([]);
  });

  it('shows the refusal of a read in the shell, and the rows of none', async () => {
    const hook = setup({ trafficBindings: async () => { throw new FoundryRefusal('Microcks is down', 'MicrocksDown', []); } });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ message: 'Microcks is down', reason: 'MicrocksDown' })));
    expect(hook.result.current.rows).toEqual([]);
    expect(hook.result.current.noContract).toBe(false);
  });

  it('drops the answer of an API that is no longer the one shown, and its refusal', async () => {
    const first = deferred<ContractSources>();
    const hook = setup({ contractSources: () => first.promise });
    const second = fakeFoundryApi({ contractSources: async () => sources({ apis: [sources().apis[1]!] }), trafficBindings: async () => bindings() });
    hook.rerender({ api: second });
    await waitFor(() => expect(hook.result.current.rows.map(row => row.api)).toEqual(['Acme Refunds API 2.1.0']));
    first.resolve(sources());
    await Promise.resolve();
    await new Promise(done => setTimeout(done, 0));
    expect(hook.result.current.rows.map(row => row.api)).toEqual(['Acme Refunds API 2.1.0']);
    expect(hook.onRefusal).not.toHaveBeenCalled();
  });

  it('drops a refusal that comes after the screen ended', async () => {
    const late = deferred<ContractSources>();
    const hook = setup({ contractSources: () => late.promise });
    hook.unmount();
    late.reject(new FoundryRefusal('late'));
    await new Promise(done => setTimeout(done, 0));
    expect(hook.onRefusal).not.toHaveBeenCalled();
  });
});
