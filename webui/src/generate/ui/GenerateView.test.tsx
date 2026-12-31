import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { readerGiven } from '../../testing/readerGiven';
import { GenerateView } from './GenerateView';
import type { GenerateViewModel } from './useGenerateViewModel';

const noop = () => {};

const viewModel: GenerateViewModel = {
  label: key => `[${key}]`,
  kind: 'contract-examples',
  chooseKind: noop,
  needs: [{ key: 'contractExamples', result: 'Examples from a contract', cells: ['required', 'none', 'none', 'no'], goes: 'examples' }],
  protocols: {
    rows: [
      { key: 'API Pastry 2.0', api: 'API Pastry 2.0', protocol: 'REST', tone: 'rest', contract: 'OpenAPI 3.x',
        fromContract: { yes: true, text: 'yes', detail: '' }, fromTraffic: { yes: false, text: 'set aside', detail: 'bodies' },
        workflow: { yes: true, text: 'yes' } },
      { key: 'Catalog 2.0', api: 'Catalog 2.0', protocol: 'GRAPHQL', tone: 'graphql', contract: 'GraphQL schema',
        fromContract: { yes: true, text: 'yes', detail: '' }, fromTraffic: { yes: true, text: 'yes', detail: '' },
        workflow: { yes: false, text: 'no' } }
    ],
    status: '', paged: true, page: 0, pages: 3, previous: false, next: true, range: '1–5 of 12'
  } as GenerateViewModel['protocols'],
  turnProtocolPage: noop,
  traffic: {
    flow: '', flows: [], noFlow: false, previewDisabled: true, preview: null, download: null, selectFlow: noop, previewContract: noop
  },
  actions: {
    api: null, regenerateDisabled: true, regenerateTitle: 'Ask again', generateDisabled: false, generateTitle: '', generate: noop, regenerate: noop
  },
  contract: {
    filter: 'mine',
    filters: [{ value: 'mine', text: 'My APIs' }, { value: 'all', text: 'All APIs' }],
    chooseFilter: noop,
    apis: [{ value: '0', text: 'Order API 1.3' }],
    chosenIndex: '',
    chooseApi: noop,
    noneShown: false,
    ownership: null,
    microcksStatus: '',
    overview: '',
    origin: null,
    fileInputKey: 0,
    loadFile: noop
  },
  scenarios: { rows: [], ready: false, unavailable: null, hint: 'chooseContract', inputKey: 0, attach: noop, toggle: noop },
  techniques: {
    items: [{ code: 'nominal', label: 'Nominal', checked: true, off: null }, { code: 'boundary-values', label: 'Boundary values', checked: false, off: null }],
    toggle: noop,
    toKnowLabel: 'What is not generated', toKnow: [],
    valueSources: 'contract → AI',
    seed: 'seed-42'
  },
  pipelineCommand: 'foundry generate \\\n  --contract <file>'
};

afterEach(cleanup);

describe('GenerateView', () => {
  it('says, for the contract of an events API, where the examples come from and what is not generated, with why', () => {
    render(<GenerateView viewModel={{
      ...viewModel,
      contract: { ...viewModel.contract, overview: 'orders-events 1.0.0: 2 operations', origin: 'From the contract, not from traffic' },
      scenarios: { ...viewModel.scenarios, unavailable: 'No scenario for messages', hint: null },
      techniques: {
        ...viewModel.techniques,
        items: [{ code: 'nominal', label: 'Nominal', checked: true, off: null }, { code: 'boundary-values', label: 'Boundary values', checked: false, off: 'turned off by your team' }],
        toKnowLabel: 'What is not generated', toKnow: ['No HTTP status', 'No invalid message']
      }
    }} />);
    expect(screen.getByRole('note').textContent).toBe('From the contract, not from traffic');
    expect(screen.getByText('No scenario for messages')).toBeTruthy();
    const files = screen.getByLabelText('[ui.generate.scenarios.files]') as HTMLInputElement;
    expect(files.disabled).toBe(true);
    const off = screen.getByRole('checkbox', { name: 'Boundary values · turned off by your team' }) as HTMLInputElement;
    expect([off.disabled, off.checked]).toEqual([true, false]);
    expect((screen.getByRole('checkbox', { name: 'Nominal' }) as HTMLInputElement).disabled).toBe(false);
    const leftOut = within(screen.getByRole('list', { name: 'What is not generated' }));
    expect(leftOut.getAllByRole('listitem').map(item => item.textContent)).toEqual(['No HTTP status', 'No invalid message']);
  });

  it('takes the .proto file of a gRPC service', () => {
    render(<GenerateView viewModel={viewModel} />);
    expect((screen.getByLabelText('[ui.contract]') as HTMLInputElement).accept.split(',')).toEqual(expect.arrayContaining(['.proto', '.graphql', '.graphqls', '.gql']));
  });

  it('says none of it for a REST contract', () => {
    render(<GenerateView viewModel={viewModel} />);
    expect(screen.queryByRole('note')).toBeNull();
    expect(screen.queryByRole('list', { name: 'What is not generated' })).toBeNull();
    expect(screen.getByText('contract → AI')).toBeTruthy();
  });

  it('turns the whole table a page at a time, the first page offering no previous one', () => {
    const turnProtocolPage = vi.fn();
    render(<GenerateView viewModel={{ ...viewModel, turnProtocolPage }} />);
    const pager = within(screen.getByRole('group', { name: '[ui.generate.protocols.apis.pages]' }));
    expect(pager.getByText('1–5 of 12')).toBeTruthy();
    expect((pager.getByRole('button', { name: '[ui.generate.protocols.apis.previous]' }) as HTMLButtonElement).disabled).toBe(true);
    fireEvent.click(pager.getByRole('button', { name: '[ui.generate.protocols.apis.next]' }));
    expect(turnProtocolPage).toHaveBeenCalledWith(1);
  });

  it('says why the table has no row, without a table nor a pager', () => {
    const empty = { ...viewModel.protocols, rows: [], status: 'No API in Microcks', paged: false };
    const { container } = render(<GenerateView viewModel={{ ...viewModel, protocols: empty }} />);
    expect(container.querySelector('#protocols .no-api')?.textContent).toBe('No API in Microcks');
    expect(container.querySelector('#protocols table')).toBeNull();
    expect(screen.queryByRole('group', { name: '[ui.generate.protocols.apis.pages]' })).toBeNull();
  });

  it('writes the zones with their ids', () => {
    const { container } = render(<GenerateView viewModel={viewModel} />);
    expect(screen.getByRole('heading', { level: 2, name: '[ui.generate.heading]' })).toBeTruthy();
    expect(container.querySelector('#generation-needs tr[data-result="contractExamples"]')?.textContent)
      .toContain('Examples from a contract');
    expect([...container.querySelectorAll('#protocols tbody tr')].map(row => row.getAttribute('data-api')))
      .toEqual(['API Pastry 2.0', 'Catalog 2.0']);
    expect(container.querySelector('#protocols tr[data-api="API Pastry 2.0"] .protocol.rest')?.textContent).toBe('REST');
    expect(container.querySelector('#protocols tr[data-api="API Pastry 2.0"] .yes')?.textContent).toBe('✓ yes');
    expect(container.querySelector('#protocols .aside + .detail')?.textContent).toBe('bodies');
    expect(container.querySelector('#protocols tr[data-api="Catalog 2.0"] .workflow')?.textContent).toBe('no');
    expect(container.querySelectorAll('#protocols th')).toHaveLength(6);
    expect(container.querySelector('#techniques legend')?.textContent).toBe('[ui.techniques]');
    expect(container.querySelector('.seed')?.textContent).toBe('seed-42');
    expect(container.querySelector('pre.command')?.textContent).toContain('--contract <file>');
    expect(container.querySelector('#microcks-api')?.textContent).toContain('Order API 1.3');
    expect(container.querySelector('#traffic-flow')).toBeNull();
  });

  it('offers the two generation buttons by their ids, the AI again disabled with its reason', () => {
    const { container } = render(<GenerateView viewModel={viewModel} />);
    const regenerate = container.querySelector('#regenerate-ai') as HTMLButtonElement;
    const generate = container.querySelector('#generate') as HTMLButtonElement;
    expect([regenerate.disabled, regenerate.title, regenerate.textContent]).toEqual([true, 'Ask again', '[ui.generate.regenerateAi]']);
    expect([generate.disabled, generate.textContent]).toEqual([false, '[ui.generate]']);
  });

  it('hands every action to the ViewModel', () => {
    const actions = { ...viewModel.actions, regenerateDisabled: false, generate: vi.fn(), regenerate: vi.fn() };
    const chooseKind = vi.fn();
    const chooseApi = vi.fn();
    const chooseFilter = vi.fn();
    const loadFile = vi.fn();
    const toggle = vi.fn();
    const { container } = render(
      <GenerateView viewModel={{
        ...viewModel, chooseKind, actions,
        contract: { ...viewModel.contract, chooseApi, chooseFilter, loadFile },
        techniques: { ...viewModel.techniques, toggle }
      }} />
    );
    fireEvent.click(container.querySelector('#generate') as HTMLElement);
    fireEvent.click(container.querySelector('#regenerate-ai') as HTMLElement);
    fireEvent.change(container.querySelector('#microcks-api') as HTMLElement, { target: { value: '0' } });
    fireEvent.change(container.querySelector('#microcks-filter') as HTMLElement, { target: { value: 'all' } });
    fireEvent.click(container.querySelector('input[value="traffic-contract"]') as HTMLElement);
    fireEvent.click(within(container.querySelector('#techniques') as HTMLElement).getAllByRole('checkbox')[1] as HTMLElement);
    fireEvent.change(container.querySelector('#contract') as HTMLElement,
      { target: { files: [new File(['x'], 'claims.yaml')] } });
    expect(actions.generate).toHaveBeenCalledOnce();
    expect(actions.regenerate).toHaveBeenCalledOnce();
    expect(chooseApi).toHaveBeenCalledWith('0');
    expect(chooseFilter).toHaveBeenCalledWith('all');
    expect(chooseKind).toHaveBeenCalledWith('traffic-contract');
    expect(toggle).toHaveBeenCalledWith('boundary-values');
    expect(loadFile.mock.calls[0]?.[0]).toBeInstanceOf(File);
  });

  it('writes the ownership note, the status and the contract overview', () => {
    const { container } = render(
      <GenerateView viewModel={{ ...viewModel, contract: { ...viewModel.contract, ownership: { tone: 'other', title: 'Belongs to shipping-team' },
        microcksStatus: 'Microcks does not answer', overview: 'Order API 1.3: 2 operations', noneShown: true } }} />
    );
    expect(container.querySelector('#api-ownership.ownership.other')?.textContent).toBe('Belongs to shipping-team');
    expect(container.querySelector('#api-ownership')?.getAttribute('role')).toBe('note');
    expect(container.querySelector('#microcks-status')?.textContent).toBe('Microcks does not answer');
    expect(container.querySelector('#overview')?.textContent).toBe('Order API 1.3: 2 operations');
    expect(container.querySelector('#microcks-empty')?.textContent).toBe('[ui.ownership.none]');
  });

  it('writes each scenario file by its state: reading, accepted with its tick, refused with an alert', () => {
    const toggle = vi.fn();
    const rows = [
      { path: 'a.feature', state: 'checking', chosen: true, summary: 'Reading…' },
      { path: 'b.feature', state: 'accepted', chosen: true, summary: '3 scenarios' },
      { path: 'c.yaml', state: 'refused', chosen: false, summary: 'c.yaml: no scenario' }
    ];
    const { container } = render(
      <GenerateView viewModel={{ ...viewModel, scenarios: { ...viewModel.scenarios, rows, ready: true, hint: 'techniques', toggle } }} />
    );
    const files = container.querySelector('#scenario-files') as HTMLElement;
    expect(files.querySelector('li[data-feature="a.feature"].checking .feature-summary')?.textContent).toBe('Reading…');
    const accepted = files.querySelector('li[data-feature="b.feature"].accepted') as HTMLElement;
    expect((within(accepted).getByRole('checkbox') as HTMLInputElement).checked).toBe(true);
    fireEvent.click(within(accepted).getByRole('checkbox'));
    expect(toggle).toHaveBeenCalledWith('b.feature');
    const refused = files.querySelector('li[data-feature="c.yaml"].refused') as HTMLElement;
    expect(refused.querySelector('.feature-path')?.textContent).toBe('c.yaml');
    expect(refused.querySelector('.feature-refusal')?.getAttribute('role')).toBe('alert');
    expect((container.querySelector('#features') as HTMLInputElement).disabled).toBe(false);
    expect(container.querySelector('#scenarios-techniques')?.textContent).toBe('[ui.generate.scenarios.techniques]');
  });

  it('attaches the files picked, once the contract is read', () => {
    const attach = vi.fn();
    const { container } = render(
      <GenerateView viewModel={{ ...viewModel, scenarios: { ...viewModel.scenarios, ready: true, hint: null, attach } }} />
    );
    fireEvent.change(container.querySelector('#features') as HTMLElement, { target: { files: [new File(['x'], 'a.feature')] } });
    expect(attach.mock.calls[0]?.[0]).toHaveLength(1);
    expect(container.querySelector('label.drop.disabled')).toBeNull();
  });

  it('keeps the scenarios disabled and says why while no contract is chosen', () => {
    const { container } = render(<GenerateView viewModel={viewModel} />);
    expect((container.querySelector('#features') as HTMLInputElement).disabled).toBe(true);
    expect(container.querySelector('label.drop.disabled')).not.toBeNull();
    expect(container.querySelector('.zone-hint')?.textContent).toBe('[ui.generate.scenarios.chooseContract]');
  });

  describe('the contract from traffic', () => {
    const preview: NonNullable<GenerateViewModel['traffic']['preview']> = {
      title: 'File orders-svc.yaml',
      algorithms: 'schema.inference v1',
      operations: [{ key: 'POST /orders', method: 'POST', path: '/orders', calls: '43 calls', fields: [
        { key: 'request quantity', place: 'request', path: 'quantity', presence: 'Required · 40/40', types: 'integer 38 · string 2', conflict: 'Type conflict' },
        { key: 'request id', place: 'request', path: 'id', presence: 'Required · 40/40', types: 'string 40', conflict: '' }
      ] }],
      toConfirm: [{ key: 'GET /orders/{id}', text: 'GET /orders/{id}', calls: '1 call' }],
      leftOut: '3 calls left out',
      unread: [{ kind: 'name', text: '2 names never written' }],
      checks: [{ check: 'openapi-valid', name: 'OpenAPI valid', outcome: 'passed', result: 'Passed', findings: ['x · y'] }],
      document: 'openapi: 3.1.0'
    };
    const traffic = { ...viewModel.traffic, flow: 'orders-svc', flows: ['orders-svc'], previewDisabled: false, preview,
      download: 'http://foundry/file' };

    it('replaces the settings by the flow, its preview and its download', () => {
      const previewContract = vi.fn();
      const selectFlow = vi.fn();
      const { container } = render(
        <GenerateView viewModel={{ ...viewModel, kind: 'traffic-contract', traffic: { ...traffic, previewContract, selectFlow } }} />
      );
      expect(container.querySelector('#generate')).toBeNull();
      expect(container.querySelector('#traffic-download')?.getAttribute('href')).toBe('http://foundry/file');
      fireEvent.click(container.querySelector('#traffic-preview') as HTMLElement);
      fireEvent.change(container.querySelector('#traffic-flow') as HTMLElement, { target: { value: 'orders-svc' } });
      expect(previewContract).toHaveBeenCalledOnce();
      expect(selectFlow).toHaveBeenCalledWith('orders-svc');
      const section = container.querySelector('#traffic-contract') as HTMLElement;
      expect(section.querySelector('#traffic-contract-title')?.textContent).toBe('File orders-svc.yaml');
      expect(section.querySelector('[data-operation="POST /orders"] .calls')?.textContent).toBe('43 calls');
      expect(section.querySelector('[data-field="request quantity"] .conflict')?.textContent).toBe('Type conflict');
      expect(section.querySelector('[data-field="request id"] .types')?.textContent).toBe('string 40');
      expect(section.querySelector('#traffic-contract-to-confirm')?.textContent).toContain('GET /orders/{id} · 1 call');
      expect(section.querySelector('#traffic-contract-unread [data-unread="name"]')?.textContent).toBe('2 names never written');
      expect(section.querySelector('#traffic-contract-checks [data-check="openapi-valid"].passed')?.textContent).toContain('Passed');
      expect(section.querySelector('#traffic-contract-checks .finding')?.textContent).toBe('x · y');
      expect(section.querySelector('#traffic-contract-document')?.textContent).toBe('openapi: 3.1.0');
      expect(section.textContent).toContain('3 calls left out');
    });

    it('says so when the document has no operation, no flow is left, and offers no download', () => {
      const { container } = render(
        <GenerateView viewModel={{ ...viewModel, kind: 'traffic-contract', traffic: {
          ...traffic, download: null, noFlow: true, preview: { ...preview, operations: [], toConfirm: [], unread: [], leftOut: null } } }} />
      );
      expect(container.querySelector('#traffic-contract-empty')).not.toBeNull();
      expect(container.querySelector('#traffic-no-flow')).not.toBeNull();
      expect(container.querySelector('#traffic-download')).toBeNull();
      expect(container.querySelector('#traffic-contract-to-confirm')).toBeNull();
      expect(container.querySelector('#traffic-contract-unread')).toBeNull();
    });

    it('shows the flow preview disabled until a flow is chosen', () => {
      const { container } = render(
        <GenerateView viewModel={{ ...viewModel, kind: 'traffic-contract', traffic: { ...viewModel.traffic } }} />
      );
      expect((container.querySelector('#traffic-preview') as HTMLButtonElement).disabled).toBe(true);
      expect(container.querySelector('#traffic-contract')).toBeNull();
    });
  });

  it.each([
    ['the API they were given', 'Order API', false], ['another API', 'Catalog', true], ['a contract file, which Foundry reads', null, false]
  ])('lets a reader generate for %s, or not', (_, api, disabled) => {
    const actions = { ...viewModel.actions, api, regenerateDisabled: false };
    render(<GenerateView viewModel={{ ...viewModel, actions }} />, { wrapper: readerGiven('Order API') });
    for (const name of ['[ui.generate]', '[ui.generate.regenerateAi]']) {
      expect(screen.getByRole('button', { name })).toHaveProperty('disabled', disabled);
    }
  });
});
