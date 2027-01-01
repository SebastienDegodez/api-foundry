import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type ImportedApi, type Proposal } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { useGenerateViewModel, type GenerateViewModelInput } from './useGenerateViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.generate.contract.one': '{0} {1}: {2} operation',
  'ui.generate.contract.many': '{0} {1}: {2} operations',
  'ui.generate.regenerateAi.hint': 'Ask the AI again about every gap',
  'ui.generate.scenarios.checking': 'Reading…',
  'ui.generate.scenarios.one': '{0} scenario',
  'ui.generate.scenarios.many': '{0} scenarios',
  'ui.generate.scenarios.linked.many': 'linked to {0}',
  'ui.generate.scenarios.operations.many': '{0} operations',
  'ui.generate.scenarios.refused': '{0}: {1}',
  'ui.technique.nominal': 'Nominal',
  'ui.ownership.mine': 'My APIs',
  'ui.ownership.common': 'APIs without owner',
  'ui.ownership.all': 'All APIs',
  'ui.ownership.label': 'Label {0}',
  'ui.ownership.commonChip': 'no owner',
  'ui.ownership.commonWarning': '{0} has no owner',
  'ui.ownership.belongsTo': 'belongs to {0}',
  'ui.ownership.belongsToOf': '{0} belongs to the team {1}',
  'ui.microcks.unavailable': 'Microcks does not answer',
  'ui.refusal.MicrocksDown': 'Microcks is down ({0})',
  'ui.trafficContract.file': 'File {0}',
  'ui.trafficContract.algorithms': 'Algorithms: {0}',
  'ui.trafficContract.leftOut': '{0} calls left out'
};

const own: ImportedApi = { name: 'Order API', version: '1.3', owners: ['payments-team'], common: false, mine: true, changeable: true, labels: ['domain=orders'] };
const common: ImportedApi = { name: 'Payment API', version: '2.1', owners: [], common: true, mine: false, changeable: false, labels: [] };
const second: ImportedApi = { ...common, owners: ['payments-team'], common: false, mine: true, changeable: true };
const other: ImportedApi = { name: 'Shipping API', version: '1.0', owners: ['shipping-team'], common: false, mine: false, changeable: false, labels: [] };
const proposal = (proposalId: string): Proposal => ({ proposalId, items: [] });
const feature = (name: string) => new File(['Feature: x'], name);

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}, input: Partial<GenerateViewModelInput> = {}) {
  const onGenerated = vi.fn();
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({
    microcksApis: async () => [own, common, other],
    inspectImportedContract: async (name, version) => ({ apiName: name, apiVersion: version, operations: ['GET /orders', 'POST /orders'] }),
    generate: async () => proposal('p1'),
    ...overrides
  });
  const hook = renderHook(() => useGenerateViewModel({ api, labels, settings: null, onGenerated, onRefusal, ...input }));
  return { ...hook, api, onGenerated, onRefusal };
}

const apisListed = (hook: ReturnType<typeof setup>) => waitFor(() => expect(hook.result.current.contract.apis.length).toBeGreaterThan(0));

async function choose(hook: ReturnType<typeof setup>, index = '0') {
  await apisListed(hook);
  act(() => hook.result.current.contract.chooseApi(index));
  await waitFor(() => expect(hook.result.current.contract.overview).not.toBe(''));
}

describe('useGenerateViewModel', () => {
  describe('with the contract of an events API (AsyncAPI, E1.11)', () => {
    const orders: ImportedApi = { ...own, name: 'orders-events', version: '1.0.0', labels: [], events: true };
    const described = { apiName: 'orders-events', apiVersion: '1.0.0', operations: ['SUBSCRIBE orders/created'], events: true };
    const events = (overrides: Parameters<typeof fakeFoundryApi>[0] = {}) => setup({
      microcksApis: async (asked?: boolean) => (asked ? [own, orders] : [own]),
      inspectImportedContract: async name => (name === orders.name ? described : { apiName: name, apiVersion: '1.3', operations: ['GET /orders'] }),
      inspectContractFile: async () => described,
      ...overrides
    });

    it('offers it among the APIs of Microcks, told apart from the REST ones', async () => {
      const hook = events();
      await apisListed(hook);
      expect(hook.result.current.contract.apis.map(option => option.text)).toEqual(['Order API 1.3', 'orders-events 1.0.0 · ui.generate.api.events']);
    });

    it('sends the techniques that have a meaning for a message, says why the others have none, and never asks the AI', async () => {
      const generate = vi.fn(async () => proposal('p1'));
      const hook = events({ generate });
      await choose(hook, '1');
      const { techniques, contract, actions, scenarios } = hook.result.current;
      expect(contract.origin).toBe('ui.generate.events.origin');
      expect(techniques.items.map(item => [item.code, item.checked])).toEqual([['nominal', true], ['boundary-values', true], ['equivalence-partitions', false]]);
      expect(techniques.toKnowLabel).toBe('ui.generate.events.leftOut');
      expect(techniques.toKnow).toEqual(['ui.generate.events.noStatus', 'ui.generate.events.noInvalid']);
      expect(techniques.valueSources).toBe('ui.generate.events.valueSources');
      expect([actions.regenerateDisabled, actions.regenerateTitle, actions.generateDisabled]).toEqual([true, 'ui.generate.events.noAi', false]);
      expect([scenarios.ready, scenarios.unavailable, scenarios.hint]).toEqual([false, 'ui.generate.events.noScenario', null]);
      expect(hook.result.current.pipelineCommand).toContain('--contract microcks:"orders-events:1.0.0" \\\n  --technique nominal \\\n  --technique boundary-values');

      act(() => actions.generate());
      await waitFor(() => expect(hook.onGenerated).toHaveBeenCalledWith(proposal('p1'), null));
      expect(generate).toHaveBeenCalledWith({ kind: 'imported', name: 'orders-events', version: '1.0.0' }, ['nominal', 'boundary-values'], false);
    });

    it('generates nothing without a technique, the ones of a REST contract kept apart', async () => {
      const hook = events();
      await choose(hook, '1');
      act(() => hook.result.current.techniques.toggle('nominal'));
      act(() => hook.result.current.techniques.toggle('boundary-values'));
      expect(hook.result.current.actions.generateDisabled).toBe(true);
      await choose(hook, '0');
      await waitFor(() => expect(hook.result.current.actions.generateDisabled).toBe(false));
      const { techniques, contract, scenarios, actions } = hook.result.current;
      expect(techniques.items.filter(item => item.checked).map(item => item.code)).toEqual(['nominal', 'declared-error']);
      expect([techniques.toKnow, contract.origin, scenarios.unavailable, techniques.valueSources]).toEqual([[], null, null, 'ui.generate.valueSources.order']);
      expect(actions.regenerateTitle).toBe('Ask the AI again about every gap');
    });

    it('says a technique the team turned off is off, and sends it no more', async () => {
      const algorithms = vi.fn(async () => ({ algorithms: [{ algorithm: 'boundary.values', version: 1, state: 'OFF' as const }], ignored: [] }));
      const generate = vi.fn(async () => proposal('p1'));
      const hook = events({ algorithms, generate });
      await choose(hook, '1');
      await waitFor(() => expect(hook.result.current.techniques.items[1]).toMatchObject({ checked: false, off: 'ui.generate.techniques.off' }));
      expect(hook.result.current.pipelineCommand).not.toContain('boundary-values');
      act(() => hook.result.current.actions.generate());
      await waitFor(() => expect(generate).toHaveBeenCalledWith(expect.anything(), ['nominal'], false));
    });

    it('keeps its techniques when the state the team gives them cannot be read', async () => {
      const hook = events({ algorithms: async () => { throw new Error('down'); } });
      await choose(hook, '1');
      expect(hook.result.current.techniques.items.map(item => item.off)).toEqual([null, null, null]);
      expect(hook.onRefusal).not.toHaveBeenCalledWith(expect.anything());
    });

    it('recognises a contract file, whose scenario files wait for a REST contract', async () => {
      const checkScenarioFile = vi.fn(async (_: unknown, sent: { path: string }) => ({ path: sent.path, scenarios: 1, linkedOperations: 1 }));
      const generate = vi.fn(async () => proposal('p1'));
      const generateFromScenarios = vi.fn();
      const hook = events({ checkScenarioFile, generate, generateFromScenarios });
      await choose(hook, '0');
      act(() => hook.result.current.scenarios.attach([feature('orders.feature')]));
      await waitFor(() => expect(hook.result.current.scenarios.rows[0]?.state).toBe('accepted'));

      act(() => hook.result.current.contract.loadFile(new File(['asyncapi: 2.6.0'], 'orders-events.yaml')));
      await waitFor(() => expect(hook.result.current.contract.origin).toBe('ui.generate.events.origin'));
      expect(hook.result.current.scenarios.rows).toEqual([]);
      expect(checkScenarioFile).toHaveBeenCalledTimes(1);
      act(() => hook.result.current.actions.generate());
      await waitFor(() => expect(generate).toHaveBeenCalled());
      expect(generateFromScenarios).not.toHaveBeenCalled();

      await choose(hook, '0');
      await waitFor(() => expect(hook.result.current.scenarios.rows[0]?.state).toBe('accepted'));
      expect(checkScenarioFile).toHaveBeenCalledTimes(2);
    });
  });

  describe('with the .proto file of a gRPC service (E1.11)', () => {
    const refunds: ImportedApi = { ...own, name: 'acme.payments.v1.RefundService', version: 'v1', labels: [], grpc: true };
    const described = { apiName: refunds.name, apiVersion: 'v1', operations: ['CreateRefund', 'WatchRefunds'], grpc: true };
    const grpc = (overrides: Parameters<typeof fakeFoundryApi>[0] = {}) => setup({
      microcksApis: async () => [own, refunds],
      inspectImportedContract: async () => described,
      inspectContractFile: async () => described,
      ...overrides
    });

    it('says the examples come from the contract, not from the traffic, offers what a .proto file gives, and never asks the AI', async () => {
      const generate = vi.fn(async () => proposal('p1'));
      const hook = grpc({ generate });
      await choose(hook, '1');
      const { techniques, contract, actions, scenarios } = hook.result.current;
      expect(contract.apis.map(option => option.text)).toEqual(['Order API 1.3', 'acme.payments.v1.RefundService v1 · ui.generate.api.grpc']);
      expect(contract.origin).toBe('ui.generate.grpc.origin');
      expect(techniques.items.map(item => [item.code, item.checked])).toEqual([['nominal', true], ['equivalence-partitions', true]]);
      expect([techniques.toKnowLabel, ...techniques.toKnow]).toEqual(['leftOut', 'enumerations', 'streams', 'dispatcher', 'noRule'].map(key => `ui.generate.grpc.${key}`));
      expect(techniques.valueSources).toBe('ui.generate.grpc.valueSources');
      expect([actions.regenerateDisabled, actions.regenerateTitle, actions.generateDisabled]).toEqual([true, 'ui.generate.grpc.noAi', false]);
      expect([scenarios.ready, scenarios.unavailable, scenarios.hint]).toEqual([false, 'ui.generate.grpc.noScenario', null]);

      act(() => actions.generate());
      await waitFor(() => expect(hook.onGenerated).toHaveBeenCalledWith(proposal('p1'), null));
      expect(generate).toHaveBeenCalledWith({ kind: 'imported', name: refunds.name, version: 'v1' }, ['nominal', 'equivalence-partitions'], false);
    });

    it('recognises a .proto file', async () => {
      const hook = grpc();
      act(() => hook.result.current.contract.loadFile(new File(['syntax = "proto3";'], 'refund-service.proto')));
      await waitFor(() => expect(hook.result.current.contract.origin).toBe('ui.generate.grpc.origin'));
    });
  });

  describe('with a GraphQL schema (E1.11)', () => {
    const films: ImportedApi = { ...own, name: 'films-graph', version: '1.0.0', labels: [], graphQl: true };
    const described = { apiName: 'films-graph', apiVersion: '1.0.0', operations: ['QUERY film', 'QUERY films'], graphQl: true };
    const graphQl = (overrides: Parameters<typeof fakeFoundryApi>[0] = {}) => setup({
      microcksApis: async () => [own, films],
      inspectImportedContract: async name => (name === films.name ? described : { apiName: name, apiVersion: '1.3', operations: ['GET /orders'] }),
      inspectContractFile: async () => described,
      ...overrides
    });

    it('asks for one example per value of an enumeration, says the schema has few rules, and never asks the AI', async () => {
      const generate = vi.fn(async () => proposal('p1'));
      const hook = graphQl({ generate });
      await choose(hook, '1');
      const { techniques, contract, actions, scenarios } = hook.result.current;
      expect(contract.apis.map(option => option.text)).toEqual(['Order API 1.3', 'films-graph 1.0.0 · ui.generate.api.graphql']);
      expect(contract.origin).toBe('ui.generate.graphql.origin');
      expect(techniques.items.map(item => [item.code, item.checked])).toEqual([['nominal', true], ['boundary-values', false], ['equivalence-partitions', true]]);
      expect([techniques.toKnowLabel, ...techniques.toKnow]).toEqual(['leftOut', 'fewRules', 'enumerations', 'firstExample', 'noStatus', 'noInvalid'].map(key => `ui.generate.graphql.${key}`));
      expect(techniques.valueSources).toBe('ui.generate.graphql.valueSources');
      expect([actions.regenerateDisabled, actions.regenerateTitle, actions.generateDisabled]).toEqual([true, 'ui.generate.graphql.noAi', false]);
      expect([scenarios.ready, scenarios.unavailable, scenarios.hint]).toEqual([false, 'ui.generate.graphql.noScenario', null]);

      act(() => actions.generate());
      await waitFor(() => expect(hook.onGenerated).toHaveBeenCalledWith(proposal('p1'), null));
      expect(generate).toHaveBeenCalledWith({ kind: 'imported', name: 'films-graph', version: '1.0.0' }, ['nominal', 'equivalence-partitions'], false);
    });

    it('recognises a schema file', async () => {
      const hook = graphQl();
      act(() => hook.result.current.contract.loadFile(new File(['type Query { film: Int }'], 'films.graphql')));
      await waitFor(() => expect(hook.result.current.contract.origin).toBe('ui.generate.graphql.origin'));
      expect(hook.result.current.pipelineCommand).toContain('--contract films.graphql \\\n  --technique nominal \\\n  --technique equivalence-partitions');
    });
  });

  it('lists the APIs of Microcks once the labels are known, the team’s own first', async () => {
    const hook = setup();
    await apisListed(hook);
    const { contract } = hook.result.current;
    expect(contract.filters.map(filter => filter.text)).toEqual(['My APIs', 'APIs without owner', 'All APIs', 'Label domain=orders']);
    expect(contract.apis.map(option => option.text)).toEqual(['Order API 1.3']);
    expect(contract.noneShown).toBe(false);
  });

  it('asks nothing of Microcks before the labels are known', async () => {
    const microcksApis = vi.fn(async () => []);
    renderHook(() => useGenerateViewModel({ api: fakeFoundryApi({ microcksApis }), labels: {}, settings: null, onGenerated: vi.fn(), onRefusal: vi.fn() }));
    await act(async () => {});
    expect(microcksApis).not.toHaveBeenCalled();
  });

  it('says on its own status line that Microcks does not answer, without a refusal', async () => {
    const hook = setup({ microcksApis: async () => { throw new Error(''); } });
    await waitFor(() => expect(hook.result.current.contract.microcksStatus).toBe('Microcks does not answer'));
    expect(hook.onRefusal).not.toHaveBeenCalled();
  });

  it('writes the refusal of Microcks in the language of the page, from its reason and parameters', async () => {
    const hook = setup({ microcksApis: async () => { throw new FoundryRefusal('Microcks est en panne', 'MicrocksDown', ['503']); } });
    await waitFor(() => expect(hook.result.current.contract.microcksStatus).toBe('Microcks is down (503)'));
  });

  it('reads the contract of the API chosen and offers the generation, the AI again too', async () => {
    const hook = setup();
    await apisListed(hook);
    expect(hook.result.current.actions.generateDisabled).toBe(true);
    expect(hook.result.current.scenarios.hint).toBe('chooseContract');
    await choose(hook);
    const { contract, actions, scenarios } = hook.result.current;
    expect(contract.overview).toBe('Order API 1.3: 2 operations');
    expect(contract.chosenIndex).toBe('0');
    expect(contract.ownership).toBeNull();
    expect([actions.generateDisabled, actions.regenerateDisabled]).toEqual([false, false]);
    expect(actions.regenerateTitle).toBe('Ask the AI again about every gap');
    expect(scenarios.ready).toBe(true);
    expect(hook.onRefusal).toHaveBeenCalledWith(null);
  });

  // A4.2 (AC-03): its contract is not even asked for.
  it('neither reads nor changes an API without owner, and says that it has none', async () => {
    const inspectImportedContract = vi.fn();
    const hook = setup({ inspectImportedContract });
    await apisListed(hook);
    act(() => hook.result.current.contract.chooseFilter('common'));
    act(() => hook.result.current.contract.chooseApi('0'));
    const { actions, contract } = hook.result.current;
    expect(contract.ownership).toEqual({ tone: 'common', title: 'Payment API 2.1 has no owner' });
    expect(contract.overview).toBe('');
    expect([actions.generateDisabled, actions.regenerateDisabled, actions.generateTitle]).toEqual([true, true, 'Payment API 2.1 has no owner']);
    expect(inspectImportedContract).not.toHaveBeenCalled();
  });

  it('reads another team’s API but never generates from it, its owner given as the reason', async () => {
    const hook = setup();
    await apisListed(hook);
    act(() => hook.result.current.contract.chooseFilter('all'));
    await choose(hook, '2');
    const { actions, contract } = hook.result.current;
    expect(contract.ownership).toEqual({ tone: 'other', title: 'Shipping API 1.0 belongs to the team shipping-team' });
    expect([actions.generateDisabled, actions.regenerateDisabled]).toEqual([true, true]);
    expect([actions.generateTitle, actions.regenerateTitle]).toEqual(Array(2).fill('Shipping API 1.0 belongs to the team shipping-team'));
  });

  it('forgets the API chosen when the filter changes', async () => {
    const hook = setup();
    await choose(hook);
    act(() => hook.result.current.contract.chooseFilter('common'));
    const { contract, actions, scenarios } = hook.result.current;
    expect([contract.chosenIndex, contract.overview, contract.apis.map(option => option.text)])
      .toEqual(['', '', ['Payment API 2.1 · no owner']]);
    expect([actions.generateDisabled, scenarios.ready]).toEqual([true, false]);
  });

  it('says so when a filter keeps no API', async () => {
    const hook = setup({ microcksApis: async () => [other] });
    await waitFor(() => expect(hook.result.current.contract.noneShown).toBe(true));
  });

  it('reads the contract of a file, forgetting the API chosen, and shows the refusal of a contract it cannot read', async () => {
    const inspectContractFile = vi.fn(async (file: File) => ({ apiName: file.name, apiVersion: '0.9', operations: ['GET /claims'] }));
    const hook = setup({ inspectContractFile });
    await choose(hook);
    act(() => hook.result.current.contract.loadFile(feature('claims.yaml')));
    await waitFor(() => expect(hook.result.current.contract.overview).toBe('claims.yaml 0.9: 1 operation'));
    expect(hook.result.current.contract.chosenIndex).toBe('');
    expect(hook.result.current.pipelineCommand).toContain('--contract claims.yaml');

    inspectContractFile.mockRejectedValueOnce(new FoundryRefusal('Not REST', 'NotRest'));
    act(() => hook.result.current.contract.loadFile(feature('events.yaml')));
    await waitFor(() => expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'Not REST', reason: 'NotRest', parameters: [] }));
    expect(hook.result.current.contract.overview).toBe('');
    expect(hook.result.current.actions.generateDisabled).toBe(true);
    act(() => hook.result.current.contract.loadFile(null));
    expect(hook.result.current.contract.overview).toBe('');
  });

  it('writes the same run as a pipeline command', async () => {
    const hook = setup();
    expect(hook.result.current.pipelineCommand).toBe(
      'foundry generate \\\n  --contract <file> \\\n  --technique nominal \\\n  --technique declared-error \\\n  --out zip');
    await choose(hook);
    act(() => hook.result.current.techniques.toggle('nominal'));
    act(() => hook.result.current.techniques.toggle('boundary-values'));
    expect(hook.result.current.pipelineCommand).toBe(
      'foundry generate \\\n  --contract microcks:"Order API:1.3" \\\n  --technique declared-error \\\n  --technique boundary-values \\\n  --out zip');
    expect(hook.result.current.techniques.items.map(item => [item.code, item.checked]).slice(0, 3))
      .toEqual([['nominal', false], ['declared-error', true], ['boundary-values', true]]);
  });

  it('shows the seed of the team space, or a dash', () => {
    expect(setup().result.current.techniques.seed).toBe('—');
    expect(setup({}, { settings: { teamSpace: 'acme-payments', seed: 'seed-42' } }).result.current.techniques.seed).toBe('seed-42');
  });

  describe('the generation', () => {
    it('sends the techniques ticked, then hands over the proposal with how to ask the AI again', async () => {
      const generate = vi.fn(async () => proposal('p1'));
      const hook = setup({ generate });
      await choose(hook);
      act(() => hook.result.current.actions.generate());
      await waitFor(() => expect(hook.onGenerated).toHaveBeenCalled());
      expect(generate).toHaveBeenCalledWith({ kind: 'imported', name: 'Order API', version: '1.3' }, ['nominal', 'declared-error'], false);
      const [created, known] = hook.onGenerated.mock.calls[0]!;
      expect(created).toEqual(proposal('p1'));
      expect(known.proposalId).toBe('p1');

      generate.mockResolvedValueOnce(proposal('p2'));
      expect(await known.regenerate()).toEqual(proposal('p2'));
      expect(generate).toHaveBeenLastCalledWith({ kind: 'imported', name: 'Order API', version: '1.3' }, ['nominal', 'declared-error'], true);
    });

    it('asks the AI again at once from « Regenerate AI »', async () => {
      const generate = vi.fn(async () => proposal('p3'));
      const hook = setup({ generate });
      await choose(hook);
      act(() => hook.result.current.actions.regenerate());
      await waitFor(() => expect(hook.onGenerated).toHaveBeenCalled());
      expect(generate).toHaveBeenCalledWith(expect.anything(), ['nominal', 'declared-error'], true);
    });

    it('never sends two generations on a double click, and waits for the answer', async () => {
      let answer: (value: Proposal) => void = () => {};
      const generate = vi.fn(() => new Promise<Proposal>(resolve => { answer = resolve; }));
      const hook = setup({ generate });
      await choose(hook);
      act(() => { hook.result.current.actions.generate(); hook.result.current.actions.regenerate(); });
      expect(generate).toHaveBeenCalledTimes(1);
      expect([hook.result.current.actions.generateDisabled, hook.result.current.actions.regenerateDisabled]).toEqual([true, true]);
      await act(async () => answer(proposal('p1')));
      expect(hook.result.current.actions.generateDisabled).toBe(false);
    });

    it('shows the refusal of Foundry and offers the generation again', async () => {
      const hook = setup({ generate: async () => { throw new FoundryRefusal('Not yours', 'ApiOwnedByAnotherTeam', ['x']); } });
      await choose(hook);
      act(() => hook.result.current.actions.generate());
      await waitFor(() => expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'Not yours', reason: 'ApiOwnedByAnotherTeam', parameters: ['x'] }));
      expect(hook.onGenerated).not.toHaveBeenCalled();
      expect(hook.result.current.actions.generateDisabled).toBe(false);
    });

    it('does nothing without a contract', async () => {
      const generate = vi.fn(async () => proposal('never'));
      const hook = setup({ generate });
      await apisListed(hook);
      act(() => hook.result.current.actions.generate());
      expect(generate).not.toHaveBeenCalled();
      expect(hook.onGenerated).not.toHaveBeenCalled();
    });
  });

  describe('the Gherkin scenarios', () => {
    const summary = { path: 'a.feature', scenarios: 3, linkedOperations: 2 };

    it('read each file against the chosen contract before it is sent, and say what it holds', async () => {
      const checkScenarioFile = vi.fn(async () => summary);
      const hook = setup({ checkScenarioFile });
      await choose(hook);
      act(() => hook.result.current.scenarios.attach([feature('a.feature')]));
      expect(hook.result.current.scenarios.rows).toEqual([{ path: 'a.feature', state: 'checking', chosen: true, summary: 'Reading…' }]);
      expect(hook.result.current.actions.generateDisabled).toBe(true);
      await waitFor(() => expect(hook.result.current.scenarios.rows[0]?.state).toBe('accepted'));
      expect(hook.result.current.scenarios.rows[0]?.summary).toBe('3 scenarios · linked to 2 operations');
      expect(checkScenarioFile).toHaveBeenCalledWith({ kind: 'imported', name: 'Order API', version: '1.3' },
        { file: expect.any(File), path: 'a.feature' });
      expect(hook.result.current.scenarios.inputKey).toBe(1);
    });

    it('send the generation from the scenarios, without asking the AI again, the techniques said to come from them', async () => {
      const generateFromScenarios = vi.fn(async () => ({
        proposal: proposal('s1'), coverage: { links: [], orphanReferences: [], uncoveredScenarios: [] }
      }));
      const generate = vi.fn(async () => proposal('never'));
      const hook = setup({ checkScenarioFile: async () => summary, generateFromScenarios, generate });
      await choose(hook);
      act(() => hook.result.current.scenarios.attach([feature('a.feature')]));
      await waitFor(() => expect(hook.result.current.actions.generateDisabled).toBe(false));
      expect(hook.result.current.scenarios.hint).toBe('techniques');
      expect(hook.result.current.actions.regenerateDisabled).toBe(true);
      act(() => hook.result.current.actions.generate());
      await waitFor(() => expect(hook.onGenerated).toHaveBeenCalledWith(proposal('s1'), null));
      expect(generateFromScenarios).toHaveBeenCalledWith({ kind: 'imported', name: 'Order API', version: '1.3' },
        [{ file: expect.any(File), path: 'a.feature' }]);
      expect(generate).not.toHaveBeenCalled();
    });

    it('leave a file unticked out of the generation, and offer the AI again when none is sent', async () => {
      const hook = setup({ checkScenarioFile: async () => summary });
      await choose(hook);
      act(() => hook.result.current.scenarios.attach([feature('a.feature')]));
      await waitFor(() => expect(hook.result.current.scenarios.rows[0]?.state).toBe('accepted'));
      act(() => hook.result.current.scenarios.toggle('a.feature'));
      expect(hook.result.current.scenarios.rows[0]?.chosen).toBe(false);
      expect(hook.result.current.actions.regenerateDisabled).toBe(false);
      expect(hook.result.current.scenarios.hint).toBeNull();
    });

    it('show the refusal of a file, which is never sent', async () => {
      const hook = setup({ checkScenarioFile: async () => { throw new FoundryRefusal('No scenario', 'Other'); } });
      await choose(hook);
      act(() => hook.result.current.scenarios.attach([feature('a.feature')]));
      await waitFor(() => expect(hook.result.current.scenarios.rows[0]?.state).toBe('refused'));
      expect(hook.result.current.scenarios.rows[0]?.summary).toBe('a.feature: No scenario');
      expect(hook.result.current.actions.generateDisabled).toBe(false);
    });

    it('read the files again against the next contract, and keep only the answer of the latest check', async () => {
      type Summary = { path: string; scenarios: number; linkedOperations: number };
      const answers: ((answer: Summary) => void)[] = [];
      const checkScenarioFile = vi.fn(() => new Promise<Summary>(resolve => { answers.push(resolve); }));
      const hook = setup({ checkScenarioFile, microcksApis: async () => [own, second] });
      await choose(hook);
      act(() => hook.result.current.scenarios.attach([feature('a.feature')]));
      await choose(hook, '1');
      expect(checkScenarioFile).toHaveBeenCalledTimes(2);
      await act(async () => answers[1]!({ ...summary, scenarios: 5 }));
      await act(async () => answers[0]!({ ...summary, scenarios: 1 }));
      expect(hook.result.current.scenarios.rows[0]?.summary).toBe('5 scenarios · linked to 2 operations');
    });

    it('drop the answer of a contract chosen before another one, or before a file', async () => {
      type Overview = { apiName: string; apiVersion: string; operations: string[] };
      const answers: Record<string, (answer: Overview) => void> = {};
      const inspectImportedContract = vi.fn((name: string) => new Promise<Overview>(resolve => { answers[name] = resolve; }));
      const hook = setup({ inspectImportedContract, microcksApis: async () => [own, second] });
      await apisListed(hook);
      act(() => hook.result.current.contract.chooseApi('0'));
      act(() => hook.result.current.contract.chooseApi('1'));
      await act(async () => answers['Payment API']!({ apiName: 'Payment API', apiVersion: '2.1', operations: ['GET /payments'] }));
      await act(async () => answers['Order API']!({ apiName: 'Order API', apiVersion: '1.3', operations: ['GET /orders', 'POST /orders'] }));
      expect(hook.result.current.contract.overview).toBe('Payment API 2.1: 1 operation');
      expect(hook.result.current.actions.generateDisabled).toBe(false);
    });

    it('drop the answer of a contract chosen before a file', async () => {
      let answer: (overview: { apiName: string; apiVersion: string; operations: string[] }) => void = () => undefined;
      const inspectImportedContract = vi.fn(() => new Promise<{ apiName: string; apiVersion: string; operations: string[] }>(resolve => { answer = resolve; }));
      const inspectContractFile = vi.fn(async () => ({ apiName: 'File API', apiVersion: '1', operations: ['GET /f'] }));
      const hook = setup({ inspectImportedContract, inspectContractFile });
      await apisListed(hook);
      act(() => hook.result.current.contract.chooseApi('0'));
      act(() => hook.result.current.contract.loadFile(new File(['openapi'], 'f.yaml')));
      await waitFor(() => expect(hook.result.current.contract.overview).toBe('File API 1: 1 operation'));
      await act(async () => answer({ apiName: 'Order API', apiVersion: '1.3', operations: ['GET /orders'] }));
      expect(hook.result.current.contract.overview).toBe('File API 1: 1 operation');
    });

    it('refuse the files beyond the bound without reading them', async () => {
      const checkScenarioFile = vi.fn(async () => summary);
      const hook = setup({ checkScenarioFile });
      await choose(hook);
      act(() => hook.result.current.scenarios.attach(Array.from({ length: 21 }, (_, rank) => feature(`${rank}.feature`))));
      await waitFor(() => expect(hook.result.current.scenarios.rows.filter(row => row.state === 'accepted')).toHaveLength(20));
      expect(hook.result.current.scenarios.rows.at(-1)?.state).toBe('refused');
      expect(checkScenarioFile).toHaveBeenCalledTimes(20);
    });
  });

  describe('the contract from traffic', () => {
    const preview = {
      contract: {
        flow: 'orders-svc', algorithms: ['schema.inference v1'], toConfirm: [], leftOut: 3, unread: [], document: 'openapi: 3.1.0',
        operations: [{ method: 'POST', path: '/orders', calls: 2, fields: [] }]
      },
      file: 'orders-svc.yaml', digest: 'abc', checks: { deliverable: true, checks: [] }, proposal: 'abc'
    };

    it('lists the flows without contract once, when the kind is chosen', async () => {
      const trafficBindings = vi.fn(async () => ({ apis: [], unmatched: [{ service: 'orders-svc', exchanges: 2 }], unlisted: 0, unreached: [] }));
      const hook = setup({ trafficBindings });
      act(() => hook.result.current.chooseKind('traffic-contract'));
      await waitFor(() => expect(hook.result.current.traffic.flows).toEqual(['orders-svc']));
      act(() => hook.result.current.chooseKind('contract-examples'));
      act(() => hook.result.current.chooseKind('traffic-contract'));
      expect(hook.result.current.kind).toBe('traffic-contract');
      expect(trafficBindings).toHaveBeenCalledTimes(1);
    });

    it('asks the bindings once when the radio and its card both choose the kind', async () => {
      const trafficBindings = vi.fn(async () => ({ apis: [], unmatched: [], unlisted: 0, unreached: [] }));
      const hook = setup({ trafficBindings });
      act(() => {
        hook.result.current.chooseKind('traffic-contract');
        hook.result.current.chooseKind('traffic-contract');
      });
      await waitFor(() => expect(hook.result.current.traffic.noFlow).toBe(true));
      expect(trafficBindings).toHaveBeenCalledTimes(1);
    });

    it('says when there is no flow without contract', async () => {
      const hook = setup();
      act(() => hook.result.current.chooseKind('traffic-contract'));
      await waitFor(() => expect(hook.result.current.traffic.noFlow).toBe(true));
    });

    it('shows the refusal when the flows cannot be read, and asks again next time', async () => {
      const trafficBindings = vi.fn().mockRejectedValueOnce(new Error('down')).mockResolvedValue({ apis: [], unmatched: [], unlisted: 0, unreached: [] });
      const hook = setup({ trafficBindings });
      act(() => hook.result.current.chooseKind('traffic-contract'));
      await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith({ message: 'down' }));
      expect(hook.result.current.traffic.noFlow).toBe(false);
      act(() => hook.result.current.chooseKind('contract-examples'));
      act(() => hook.result.current.chooseKind('traffic-contract'));
      await waitFor(() => expect(trafficBindings).toHaveBeenCalledTimes(2));
    });

    it('drops the preview of a flow once another is chosen', async () => {
      let answer: (answer: typeof preview) => void = () => undefined;
      const previewTrafficContract = vi.fn(() => new Promise<typeof preview>(resolve => { answer = resolve; }));
      const hook = setup({ previewTrafficContract });
      act(() => hook.result.current.traffic.selectFlow('orders-svc'));
      act(() => hook.result.current.traffic.previewContract());
      act(() => hook.result.current.traffic.selectFlow('other-svc'));
      await act(async () => answer(preview));
      expect(hook.result.current.traffic.preview).toBeNull();
    });

    it('previews the flow chosen, then offers its file as previewed; another flow forgets the preview', async () => {
      const previewTrafficContract = vi.fn(async () => preview);
      const hook = setup({ previewTrafficContract });
      expect(hook.result.current.traffic.previewDisabled).toBe(true);
      act(() => hook.result.current.traffic.selectFlow('orders-svc'));
      expect(hook.result.current.traffic.previewDisabled).toBe(false);
      act(() => hook.result.current.traffic.previewContract());
      await waitFor(() => expect(hook.result.current.traffic.preview).not.toBeNull());
      const { traffic } = hook.result.current;
      expect(previewTrafficContract).toHaveBeenCalledWith('orders-svc');
      expect(traffic.preview).toMatchObject({ title: 'File orders-svc.yaml', algorithms: 'Algorithms: schema.inference v1',
        leftOut: '3 calls left out', document: 'openapi: 3.1.0' });
      expect(traffic.preview?.operations.map(operation => operation.key)).toEqual(['POST /orders']);
      expect(traffic.download).toBe('http://foundry/api/traffic/contracts/file?flow=orders-svc&previewed=abc');
      act(() => hook.result.current.traffic.selectFlow(''));
      expect(hook.result.current.traffic.preview).toBeNull();
    });

    it('offers no download for a document that fails the checks or holds no operation', async () => {
      const hook = setup({ previewTrafficContract: async () => ({ ...preview, checks: { deliverable: false, checks: [] } }) });
      act(() => hook.result.current.traffic.selectFlow('orders-svc'));
      act(() => hook.result.current.traffic.previewContract());
      await waitFor(() => expect(hook.result.current.traffic.preview).not.toBeNull());
      expect(hook.result.current.traffic.download).toBeNull();
    });

    it('shows the refusal of a flow that no longer exists', async () => {
      const hook = setup({ previewTrafficContract: async () => { throw new FoundryRefusal('Gone', 'TrafficFlowNotFound', ['orders-svc']); } });
      act(() => hook.result.current.traffic.selectFlow('orders-svc'));
      act(() => hook.result.current.traffic.previewContract());
      await waitFor(() => expect(hook.onRefusal).toHaveBeenLastCalledWith({ message: 'Gone', reason: 'TrafficFlowNotFound', parameters: ['orders-svc'] }));
    });
  });

  describe('an API found by the search of the top bar', () => {
    it('is chosen as soon as Microcks listed it, among all its APIs, once', async () => {
      const inspectImportedContract = vi.fn(async (name: string, version: string) => ({ apiName: name, apiVersion: version, operations: [] }));
      const picked = { name: 'Shipping API', version: '1.0' };
      const hook = setup({ inspectImportedContract }, { picked });
      await waitFor(() => expect(hook.result.current.contract.overview).toBe('Shipping API 1.0: 0 operations'));
      expect([hook.result.current.contract.filter, hook.result.current.contract.chosenIndex, hook.result.current.kind])
        .toEqual(['all', '2', 'contract-examples']);
      hook.rerender();
      expect(inspectImportedContract).toHaveBeenCalledTimes(1);
    });

    it('is left alone when Microcks does not list it', async () => {
      const hook = setup({}, { picked: { name: 'Unknown API', version: '9' } });
      await apisListed(hook);
      expect(hook.result.current.contract.chosenIndex).toBe('');
    });
  });

  describe('the table of the APIs and their protocols', () => {
    const rest = (count: number) => Array.from({ length: count }, (_, index) =>
      ({ name: `API ${String(index + 1).padStart(2, '0')}`, version: '1.0', protocol: 'REST', owner: { kind: 'common' as const, teams: [] } }));
    const catalogue = (count: number) => async () =>
      ({ apis: rest(count), verifiedAt: '2026-12-13T22:18:00Z', ageMinutes: 0, stale: false, protocols: ['REST'], recentChanges: [] });

    it('are read from the whole catalogue, every team’s', async () => {
      const read = vi.fn(catalogue(2));
      const hook = setup({ catalogue: read });
      await waitFor(() => expect(hook.result.current.protocols.rows.map(row => row.api)).toEqual(['API 01 1.0', 'API 02 1.0']));
      expect(read).toHaveBeenCalledWith({ scope: 'all', protocol: null });
    });

    it('are said unreadable when Foundry refuses the catalogue, the rest of the screen left as it is', async () => {
      const hook = setup({ catalogue: async () => { throw new FoundryRefusal('Down', 'MicrocksDown', ['x']); } });
      await waitFor(() => expect(hook.result.current.protocols.status).toBe('ui.generate.protocols.apis.unread'));
      await apisListed(hook);
      expect(hook.onRefusal).not.toHaveBeenCalled();
    });

    it('turn a page at a time, never past the last one', async () => {
      const hook = setup({ catalogue: catalogue(7) });
      await waitFor(() => expect(hook.result.current.protocols.next).toBe(true));
      act(() => hook.result.current.turnProtocolPage(1));
      expect(hook.result.current.protocols.rows.map(row => row.api)).toEqual(['API 06 1.0', 'API 07 1.0']);
      act(() => hook.result.current.turnProtocolPage(1));
      expect(hook.result.current.protocols.page).toBe(1);
      act(() => hook.result.current.turnProtocolPage(-1));
      expect(hook.result.current.protocols.page).toBe(0);
    });
  });

  describe('the techniques the team switched off', () => {
    const algorithmsWithBoundaryValuesOnAndOthers = (state: 'ON' | 'OFF') => ({
      algorithms: [
        { algorithm: 'equivalence.partitions', version: 1, state },
        { algorithm: 'boundary.values', version: 1, state: 'ON' as const },
        { algorithm: 'state.transitions', version: 1, state }
      ],
      ignored: []
    });
    const techniqueStates = (hook: ReturnType<typeof setup>) =>
      hook.result.current.techniques.items.map(item => [item.code, item.checked, item.off !== null]).slice(2);

    it('are unchecked, not selectable and left out of the generation and of the pipeline command', async () => {
      let answer = (_: ReturnType<typeof algorithmsWithBoundaryValuesOnAndOthers>) => {};
      const generate = vi.fn(async () => proposal('p1'));
      const hook = setup({ algorithms: () => new Promise(resolve => (answer = resolve)), generate });
      await choose(hook);
      act(() => hook.result.current.techniques.toggle('boundary-values'));
      act(() => hook.result.current.techniques.toggle('equivalence-partitions'));
      await act(async () => answer(algorithmsWithBoundaryValuesOnAndOthers('OFF')));

      expect(techniqueStates(hook)).toEqual([
        ['boundary-values', true, false],
        ['equivalence-partitions', false, true],
        ['state-transitions', false, true]
      ]);
      expect(hook.result.current.pipelineCommand).not.toContain('equivalence-partitions');
      await act(async () => hook.result.current.actions.generate());
      expect(generate).toHaveBeenCalledWith(expect.anything(), ['nominal', 'declared-error', 'boundary-values'], false);
    });

    it('are offered as before when the algorithms cannot be read', async () => {
      const algorithms = vi.fn(async () => { throw new FoundryRefusal('Down', 'Unavailable', []); });
      const hook = setup({ algorithms });
      await apisListed(hook);
      await waitFor(() => expect(algorithms).toHaveBeenCalled());

      expect(techniqueStates(hook)).toEqual([
        ['boundary-values', false, false],
        ['equivalence-partitions', false, false],
        ['state-transitions', false, false]
      ]);
      expect(hook.onRefusal).not.toHaveBeenCalled();
    });
  });
});
