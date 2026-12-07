import { act, renderHook, waitFor } from '@testing-library/react';
import { createElement, useLayoutEffect } from 'react';
import { describe, expect, it, vi } from 'vitest';
import {
  FoundryRefusal,
  type ArazzoCompletion,
  type ContractLinksPreview,
  type ScenarioWorkflow,
  type ScenarioWorkflowsPreview,
  type TrafficWorkflowsPreview
} from '../../shared/application/FoundryApi';
import { aProposal, fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { withoutAct } from '../../testing/withoutAct';
import { useWorkflowsViewModel } from './useWorkflowsViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.workflows.fromGherkin': 'Build from Gherkin',
  'ui.workflows.fromArazzo': 'Complete an Arazzo',
  'ui.workflows.fromTraffic': 'Build from traffic',
  'ui.workflows.builtFrom': 'Gherkin · {0}',
  'ui.workflows.builtFromTraffic': 'Traffic · {0} · {1} sessions',
  'ui.workflows.builtFromTrace': 'Traffic · trace_id only · {0} sessions',
  'ui.workflows.builtFromArazzo': 'Arazzo · {0}',
  'ui.workflows.status.valid': 'Valid',
  'ui.workflows.status.review': 'Needs review',
  'ui.workflows.status.not-built': 'Not built',
  'ui.workflows.arazzo.status.complete': '{0} new · {1} reused',
  'ui.workflows.arazzo.designed': 'New',
  'ui.workflows.step.example': '{0} · example: {1}',
  'ui.workflows.step.criteria': 'Criteria: {0}',
  'ui.workflows.flag.NoOperation': 'No operation: {0}',
  'ui.workflows.variant': '{0} · {1} sessions',
  'ui.workflows.file': 'File {0}',
  'ui.workflows.links.title': 'Links of {0}',
  'ui.workflows.links.link': '{0} → {1}: {2}, {3} calls',
  'ui.workflows.unread.call.many': '{0} calls not read',
  'ui.trafficContract.check.arazzo-1.1': 'Arazzo valid',
  'ui.preview.outcome.passed': 'Passed',
  'ui.refusal.ScenarioWorkflowOutdated': 'Changed since: {0}'
};

const step = { position: 1, text: 'Claire creates an order', stepId: 'createOrder', operation: 'POST /orders', example: 'created',
  inputs: [], outputs: [], criteria: ['$statusCode == 201'], flag: '', detail: '' };
const workflow = (workflowId: string, overrides: Partial<ScenarioWorkflow> = {}): ScenarioWorkflow => ({
  scenario: `features/order.feature#${workflowId}`, name: workflowId, feature: 'features/order.feature', workflowId, built: true,
  file: `arazzo/${workflowId}.arazzo.yaml`, steps: [step], document: `arazzo: ${workflowId}`, ...overrides
});
const delivery = (workflowId: string, deliverable = true) => ({ scenario: `s#${workflowId}`, workflowId, file: `arazzo/${workflowId}.arazzo.yaml`, digest: `digest-${workflowId}`,
  checks: { deliverable, checks: [{ check: 'arazzo-1.1', outcome: 'passed', findings: [] }] } });
const links: ContractLinksPreview = {
  file: 'order-api-1.3.yaml', addedLines: 1, removedLines: 0, digest: 'links-digest', diff: [{ kind: 'ADDED', text: 'links:' }], refused: [],
  links: [{ operation: 'POST /orders', status: '201', target: 'GET /orders/{orderId}', targetId: 'getOrder', parameters: [{ name: 'orderId', expression: '$response.body#/id' }], calls: 18 }]
};
const scenarios = (overrides: Partial<ScenarioWorkflowsPreview> = {}): ScenarioWorkflowsPreview => ({
  workflows: { workflows: [workflow('pay'), workflow('cancel', { built: false, steps: [{ ...step, flag: 'NoOperation', detail: 'DELETE /orders' }] })], unread: [] },
  deliveries: [delivery('pay')], links, ...overrides
});
const journeys = (): TrafficWorkflowsPreview => ({
  workflows: {
    workflows: [
      { workflow: workflow('traffic-order'), journey: { correlation: 'x-correlation-id', review: false, sessions: 14, variants: [{ operations: ['POST /orders', 'GET /orders/{orderId}'], sessions: 4 }] } },
      { workflow: workflow('traffic-refund'), journey: { correlation: 'trace_id', review: true, sessions: 2, variants: [] } }
    ],
    unread: [{ kind: 'call', count: 3 }]
  },
  deliveries: [delivery('traffic-order'), delivery('traffic-refund')]
});
const completion = (proposal = aProposal({ proposalId: 'prop-7' })): ArazzoCompletion => ({
  examples: { file: 'place.arazzo.yaml', submitted: true, unreadWorkflows: 0, workflows: [
    { workflowId: 'place', steps: [{ position: 1, stepId: 'createOrder', operation: 'POST /orders', example: 'created', reuse: 'designed', values: [], flag: '', detail: '' }] }] },
  proposal
});

const contract = new File(['openapi: 3.0.3'], 'order-api-1.3.yaml');
const other = new File(['openapi: 3.0.3'], 'refund-api-2.0.yaml');
const feature = new File(['Feature: order'], 'order.feature');
const arazzo = new File(['arazzo: 1.0.1'], 'place.arazzo.yaml');

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const onOpened = vi.fn();
  const saveFile = vi.fn();
  const api = fakeFoundryApi({ previewScenarioWorkflows: async () => scenarios(), previewTrafficWorkflows: async () => journeys(), ...overrides });
  // What each committed render showed, with the API it was given.
  const committed: { api: typeof api; documents: number }[] = [];
  const hook = renderHook((props: { api: typeof api }) => {
    const viewModel = useWorkflowsViewModel({ api: props.api, labels, onOpened, saveFile, onRefusal });
    useLayoutEffect(() => {
      committed.push({ api: props.api, documents: viewModel.documents.length });
    });
    return viewModel;
  }, { initialProps: { api } });
  return { ...hook, api, onRefusal, onOpened, saveFile, committed };
}
type Setup = ReturnType<typeof setup>;

const open = (hook: Setup, index: 0 | 1 | 2) => act(() => hook.result.current.ways[index]!.toggle());
async function buildFromGherkin(hook: Setup, files = [feature]) {
  open(hook, 0);
  act(() => {
    hook.result.current.gherkin!.contract.choose(contract);
    hook.result.current.gherkin!.features.choose(files);
  });
  await act(async () => hook.result.current.gherkin!.build.run());
}
async function buildFromTraffic(hook: Setup) {
  open(hook, 2);
  act(() => hook.result.current.traffic!.contract.choose(contract));
  await act(async () => hook.result.current.traffic!.build.run());
}
const preview = (hook: Setup) => act(() => {
  const built = hook.result.current.detail?.outcome;
  if (built?.kind === 'built') {
    built.preview.toggle();
  }
});
const built = (hook: Setup) => {
  const outcome = hook.result.current.detail?.outcome;
  if (outcome?.kind !== 'built') {
    throw new Error('no built workflow shown');
  }
  return outcome.preview;
};

describe('useWorkflowsViewModel', () => {
  it('starts with the three ways closed, nothing built and the correlation as Foundry proposes it', () => {
    const { result } = setup();
    expect(result.current.ways.map(way => [way.id, way.text, way.recommended, way.expanded, way.disabled])).toEqual([
      ['build-from-gherkin', 'Build from Gherkin', false, false, false], ['complete-arazzo', 'Complete an Arazzo', false, false, false],
      ['build-from-traffic', 'Build from traffic', true, false, false]]);
    expect([result.current.gherkin, result.current.arazzo, result.current.traffic, result.current.detail]).toEqual([null, null, null, null]);
    expect(result.current.documents).toEqual([]);
    expect(result.current.correlation).toMatchObject({ placeholder: 'x-correlation-id', header: { value: 'x-correlation-id' }, traceFallback: { checked: true } });
  });

  it('opens one way at a time, and forgets the files of the way it closes', () => {
    const hook = setup();
    open(hook, 0);
    act(() => hook.result.current.gherkin!.contract.choose(contract));
    expect(hook.result.current.gherkin!.build.disabled).toBe(false);
    open(hook, 1);
    expect([hook.result.current.gherkin, hook.result.current.ways[1]!.expanded]).toEqual([null, true]);
    open(hook, 0);
    expect(hook.result.current.gherkin!.build.disabled).toBe(true);
    open(hook, 0);
    expect(hook.result.current.ways[0]!.expanded).toBe(false);
  });

  it('builds from the contract and the feature files with their paths, lists each scenario and shows the first, the way closed', async () => {
    const previewScenarioWorkflows = vi.fn(async () => scenarios());
    const hook = setup({ previewScenarioWorkflows });
    await buildFromGherkin(hook);
    expect(previewScenarioWorkflows).toHaveBeenCalledWith({ contract, features: [{ file: feature, path: 'order.feature' }] });
    expect(hook.result.current.documents.map(row => [row.workflowId, row.selected, row.builtFrom, row.status])).toEqual([
      ['pay', true, 'Gherkin · features/order.feature', 'valid'], ['cancel', false, 'Gherkin · features/order.feature', 'not-built']]);
    expect(hook.result.current.detail).toMatchObject({ title: 'pay', validated: true, needsReview: false, outcome: { kind: 'built' } });
    expect(hook.result.current.ways[0]!.expanded).toBe(false);
    expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
  });

  it('builds from the contract alone, the feature files being optional', async () => {
    const previewScenarioWorkflows = vi.fn(async () => scenarios());
    const hook = setup({ previewScenarioWorkflows });
    await buildFromGherkin(hook, []);
    expect(previewScenarioWorkflows).toHaveBeenCalledWith({ contract, features: [] });
  });

  it('shows a workflow that is not built with why its step is flagged, and nothing to preview', async () => {
    const hook = setup();
    await buildFromGherkin(hook);
    act(() => hook.result.current.documents[1]!.choose());
    expect(hook.result.current.detail).toMatchObject({ title: 'cancel', outcome: { kind: 'not-built' }, steps: [{ flag: 'NoOperation', flagText: 'No operation: DELETE /orders' }] });
  });

  it('builds from traffic with the contract and the correlation, the header trimmed and the default when empty', async () => {
    const previewTrafficWorkflows = vi.fn(async () => journeys());
    const hook = setup({ previewTrafficWorkflows });
    act(() => {
      hook.result.current.correlation.header.set('  x-request-id ');
      hook.result.current.correlation.traceFallback.set(false);
    });
    await buildFromTraffic(hook);
    expect(previewTrafficWorkflows).toHaveBeenCalledWith({ contract, correlation: { header: 'x-request-id', traceFallback: false } });
    expect(hook.result.current.documents.map(row => [row.key, row.selected, row.builtFrom, row.status])).toEqual([
      ['traffic:traffic-order', true, 'Traffic · x-correlation-id · 14 sessions', 'valid'],
      ['traffic:traffic-refund', false, 'Traffic · trace_id only · 2 sessions', 'review']]);
    expect(hook.result.current.unread).toEqual(['3 calls not read']);
    expect(hook.result.current.detail?.variants).toEqual(['POST /orders → GET /orders/{orderId} · 4 sessions']);
    act(() => hook.result.current.correlation.header.set('  '));
    open(hook, 2);
    act(() => hook.result.current.traffic!.contract.choose(contract));
    await act(async () => hook.result.current.traffic!.build.run());
    expect(previewTrafficWorkflows).toHaveBeenLastCalledWith({ contract, correlation: { header: 'x-correlation-id', traceFallback: false } });
  });

  it('keeps the workflow shown when traffic gives no journey', async () => {
    const hook = setup({ previewTrafficWorkflows: async () => ({ ...journeys(), workflows: { workflows: [], unread: [] }, deliveries: [] }) });
    await buildFromGherkin(hook);
    act(() => hook.result.current.documents[1]!.choose());
    const shown = hook.result.current.detail?.title;
    await buildFromTraffic(hook);
    expect(shown).toBeDefined();
    expect(hook.result.current.detail?.title).toBe(shown);
    expect(hook.result.current.traffic).toBeNull();
  });

  it('flags a journey only trace_id correlates for review when chosen', async () => {
    const hook = setup();
    await buildFromTraffic(hook);
    act(() => hook.result.current.documents[1]!.choose());
    expect(hook.result.current.detail).toMatchObject({ title: 'traffic-refund', needsReview: true, variants: [] });
  });

  it('lists the scenarios and the journeys in one table, and a new build of one keeps the other', async () => {
    const hook = setup();
    await buildFromTraffic(hook);
    await buildFromGherkin(hook);
    expect(hook.result.current.documents.map(row => row.key ?? row.workflowId)).toEqual(['pay', 'cancel', 'traffic:traffic-order', 'traffic:traffic-refund']);
    expect(hook.result.current.documents.filter(row => row.selected).map(row => row.workflowId)).toEqual(['pay']);
  });

  it('closes the preview when another workflow is chosen', async () => {
    const hook = setup({ previewScenarioWorkflows: async () => scenarios({ workflows: { workflows: [workflow('pay'), workflow('pay-twice')], unread: [] } }) });
    await buildFromGherkin(hook);
    preview(hook);
    expect(built(hook).expanded).toBe(true);
    act(() => hook.result.current.documents[1]!.choose());
    expect(built(hook).expanded).toBe(false);
  });

  describe('the preview of a workflow', () => {
    it('shows the file, its checks, its document and the links proposed to the contract only once previewed', async () => {
      const hook = setup();
      await buildFromGherkin(hook);
      expect(built(hook).shown).toBeNull();
      expect(built(hook).download.disabled).toBe(true);
      preview(hook);
      expect(built(hook).shown).toMatchObject({
        title: 'File arazzo/pay.arazzo.yaml', document: 'arazzo: pay', checks: [{ check: 'arazzo-1.1', name: 'Arazzo valid', outcome: 'passed', result: 'Passed' }],
        links: { title: 'Links of order-api-1.3.yaml', added: 1, removed: 0, links: ['POST /orders 201 → getOrder: orderId = $response.body#/id, 18 calls'] }
      });
      expect(built(hook).download.disabled).toBe(false);
    });

    it('does not download a workflow whose checks failed', async () => {
      const hook = setup({ previewScenarioWorkflows: async () => scenarios({ deliveries: [delivery('pay', false)] }) });
      await buildFromGherkin(hook);
      preview(hook);
      expect(built(hook).download.disabled).toBe(true);
      expect(hook.result.current.documents[0]!.status).toBe('blocked');
    });

    it('downloads the file as previewed (its digest) with the uploads it was built from, not the files picked since', async () => {
      const scenarioWorkflowFile = vi.fn(async () => ({ name: 'pay.arazzo.yaml', text: 'arazzo: pay' }));
      const hook = setup({ scenarioWorkflowFile });
      await buildFromGherkin(hook);
      open(hook, 0);
      act(() => hook.result.current.gherkin!.contract.choose(other));
      preview(hook);
      await act(async () => built(hook).download.run());
      expect(scenarioWorkflowFile).toHaveBeenCalledWith({ contract, features: [{ file: feature, path: 'order.feature' }] }, 'pay', 'digest-pay');
      expect(hook.saveFile).toHaveBeenCalledWith('arazzo: pay', 'pay.arazzo.yaml', 'application/yaml');
      expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
    });

    it('downloads the contract with its links as previewed (their digest)', async () => {
      const contractLinksFile = vi.fn(async () => ({ name: 'order-api-1.3.yaml', text: 'openapi: 3.0.3' }));
      const hook = setup({ contractLinksFile });
      await buildFromGherkin(hook);
      preview(hook);
      await act(async () => built(hook).shown!.links!.download.run());
      expect(contractLinksFile).toHaveBeenCalledWith({ contract, features: [{ file: feature, path: 'order.feature' }] }, 'links-digest');
      expect(hook.saveFile).toHaveBeenCalledWith('openapi: 3.0.3', 'order-api-1.3.yaml', 'application/yaml');
    });

    it('downloads a journey with the correlation it was built with, not the one typed since', async () => {
      const trafficWorkflowFile = vi.fn(async () => ({ name: 'traffic-order.arazzo.yaml', text: 'arazzo: t' }));
      const hook = setup({ trafficWorkflowFile });
      await buildFromTraffic(hook);
      act(() => hook.result.current.correlation.header.set('x-other'));
      preview(hook);
      expect(built(hook).shown!.links).toBeNull();
      await act(async () => built(hook).download.run());
      expect(trafficWorkflowFile).toHaveBeenCalledWith({ contract, correlation: { header: 'x-correlation-id', traceFallback: true } }, 'traffic-order', 'digest-traffic-order');
    });

    it('shows the refusal of a document that changed since it was previewed, in its reason and parameters', async () => {
      const hook = setup({ scenarioWorkflowFile: async () => { throw new FoundryRefusal('outdated', 'ScenarioWorkflowOutdated', ['pay']); } });
      await buildFromGherkin(hook);
      preview(hook);
      await act(async () => built(hook).download.run());
      expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'outdated', reason: 'ScenarioWorkflowOutdated', parameters: ['pay'] });
      expect(hook.saveFile).not.toHaveBeenCalled();
      expect(built(hook).download.disabled).toBe(false);
    });

    it('still shows the refusal of a download when another workflow is shown by the time it is answered', async () => {
      const answer = deferred<{ name: string; text: string }>();
      const hook = setup({ scenarioWorkflowFile: () => answer.promise });
      await buildFromGherkin(hook);
      preview(hook);
      act(() => built(hook).download.run());
      expect(built(hook).download.disabled).toBe(true);
      act(() => hook.result.current.documents[1]!.choose());
      hook.onRefusal.mockClear();
      await act(async () => answer.reject(new FoundryRefusal('outdated', 'ScenarioWorkflowOutdated', ['pay'])));
      expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'outdated', reason: 'ScenarioWorkflowOutdated', parameters: ['pay'] });
      act(() => hook.result.current.documents[0]!.choose());
      preview(hook);
      expect(built(hook).download.disabled).toBe(false);
    });

    it('asks once for a download clicked twice', async () => {
      const answer = deferred<{ name: string; text: string }>();
      const scenarioWorkflowFile = vi.fn(() => answer.promise);
      const hook = setup({ scenarioWorkflowFile });
      await buildFromGherkin(hook);
      preview(hook);
      const run = built(hook).download.run;
      act(() => { run(); run(); });
      expect(scenarioWorkflowFile).toHaveBeenCalledTimes(1);
      await act(async () => answer.resolve({ name: 'pay.arazzo.yaml', text: 'arazzo: pay' }));
      expect(hook.saveFile).toHaveBeenCalledTimes(1);
    });
  });

  describe('completing an Arazzo', () => {
    const complete = async (hook: Setup) => {
      open(hook, 1);
      act(() => {
        hook.result.current.arazzo!.contract.choose(contract);
        hook.result.current.arazzo!.document.choose(arazzo);
      });
      await act(async () => hook.result.current.arazzo!.complete.run());
    };

    it('needs the contract and the document, sends both, and lists the workflows of the document with their steps', async () => {
      const completeArazzo = vi.fn(async () => completion());
      const hook = setup({ completeArazzo });
      open(hook, 1);
      act(() => hook.result.current.arazzo!.contract.choose(contract));
      expect(hook.result.current.arazzo!.complete.disabled).toBe(true);
      act(() => hook.result.current.arazzo!.document.choose(arazzo));
      expect(hook.result.current.arazzo!.complete.disabled).toBe(false);
      await act(async () => hook.result.current.arazzo!.complete.run());
      expect(completeArazzo).toHaveBeenCalledWith(contract, arazzo);
      expect(hook.result.current.documents).toEqual([expect.objectContaining({ workflowId: 'place', selected: true, builtFrom: 'Arazzo · place.arazzo.yaml', statusText: '1 new · 0 reused' })]);
      expect(hook.result.current.detail).toMatchObject({ title: 'place', validated: false, steps: [{ example: 'createOrder · example: created', reuse: 'designed', reuseText: 'New' }] });
    });

    it('replaces what was built from the Gherkin and the traffic', async () => {
      const hook = setup({ completeArazzo: async () => completion() });
      await buildFromGherkin(hook);
      await buildFromTraffic(hook);
      await complete(hook);
      expect(hook.result.current.documents.map(row => row.workflowId)).toEqual(['place']);
    });

    it('opens the proposal of the new examples on the Review, the one the answer holds', async () => {
      const proposal = aProposal({ proposalId: 'prop-7' });
      const hook = setup({ completeArazzo: async () => completion(proposal) });
      await complete(hook);
      const outcome = hook.result.current.detail!.outcome;
      expect(outcome.kind).toBe('completion');
      act(() => (outcome as { review: { run: () => void } }).review.run());
      expect(hook.onOpened).toHaveBeenCalledWith(proposal);
    });

    it('offers no review when nothing is new', async () => {
      const hook = setup({ completeArazzo: async () => ({ ...completion(), proposal: null }) });
      await complete(hook);
      expect(hook.result.current.detail!.outcome).toEqual({ kind: 'completion', review: null });
    });

    it('disables the ways, the files, the buttons and the correlation while it runs, and always shows its answer', async () => {
      const answer = deferred<ArazzoCompletion>();
      const completeArazzo = vi.fn(() => answer.promise);
      const hook = setup({ completeArazzo });
      open(hook, 1);
      act(() => {
        hook.result.current.arazzo!.contract.choose(contract);
        hook.result.current.arazzo!.document.choose(arazzo);
      });
      const run = hook.result.current.arazzo!.complete.run;
      act(() => { run(); run(); });
      expect(completeArazzo).toHaveBeenCalledTimes(1);
      expect(hook.result.current.ways.map(way => way.disabled)).toEqual([true, true, true]);
      expect(hook.result.current.arazzo).toMatchObject({ contract: { disabled: true }, document: { disabled: true }, complete: { disabled: true } });
      expect(hook.result.current.correlation).toMatchObject({ header: { disabled: true }, traceFallback: { disabled: true } });
      await act(async () => answer.resolve(completion()));
      expect(hook.result.current.documents.map(row => row.workflowId)).toEqual(['place']);
      expect(hook.result.current.ways.map(way => way.disabled)).toEqual([false, false, false]);
    });

    it('shows a refusal of the document and keeps the way open to try another', async () => {
      const hook = setup({ completeArazzo: async () => { throw new FoundryRefusal('not readable', 'ArazzoNotReadable', ['place']); } });
      await complete(hook);
      expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'not readable', reason: 'ArazzoNotReadable', parameters: ['place'] });
      expect(hook.result.current.arazzo).not.toBeNull();
      expect(hook.result.current.arazzo!.complete.disabled).toBe(false);
      expect(hook.result.current.documents).toEqual([]);
    });
  });

  describe('answers that come late', () => {
    it('never shows what was built for the previous API with a new one, not even for one render', async () => {
      const hook = setup();
      await buildFromGherkin(hook);
      expect(hook.result.current.documents).toHaveLength(2);
      const next = fakeFoundryApi();
      hook.rerender({ api: next });
      expect(hook.committed.filter(each => each.api === next).map(each => each.documents)).toEqual([0]);
    });

    it('drops a preview of the previous API answered between the render of a new API and its effects', async () => {
      const late = deferred<ScenarioWorkflowsPreview>();
      const old = fakeFoundryApi({ previewScenarioWorkflows: () => late.promise });
      const next = fakeFoundryApi();
      const shown: number[] = [];
      let current: ReturnType<typeof useWorkflowsViewModel> | null = null;
      const Probe = ({ api }: { api: typeof old }) => {
        const viewModel = useWorkflowsViewModel({ api, labels, onOpened: vi.fn(), saveFile: vi.fn(), onRefusal: vi.fn() });
        current = viewModel;
        useLayoutEffect(() => {
          if (api === next) {
            late.resolve(scenarios());
          }
        }, [api]);
        useLayoutEffect(() => {
          shown.push(viewModel.documents.length);
        });
        return null;
      };
      await withoutAct(async ({ render, run }) => {
        await render(createElement(Probe, { api: old }));
        await run(() => current!.ways[0]!.toggle());
        await run(() => current!.gherkin!.contract.choose(contract));
        await run(() => void current!.gherkin!.build.run());
        shown.length = 0;
        await render(createElement(Probe, { api: next }));
      });
      expect(shown.length).toBeGreaterThan(0);
      expect(shown.filter(each => each !== 0)).toEqual([]);
    });

    it('drops a preview answered after the API changed, and lets the new API ask again', async () => {
      const late = deferred<ScenarioWorkflowsPreview>();
      const hook = setup({ previewScenarioWorkflows: () => late.promise });
      open(hook, 0);
      act(() => hook.result.current.gherkin!.contract.choose(contract));
      act(() => hook.result.current.gherkin!.build.run());
      expect(hook.result.current.ways[0]!.disabled).toBe(true);
      const next = fakeFoundryApi({ previewScenarioWorkflows: async () => scenarios() });
      hook.rerender({ api: next });
      expect(hook.result.current.ways[0]!.disabled).toBe(false);
      hook.onRefusal.mockClear();
      await act(async () => late.resolve(scenarios()));
      expect(hook.result.current.documents).toEqual([]);
      expect(hook.onRefusal).not.toHaveBeenCalled();
      await buildFromGherkin(hook);
      expect(hook.result.current.documents).toHaveLength(2);
    });

    it('drops the refusal of a build answered after the screen ended', async () => {
      const late = deferred<TrafficWorkflowsPreview>();
      const hook = setup({ previewTrafficWorkflows: () => late.promise });
      open(hook, 2);
      act(() => hook.result.current.traffic!.contract.choose(contract));
      act(() => hook.result.current.traffic!.build.run());
      hook.unmount();
      hook.onRefusal.mockClear();
      await act(async () => late.reject(new FoundryRefusal('bad header', 'CorrelationHeaderInvalid', [])));
      expect(hook.onRefusal).not.toHaveBeenCalled();
    });

    it('asks once for a build clicked twice', async () => {
      const late = deferred<ScenarioWorkflowsPreview>();
      const previewScenarioWorkflows = vi.fn(() => late.promise);
      const hook = setup({ previewScenarioWorkflows });
      open(hook, 0);
      act(() => hook.result.current.gherkin!.contract.choose(contract));
      const run = hook.result.current.gherkin!.build.run;
      act(() => { run(); run(); });
      expect(previewScenarioWorkflows).toHaveBeenCalledTimes(1);
      await act(async () => late.resolve(scenarios()));
      await waitFor(() => expect(hook.result.current.documents).toHaveLength(2));
    });

    it('shows a refusal of a build, keeping the way open and what was shown before', async () => {
      let refusing = false;
      const hook = setup({
        previewScenarioWorkflows: async () => {
          if (refusing) {
            throw new FoundryRefusal('Not a contract', 'ContractNotReadable', []);
          }
          return scenarios();
        }
      });
      await buildFromGherkin(hook);
      refusing = true;
      open(hook, 0);
      act(() => hook.result.current.gherkin!.contract.choose(other));
      await act(async () => hook.result.current.gherkin!.build.run());
      expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'Not a contract', reason: 'ContractNotReadable', parameters: [] });
      expect(hook.result.current.gherkin!.build.disabled).toBe(false);
      expect(hook.result.current.documents).toHaveLength(2);
    });
  });
});
